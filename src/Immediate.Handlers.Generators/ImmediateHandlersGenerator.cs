using System.Collections.Immutable;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Scriban;
using Scriban.Runtime;

namespace Immediate.Handlers.Generators;

[Generator]
public sealed partial class ImmediateHandlersGenerator : IIncrementalGenerator
{
	public void Initialize(IncrementalGeneratorInitializationContext context)
	{
		var assemblyDefaults = context.CompilationProvider
			.Select((cp, _) => new AssemblyDefaults
			{
				AssemblyName = cp.GetAssemblyIdentifier(),
				LanguageVersion = (cp.SyntaxTrees.FirstOrDefault()?.Options as CSharpParseOptions)?.LanguageVersion ?? LanguageVersion.LatestMajor,
			})
			.WithTrackingName("AssemblyName");

		var @namespace = context
			.AnalyzerConfigOptionsProvider
			.Select(
				(c, _) => c.GlobalOptions
					.TryGetValue("build_property.rootnamespace", out var ns)
						? ns : null
			)
			.WithTrackingName("RootNamespace");

		var behaviors = context.SyntaxProvider
			.ForAttributeWithMetadataName(
				"Immediate.Handlers.Shared.BehaviorsAttribute",
				(node, _) => node is CompilationUnitSyntax,
				TransformBehaviors.ParseBehaviors
			)
			.SelectMany((x, _) => x)
			.Collect()
			.WithTrackingName("Behaviors");

		var parsedHandlers = context.SyntaxProvider
			.ForAttributeWithMetadataName(
				"Immediate.Handlers.Shared.HandlerAttribute",
				predicate: (node, _) => node is TypeDeclarationSyntax,
				TransformHandler.ParseHandler
			)
			.WhereNotNull();

		var handlers = parsedHandlers
			.Where(h => h.DisplayName is { } && !(h.OverrideBehaviors?.Any(b => b.BlocksGeneration) ?? false))
			.WithTrackingName("Handlers");

		var handlerNodes = handlers
			.Combine(behaviors)
			.WithTrackingName("HandlersWithBehaviors");

		var generateDebugFile = context.AnalyzerConfigOptionsProvider
			.Select(
				(options, _) =>
					options.GlobalOptions.TryGetValue("build_property.ImmediateHandlers_GenerateDebugFile", out var value)
					&& bool.TryParse(value, out var enabled)
					&& enabled
			)
			.WithTrackingName("GenerateDebugFile");

		context.RegisterSourceOutput(
			generateDebugFile
				.SelectMany(static IEnumerable<bool> (bool enabled, CancellationToken _) => enabled ? [true] : [])
				.Combine(parsedHandlers.Collect())
				.Combine(behaviors),
			static (spc, node) => RenderDebugReport(spc, node.Left.Right, node.Right)
		);

		var template = GetTemplate("Handler");
		context.RegisterSourceOutput(
			handlerNodes,
			(spc, node) => RenderHandler(
				spc,
				handler: node.Left,
				behaviors: node.Right,
				template
			)
		);

		var registrationNodes = handlers
			.Collect()
			.Combine(@namespace
				.Combine(assemblyDefaults)
			)
			.WithTrackingName("Registrations");

		context.RegisterSourceOutput(
			registrationNodes,
			(spc, node) => RenderServiceCollectionExtension(
				spc,
				handlers: node.Left,
				@namespace: node.Right.Left,
				assemblyDefaults: node.Right.Right
			)
		);
	}

	private static void RenderServiceCollectionExtension(
		SourceProductionContext context,
		ImmutableArray<Handler> handlers,
		string? @namespace,
		AssemblyDefaults assemblyDefaults
	)
	{
		var cancellationToken = context.CancellationToken;
		cancellationToken.ThrowIfCancellationRequested();

		cancellationToken.ThrowIfCancellationRequested();
		var template = GetTemplate("ServiceCollectionExtensions");

		cancellationToken.ThrowIfCancellationRequested();

		var so = new ScriptObject(StringComparer.Ordinal);

		so.Import(
			new
			{
				assemblyDefaults.AssemblyName,
				assemblyDefaults.LanguageVersion,
				Namespace = @namespace,
				Version = ThisAssembly.InformationalVersion,

				HandlersByTag = handlers
					.GroupBy(
						h => h.Tags,
						StringComparer.Ordinal
					),
			}
		);

		var templateContext = new TemplateContext(StringComparer.Ordinal)
		{
			LoopLimit = 0,
		};

		templateContext.PushGlobal(so);

		var source = template.Render(templateContext);

		cancellationToken.ThrowIfCancellationRequested();
		context.AddSource("IH.ServiceCollectionExtensions.g.cs", source);
	}

	private static void RenderHandler(
		SourceProductionContext context,
		Handler handler,
		ImmutableArray<BehaviorRegistration> behaviors,
		Template template
	)
	{
		var cancellationToken = context.CancellationToken;
		cancellationToken.ThrowIfCancellationRequested();

		var responseType = handler.ResponseType ?? new()
		{
			Name = "global::System.ValueTuple",
			Implements = default,
		};

		var behaviorSource = handler.OverrideBehaviors?.AsEnumerable()
			?? behaviors.AsEnumerable();

		// Only include behaviors that match the handler's streaming type.
		// Null behaviors (invalid/unparseable) are kept to trigger generation abort downstream.
		var filteredBehaviors = behaviorSource
			.Where(b => !b.IsExcluded)
			.Select(b => b.Behavior)
			.Where(b => b is null || b.IsStreaming == handler.IsStreaming);

		var pipelineBehaviors = BuildPipeline(
			handler.RequestType,
			responseType,
			filteredBehaviors
		);

		cancellationToken.ThrowIfCancellationRequested();
		if (pipelineBehaviors.Exists(b => b is null))
			return;

		var handlerSource = template.Render(new
		{
			ClassFullyQualifiedName = handler.DisplayName,
			handler.ClassName,
			handler.Namespace,

			handler.MethodName,
			HandlerParameters = handler.Parameters,
			handler.IsStatic,
			handler.UseToken,
			handler.ServiceLifetime,

			RequestType = handler.RequestType.Name,
			ResponseType = responseType.Name,
			IsImplicitValueTuple = handler.ResponseType is null,

			Behaviors = BuildRenderBehaviors(pipelineBehaviors, handler.RequestType.Name, responseType.Name),
			handler.IsStreaming,

			Version = ThisAssembly.InformationalVersion,
		});

		cancellationToken.ThrowIfCancellationRequested();
		context.AddSource($"IH.{handler.Namespace}.{handler.ClassName}.g.cs", handlerSource);
	}

	private static List<Behavior?> BuildPipeline(
			GenericType requestType,
			GenericType responseType,
			IEnumerable<Behavior?> enumerable
	) =>
	[
		.. enumerable.Where(b => b.IsValid(requestType, responseType)),
	];

	private sealed record RenderBehavior
	{
		public required string TypeName { get; init; }
		public required string VariableName { get; init; }
	}

	private static List<RenderBehavior> BuildRenderBehaviors(
		List<Behavior?> pipelineBehaviors,
		string requestName,
		string responseName
	)
	{
		var typesCount = new Dictionary<string, int>(StringComparer.Ordinal)
		{
			["HandleBehavior"] = 1,
		};

		string GetVariableNameSuffix(string typeName)
		{
			if (!typesCount.TryGetValue(typeName, out var count))
				count = 0;

			typesCount[typeName] = count + 1;
			return count == 0 ? string.Empty : count.ToString(CultureInfo.InvariantCulture);
		}

#pragma warning disable CA1308 // Normalize strings to uppercase
		var renderBehaviors = pipelineBehaviors
			.WhereNotNull()
			.Select(b => new RenderBehavior
			{
				TypeName = GetBehaviorTypeName(b, requestName, responseName),

				VariableName = b.Name[0..1].ToLowerInvariant()
					+ b.Name[1..]
					+ GetVariableNameSuffix(b.Name),
			})
			.ToList();
#pragma warning restore CA1308 // Normalize strings to uppercase

		return renderBehaviors;
	}

	private static string GetBehaviorTypeName(
		Behavior behavior,
		string requestName,
		string responseName
	)
	{
		return (behavior.RequestType.ExactType, behavior.ResponseType.ExactType) switch
		{
			(null, null) => $"{behavior.NonGenericTypeName}<{requestName}, {responseName}>",
			({ }, null) => $"{behavior.NonGenericTypeName}<{responseName}>",
			(null, { }) => $"{behavior.NonGenericTypeName}<{requestName}>",
			({ }, { }) => behavior.NonGenericTypeName,
		};
	}

	private static Template GetTemplate(string name)
	{
		using var stream = Assembly
			.GetExecutingAssembly()
			.GetManifestResourceStream(
				$"Immediate.Handlers.Generators.Templates.{name}.sbntxt"
			);

		Debug.Assert(stream is not null);

		using var reader = new StreamReader(stream);
		return Template.Parse(reader.ReadToEnd());
	}
}

file static class Extensions
{
	public static string GetAssemblyIdentifier(this Compilation compilation)
	{
		if (compilation.Assembly.GetAttributes()
				.FirstOrDefault(a => a.AttributeClass.IsImmediateAssemblyIdentifierAttribute)
				is { ConstructorArguments: [{ Value: string { Length: >= 1 } identifier }] }
			&& identifier[0] != '@'
			&& SyntaxFacts.IsValidIdentifier(identifier))
		{
			return identifier;
		}

		return compilation.AssemblyName!
			.Replace(".", string.Empty, StringComparison.Ordinal)
			.Replace(" ", string.Empty, StringComparison.Ordinal)
			.Replace("-", string.Empty, StringComparison.Ordinal)
			.Trim();
	}

}
