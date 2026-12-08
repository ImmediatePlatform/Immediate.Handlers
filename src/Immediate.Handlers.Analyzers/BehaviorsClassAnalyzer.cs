using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Immediate.Handlers.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BehaviorsClassAnalyzer : DiagnosticAnalyzer
{
	internal const string UnmappedTypeParameterReason = "must map directly to the request or response type";

	public static readonly DiagnosticDescriptor BehaviorClassUsesInvalidConstraints =
		new(
			id: DiagnosticIds.IHR0021BehaviorClassUsesInvalidConstraints,
			title: "Behavior has an invalid type parameter",
			messageFormat: "Type parameter '{1}' on behavior '{0}' {2}",
			category: "ImmediateHandler",
			defaultSeverity: DiagnosticSeverity.Error,
			isEnabledByDefault: true,
			description: "Each type parameter of a concrete behavior must map directly to the request or response type. IH only supports type constraints that constrain to a known interface, class, or record.",
			customTags: [WellKnownDiagnosticTags.NotConfigurable]
		);

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
		ImmutableArray.Create(
		[
			BehaviorClassUsesInvalidConstraints,
		]);

	public override void Initialize(AnalysisContext context)
	{
		ArgumentNullException.ThrowIfNull(context);

		context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
		context.EnableConcurrentExecution();

		context.RegisterSymbolAction(AnalyzeSymbol, SymbolKind.NamedType);
	}

	private void AnalyzeSymbol(SymbolAnalysisContext context)
	{
		var token = context.CancellationToken;
		token.ThrowIfCancellationRequested();

		var containerSymbol = (INamedTypeSymbol)context.Symbol;

		if (!containerSymbol.ImplementsBehavior())
			return;

		if (!containerSymbol.IsGenericType)
			return;

		// Abstract behaviors can leave type parameters for concrete implementations to supply.
		var unmappedTypeParameters = containerSymbol.IsAbstract
			? []
			: containerSymbol.GetBehaviorConstraintInfo()?.UnmappedTypeParameters ?? [];

		foreach (var typeParameter in containerSymbol.TypeParameters)
		{
			token.ThrowIfCancellationRequested();

			string reason;
			if (unmappedTypeParameters.Contains(typeParameter, SymbolEqualityComparer.Default))
			{
				reason = UnmappedTypeParameterReason;
			}
			else if (typeParameter.HasConstructorConstraint
				|| typeParameter.HasUnmanagedTypeConstraint
				|| typeParameter.HasReferenceTypeConstraint
				|| typeParameter.HasValueTypeConstraint
				|| typeParameter.HasNotNullConstraint)
			{
				reason = "uses an unsupported type constraint";
			}
			else
			{
				continue;
			}

			context.ReportDiagnostic(
				Diagnostic.Create(
					BehaviorClassUsesInvalidConstraints,
					typeParameter.Locations.FirstOrDefault(),
					containerSymbol.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat),
					typeParameter.Name,
					reason
				)
			);
		}
	}
}
