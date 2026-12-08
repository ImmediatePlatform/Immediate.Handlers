using Immediate.Handlers.Analyzers;
using Microsoft.CodeAnalysis.Testing;

namespace Immediate.Handlers.Tests.AnalyzerTests;

public sealed class BehaviorClassAnalyzerTests
{
	[Fact]
	public async Task NoConstraints_DoesNotAlert() =>
		await AnalyzerTestHelpers.CreateAnalyzerTest<BehaviorsClassAnalyzer>(
			"""
			using System;
			using System.Collections.Generic;
			using System.IO;
			using System.Linq;
			using System.Net.Http;
			using System.Threading;
			using System.Threading.Tasks;
			using Immediate.Handlers.Shared;

			public sealed class TestBehavior<TRequest, TResponse> : Behavior<TRequest, TResponse>
			{
				public override async ValueTask<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken) =>
					default;
			}
			"""
		).RunAsync(TestContext.Current.CancellationToken);

	[Fact]
	public async Task ValidInterfaceConstraint_DoesNotAlert() =>
		await AnalyzerTestHelpers.CreateAnalyzerTest<BehaviorsClassAnalyzer>(
			"""
			using System;
			using System.Collections.Generic;
			using System.IO;
			using System.Linq;
			using System.Net.Http;
			using System.Threading;
			using System.Threading.Tasks;
			using Immediate.Handlers.Shared;

			public interface IDummy;
			
			public sealed class TestBehavior<TRequest, TResponse> : Behavior<TRequest, TResponse>
				where TResponse : IDummy
			{
				public override async ValueTask<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken) =>
					default;
			}
			"""
	).RunAsync(TestContext.Current.CancellationToken);

	[Theory]
	[InlineData("Behavior<TRequest, IFoo>")]
	[InlineData("BaseBehavior<TRequest, IFoo, TResponse>")]
	public async Task UnmappedTypeParameter_Alerts(string baseType)
	{
		var test = AnalyzerTestHelpers.CreateAnalyzerTest<BehaviorsClassAnalyzer>(
			$$"""
			using System.Threading;
			using System.Threading.Tasks;
			using Immediate.Handlers.Shared;

			public interface IFoo;

			public abstract class BaseBehavior<TRequest, TResponse, TAdditional> : Behavior<TRequest, TResponse>;

			public sealed class FooBehavior<TRequest, {|#0:TResponse|}> : {{baseType}}
				where TResponse : IFoo
			{
				public override ValueTask<IFoo> HandleAsync(TRequest request, CancellationToken cancellationToken) =>
					Next(request, cancellationToken);
			}
			"""
		);

		test.ExpectedDiagnostics.Add(
			new DiagnosticResult(BehaviorsClassAnalyzer.BehaviorClassUsesInvalidConstraints)
				.WithLocation(0)
				.WithArguments("FooBehavior<TRequest, TResponse>", "TResponse", "must map directly to the request or response type")
		);

		await test.RunAsync(TestContext.Current.CancellationToken);
	}

	[Fact]
	public async Task SingleTypeParameterWithFixedResponse_DoesNotAlert() =>
		await AnalyzerTestHelpers.CreateAnalyzerTest<BehaviorsClassAnalyzer>(
			"""
			using System.Threading;
			using System.Threading.Tasks;
			using Immediate.Handlers.Shared;

			public interface IFoo;

			public sealed class FooBehavior<TRequest> : Behavior<TRequest, IFoo>
			{
				public override ValueTask<IFoo> HandleAsync(TRequest request, CancellationToken cancellationToken) =>
					Next(request, cancellationToken);
			}
			"""
		).RunAsync(TestContext.Current.CancellationToken);

	[Theory]
	[InlineData("int")]
	[InlineData("TRequest")]
	public async Task AdditionalParameterOnAbstractBase_DoesNotAlert(string additionalType) =>
		await AnalyzerTestHelpers.CreateAnalyzerTest<BehaviorsClassAnalyzer>(
			$$"""
			using System.Threading;
			using System.Threading.Tasks;
			using Immediate.Handlers.Shared;

			public interface IFoo;

			public abstract class BaseBehavior<TAdditional, TRequest, TResponse> : Behavior<TRequest, TResponse>;

			public sealed class FooBehavior<TRequest> : BaseBehavior<{{additionalType}}, TRequest, IFoo>
			{
				public override ValueTask<IFoo> HandleAsync(TRequest request, CancellationToken cancellationToken) =>
					Next(request, cancellationToken);
			}
			"""
		).RunAsync(TestContext.Current.CancellationToken);

	[Fact]
	public async Task ValidClassConstraint_DoesNotAlert() =>
		await AnalyzerTestHelpers.CreateAnalyzerTest<BehaviorsClassAnalyzer>(
			"""
			using System;
			using System.Collections.Generic;
			using System.IO;
			using System.Linq;
			using System.Net.Http;
			using System.Threading;
			using System.Threading.Tasks;
			using Immediate.Handlers.Shared;

			public class Dummy;

			public sealed class TestBehavior<TRequest, TResponse> : Behavior<TRequest, TResponse>
				where TRequest : Dummy
			{
				public override async ValueTask<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken) =>
					default;
			}
			"""
		).RunAsync(TestContext.Current.CancellationToken);

	[Fact]
	public async Task ValidRecordConstraint_DoesNotAlert() =>
		await AnalyzerTestHelpers.CreateAnalyzerTest<BehaviorsClassAnalyzer>(
			"""
			using System;
			using System.Collections.Generic;
			using System.IO;
			using System.Linq;
			using System.Net.Http;
			using System.Threading;
			using System.Threading.Tasks;
			using Immediate.Handlers.Shared;

			public record Dummy;
			
			public sealed class TestBehavior<TRequest, TResponse> : Behavior<TRequest, TResponse>
				where TResponse : Dummy
			{
				public override async ValueTask<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken) =>
					default;
			}
			"""
		).RunAsync(TestContext.Current.CancellationToken);

	[Fact]
	public async Task InvalidClassConstraint_Alerts() =>
		await AnalyzerTestHelpers.CreateAnalyzerTest<BehaviorsClassAnalyzer>(
			"""
			using System;
			using System.Collections.Generic;
			using System.IO;
			using System.Linq;
			using System.Net.Http;
			using System.Threading;
			using System.Threading.Tasks;
			using Immediate.Handlers.Shared;

			public sealed class TestBehavior<{|IHR0021:TRequest|}, TResponse> : Behavior<TRequest, TResponse>
				where TRequest : class
			{
				public override async ValueTask<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken) =>
					default;
			}
			"""
		).RunAsync(TestContext.Current.CancellationToken);

	[Fact]
	public async Task InvalidNotNullConstraint_Alerts() =>
		await AnalyzerTestHelpers.CreateAnalyzerTest<BehaviorsClassAnalyzer>(
			"""
			using System;
			using System.Collections.Generic;
			using System.IO;
			using System.Linq;
			using System.Net.Http;
			using System.Threading;
			using System.Threading.Tasks;
			using Immediate.Handlers.Shared;

			public sealed class TestBehavior<{|IHR0021:TRequest|}, TResponse> : Behavior<TRequest, TResponse>
				where TRequest : notnull
			{
				public override async ValueTask<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken) =>
					default;
			}
			"""
		).RunAsync(TestContext.Current.CancellationToken);

	[Fact]
	public async Task InvalidStructConstraint_Alerts() =>
		await AnalyzerTestHelpers.CreateAnalyzerTest<BehaviorsClassAnalyzer>(
			"""
			using System;
			using System.Collections.Generic;
			using System.IO;
			using System.Linq;
			using System.Net.Http;
			using System.Threading;
			using System.Threading.Tasks;
			using Immediate.Handlers.Shared;

			public sealed class TestBehavior<{|IHR0021:TRequest|}, TResponse> : Behavior<TRequest, TResponse>
				where TRequest : struct
			{
				public override async ValueTask<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken) =>
					default;
			}
			"""
		).RunAsync(TestContext.Current.CancellationToken);

	[Fact]
	public async Task InvalidUnmanagedConstraint_Alerts() =>
		await AnalyzerTestHelpers.CreateAnalyzerTest<BehaviorsClassAnalyzer>(
			"""
			using System;
			using System.Collections.Generic;
			using System.IO;
			using System.Linq;
			using System.Net.Http;
			using System.Threading;
			using System.Threading.Tasks;
			using Immediate.Handlers.Shared;

			public sealed class TestBehavior<{|IHR0021:TRequest|}, TResponse> : Behavior<TRequest, TResponse>
				where TRequest : unmanaged
			{
				public override async ValueTask<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken) =>
					default;
			}
			"""
		).RunAsync(TestContext.Current.CancellationToken);
}
