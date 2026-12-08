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

	[Fact]
	public async Task UnmappedBehaviorTypeParameterShouldBeExcluded()
	{
		var result = GeneratorTestHelper.RunGenerator(
			"""
			using System.Threading;
			using System.Threading.Tasks;
			using Dummy;
			using Immediate.Handlers.Shared;

			[assembly: Behaviors(
				typeof(UnmappedBehavior<,>),
				typeof(DefaultBehavior<>)
			)]

			namespace Dummy;

			public interface IFoo;
			public sealed record FooResponse : IFoo;

			[Handler]
			public static partial class DefaultHandler
			{
				public sealed record Query;

				private static ValueTask<IFoo> HandleAsync(Query query, CancellationToken token) => new(new FooResponse());
			}

			[Handler]
			[Behaviors(
				typeof(UnmappedBehavior<,>),
				typeof(FixedResponseBehavior<>)
			)]
			public static partial class OverrideHandler
			{
				public sealed record Query;

				private static ValueTask<IFoo> HandleAsync(Query query, CancellationToken token) => new(new FooResponse());
			}

			public sealed class UnmappedBehavior<TRequest, TResponse> : Behavior<TRequest, IFoo> where TResponse : IFoo
			{
				public override ValueTask<IFoo> HandleAsync(TRequest request, CancellationToken token) => Next(request, token);
			}

			public sealed class DefaultBehavior<TRequest> : Behavior<TRequest, IFoo>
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

		Assert.Equal(
			[
				"Immediate.Handlers.Generators/Immediate.Handlers.Generators.ImmediateHandlersGenerator/Debug.g.cs",
				"Immediate.Handlers.Generators/Immediate.Handlers.Generators.ImmediateHandlersGenerator/IH.Dummy.DefaultHandler.g.cs",
				"Immediate.Handlers.Generators/Immediate.Handlers.Generators.ImmediateHandlersGenerator/IH.Dummy.OverrideHandler.g.cs",
				"Immediate.Handlers.Generators/Immediate.Handlers.Generators.ImmediateHandlersGenerator/IH.ServiceCollectionExtensions.g.cs",
			],
			result.GeneratedTrees.Select(t => t.FilePath.Replace('\\', '/'))
		);

		_ = await Utility.VerifyIgnoreCommonFile(result);
	}
}
