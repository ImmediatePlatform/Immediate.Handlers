namespace Immediate.Handlers.Tests.GeneratorTests;

public sealed class InvalidBehaviorsTests
{
	[Fact]
	public async Task NonBehaviorShouldProduceNothing()
	{
		var result = GeneratorTestHelper.RunGenerator(
			"""
			using System.Collections.Generic;
			using System.Linq;
			using System.Threading;
			using System.Threading.Tasks;
			using Dummy;
			using Immediate.Handlers.Shared;

			#pragma warning disable CS9113

			namespace Dummy;

			[Handler]
			[Behaviors(
				typeof(LoggingBehavior<,>)
			)]
			public static partial class GetUsersQuery
			{
				public record Query;

				private static ValueTask<IEnumerable<User>> HandleAsync(
					Query _,
					UsersService usersService,
					CancellationToken token)
				{
					return usersService.GetUsers();
				}
			}

			public class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
			{
				public async ValueTask<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken)
				{
					await Task.Delay(1000, cancellationToken);

					return default!;
				}
			}

			public class User { }
			public class UsersService
			{
				public ValueTask<IEnumerable<User>> GetUsers() =>
					ValueTask.FromResult(Enumerable.Empty<User>());
			}

			public interface ILogger<T>;
			""",
			["Handlers", "HandlersWithBehaviors", "Behaviors"]
		);

		Assert.Equal(
			[
				"Immediate.Handlers.Generators/Immediate.Handlers.Generators.ImmediateHandlersGenerator/IH.ServiceCollectionExtensions.g.cs",
			],
			result.GeneratedTrees.Select(t => t.FilePath.Replace('\\', '/'))
		);

		_ = await Utility.VerifyIgnoreCommonFile(result);
	}

	[Fact]
	public async Task BoundGenericShouldProduceNothing()
	{
		var result = GeneratorTestHelper.RunGenerator(
			"""
			using System.Collections.Generic;
			using System.Linq;
			using System.Threading;
			using System.Threading.Tasks;
			using Dummy;
			using Immediate.Handlers.Shared;

			#pragma warning disable CS9113

			namespace Dummy;

			[Handler]
			[Behaviors(
				typeof(LoggingBehavior<GetUsersQuery.Query,IEnumerable<User>>)
			)]
			public static partial class GetUsersQuery
			{
				public record Query;

				private static ValueTask<IEnumerable<User>> HandleAsync(
					Query _,
					UsersService usersService,
					CancellationToken token)
				{
					return usersService.GetUsers();
				}
			}

			public class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
				: Behavior<TRequest, TResponse>
			{
				public override async ValueTask<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken)
				{
					var response = await Next(request, cancellationToken);

					return response;
				}
			}

			public class User { }
			public class UsersService
			{
				public ValueTask<IEnumerable<User>> GetUsers() =>
					ValueTask.FromResult(Enumerable.Empty<User>());
			}

			public interface ILogger<T>;
			""",
			["Handlers", "HandlersWithBehaviors", "Behaviors"]
		);

		Assert.Equal(
			[
				"Immediate.Handlers.Generators/Immediate.Handlers.Generators.ImmediateHandlersGenerator/IH.ServiceCollectionExtensions.g.cs",
			],
			result.GeneratedTrees.Select(t => t.FilePath.Replace('\\', '/'))
		);

		_ = await Utility.VerifyIgnoreCommonFile(result);
	}

	[Fact]
	public async Task AbstractBehaviorShouldProduceNothing()
	{
		var result = GeneratorTestHelper.RunGenerator(
			"""
			using System.Collections.Generic;
			using System.Linq;
			using System.Threading;
			using System.Threading.Tasks;
			using Dummy;
			using Immediate.Handlers.Shared;

			#pragma warning disable CS9113

			namespace Dummy;

			[Handler]
			[Behaviors(
				typeof(LoggingBehavior<,>)
			)]
			public static partial class GetUsersQuery
			{
				public record Query;

				private static ValueTask<IEnumerable<User>> HandleAsync(
					Query _,
					UsersService usersService,
					CancellationToken token)
				{
					return usersService.GetUsers();
				}
			}

			public abstract class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
				: Behavior<TRequest, TResponse>;

			public class User { }
			public class UsersService
			{
				public ValueTask<IEnumerable<User>> GetUsers() =>
					ValueTask.FromResult(Enumerable.Empty<User>());
			}

			public interface ILogger<T>;
			""",
			["Handlers", "HandlersWithBehaviors", "Behaviors"]
		);

		Assert.Equal(
			[
				"Immediate.Handlers.Generators/Immediate.Handlers.Generators.ImmediateHandlersGenerator/IH.ServiceCollectionExtensions.g.cs",
			],
			result.GeneratedTrees.Select(t => t.FilePath.Replace('\\', '/'))
		);

		_ = await Utility.VerifyIgnoreCommonFile(result);
	}

	[Fact]
	public async Task BehaviorHasTooManyTypeParametersShouldProduceNothing()
	{
		var result = GeneratorTestHelper.RunGenerator(
			"""
			using System.Collections.Generic;
			using System.Linq;
			using System.Threading;
			using System.Threading.Tasks;
			using Dummy;
			using Immediate.Handlers.Shared;

			#pragma warning disable CS9113

			namespace Dummy;

			[Handler]
			[Behaviors(
				typeof(LoggingBehavior<,,>)
			)]
			public static partial class GetUsersQuery
			{
				public record Query;

				private static ValueTask<IEnumerable<User>> HandleAsync(
					Query _,
					UsersService usersService,
					CancellationToken token)
				{
					return usersService.GetUsers();
				}
			}

			public class LoggingBehavior<TRequest, TResponse, TExtra>(ILogger<LoggingBehavior<TRequest, TResponse, TExtra>> logger)
				: Behavior<TRequest, TResponse>
			{
				public override async ValueTask<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken)
				{
					var response = await Next(request, cancellationToken);

					return response;
				}
			}

			public class User { }
			public class UsersService
			{
				public ValueTask<IEnumerable<User>> GetUsers() =>
					ValueTask.FromResult(Enumerable.Empty<User>());
			}

			public interface ILogger<T>;
			""",
			["Handlers", "HandlersWithBehaviors", "Behaviors"]
		);

		Assert.Equal(
			[
				"Immediate.Handlers.Generators/Immediate.Handlers.Generators.ImmediateHandlersGenerator/IH.ServiceCollectionExtensions.g.cs",
			],
			result.GeneratedTrees.Select(t => t.FilePath.Replace('\\', '/'))
		);

		_ = await Utility.VerifyIgnoreCommonFile(result);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void UnmappedBehaviorTypeParameterShouldBeExcluded(bool assemblyLevel)
	{
		const string Registrations = "Behaviors(typeof(UnmappedBehavior<,>), typeof(FixedResponseBehavior<>))";
		var assemblyAttribute = assemblyLevel ? $"[assembly: {Registrations}]" : "";
		var handlerAttribute = assemblyLevel ? "" : $"[{Registrations}]";
		var result = GeneratorTestHelper.RunGenerator(
			$$"""
			using System.Threading;
			using System.Threading.Tasks;
			using Dummy;
			using Immediate.Handlers.Shared;

			{{assemblyAttribute}}

			namespace Dummy;

			public interface IFoo;
			public sealed record FooResponse : IFoo;

			[Handler]
			{{handlerAttribute}}
			public static partial class QueryHandler
			{
				public sealed record Query;

				private static ValueTask<IFoo> Handle(Query query, CancellationToken token) => new(new FooResponse());
			}

			public sealed class UnmappedBehavior<TRequest, TResponse> : Behavior<TRequest, IFoo> where TResponse : IFoo
			{
				public override ValueTask<IFoo> HandleAsync(TRequest request, CancellationToken token) => Next(request, token);
			}

			public abstract class FixedResponseBehaviorBase<TAdditional, TRequest> : Behavior<TRequest, IFoo>;

			public sealed class FixedResponseBehavior<TRequest> : FixedResponseBehaviorBase<TRequest, TRequest>
			{
				public override ValueTask<IFoo> HandleAsync(TRequest request, CancellationToken token) => Next(request, token);
			}
			""",
			new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["build_property.ImmediateHandlers_GenerateDebugFile"] = "true" }
		);

		var sources = result.Results.Single().GeneratedSources;
		var handler = Assert.Single(sources, source => string.Equals(source.HintName, "IH.Dummy.QueryHandler.g.cs", StringComparison.Ordinal)).SourceText.ToString();
		var services = Assert.Single(sources, source => string.Equals(source.HintName, "IH.ServiceCollectionExtensions.g.cs", StringComparison.Ordinal)).SourceText.ToString();
		var report = Assert.Single(sources, source => string.Equals(source.HintName, "Debug.g.cs", StringComparison.Ordinal)).SourceText.ToString();
		var origin = assemblyLevel ? "assembly" : "handler";

		Assert.Contains("_fixedResponseBehavior.SetInnerHandler(_handleBehavior);", handler, StringComparison.Ordinal);
		Assert.Contains("TryAddTransient(services, typeof(global::Dummy.FixedResponseBehavior<global::Dummy.QueryHandler.Query>));", handler, StringComparison.Ordinal);
		Assert.DoesNotContain("UnmappedBehavior", handler, StringComparison.Ordinal);
		Assert.Contains("global::Dummy.QueryHandler.AddHandlers(services, lifetime);", services, StringComparison.Ordinal);
		Assert.Contains($"[USED] global::Dummy.FixedResponseBehavior<> ({origin})", report, StringComparison.Ordinal);
		Assert.Contains($"[NOT USED] global::Dummy.UnmappedBehavior<,> ({origin})", report, StringComparison.Ordinal);
		Assert.Contains("Each behavior type parameter must map directly to the request or response type.", report, StringComparison.Ordinal);
		Assert.DoesNotContain("Pipeline generation aborted", report, StringComparison.Ordinal);
	}
}
