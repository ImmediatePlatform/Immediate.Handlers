using Immediate.Handlers.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Testing;

namespace Immediate.Handlers.Tests.AnalyzerTests.BehaviorAnalyzerTests;

public sealed partial class Tests
{
	private const string BehaviorDeclarations = """
		using System.Threading;
		using System.Threading.Tasks;
		using Immediate.Handlers.Shared;

		public interface IResponse { }

		public sealed class UnmappedBehavior<TRequest, TResponse> : Behavior<TRequest, IResponse> where TResponse : IResponse
		{
			public override ValueTask<IResponse> HandleAsync(TRequest request, CancellationToken token) => Next(request, token);
		}

		public sealed class ValidBehavior<TRequest> : Behavior<TRequest, IResponse>
		{
			public override ValueTask<IResponse> HandleAsync(TRequest request, CancellationToken token) => Next(request, token);
		}
		""";

	[Fact]
	public async Task ReferencedUnmappedBehaviorTypeParameter_AlertsAtRegistrations()
	{
		var token = TestContext.Current.CancellationToken;
		var compilation = CSharpCompilation.Create(
			assemblyName: "ReferencedBehaviors",
			syntaxTrees: [CSharpSyntaxTree.ParseText(BehaviorDeclarations, cancellationToken: token)],
			references: [.. Utility.NetCoreAssemblies, .. Utility.GetAdditionalReferences()],
			options: new(OutputKind.DynamicallyLinkedLibrary)
		);
		using var assembly = new MemoryStream();
		var emit = compilation.Emit(assembly, cancellationToken: token);
		Assert.True(emit.Success, string.Join(Environment.NewLine, emit.Diagnostics));

		var test = AnalyzerTestHelpers.CreateAnalyzerTest<BehaviorsAnalyzer>(
			GetBehaviorRegistrations("{|#0:UnmappedBehavior<,>|}", "{|#1:UnmappedBehavior<,>|}")
		);
		test.TestState.AdditionalReferences.Add(MetadataReference.CreateFromImage(assembly.ToArray()));
		var diagnostic = new DiagnosticResult(BehaviorsClassAnalyzer.BehaviorClassUsesInvalidConstraints)
			.WithArguments("UnmappedBehavior<TRequest, TResponse>", "TResponse", "must map directly to the request or response type");
		test.ExpectedDiagnostics.Add(diagnostic.WithLocation(0));
		test.ExpectedDiagnostics.Add(diagnostic.WithLocation(1));

		await test.RunAsync(token);
	}

	[Fact]
	public async Task SourceUnmappedBehaviorTypeParameter_DoesNotAlertAtRegistrations()
	{
		var test = AnalyzerTestHelpers.CreateAnalyzerTest<BehaviorsAnalyzer>(
			GetBehaviorRegistrations("UnmappedBehavior<,>", "UnmappedBehavior<,>")
		);
		test.TestState.Sources.Add(BehaviorDeclarations);

		await test.RunAsync(TestContext.Current.CancellationToken);
	}

	private static string GetBehaviorRegistrations(string assemblyType, string handlerType) =>
		$$"""
		using System.Threading;
		using System.Threading.Tasks;
		using Immediate.Handlers.Shared;

		[assembly: Behaviors(typeof({{assemblyType}}), typeof(ValidBehavior<>))]

		[Handler]
		[Behaviors(typeof({{handlerType}}), typeof(ValidBehavior<>))]
		public static partial class QueryHandler
		{
			private static ValueTask<IResponse> Handle(object request, CancellationToken token) => new(new Response());
		}

		public sealed record Response : IResponse;
		""";
}
