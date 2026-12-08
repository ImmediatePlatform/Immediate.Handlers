using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Immediate.Handlers.Generators;

[ExcludeFromCodeCoverage]
public sealed record AssemblyDefaults
{
	public required string AssemblyName { get; init; }
	public required LanguageVersion LanguageVersion { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record Behavior
{
	public required string NonGenericTypeName { get; init; }
	public required string Name { get; init; }
	public required ConstraintInfo RequestType { get; init; }
	public required ConstraintInfo ResponseType { get; init; }
	public required bool IsStreaming { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record BehaviorRegistration
{
	public required string TypeName { get; init; }
	public required string Declaration { get; init; }
	public required Behavior? Behavior { get; init; }
	public string? Error { get; init; }
	public bool IsExcluded { get; init; }

	public bool BlocksGeneration => Behavior is null && !IsExcluded;
}

[ExcludeFromCodeCoverage]
public sealed record Parameter
{
	public required string? Attributes { get; init; }
	public required string Type { get; init; }
	public required string Name { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record GenericType
{
	public required string Name { get; init; }
	public required EquatableReadOnlyList<string> Implements { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record Handler
{
	public required string? Namespace { get; init; }
	public required string ClassName { get; init; }
	public required string DisplayName { get; init; }

	public required string MethodName { get; init; }
	public required EquatableReadOnlyList<Parameter> Parameters { get; init; }
	public required bool IsStatic { get; init; }
	public required bool UseToken { get; init; }

	public required string? ServiceLifetime { get; init; }
	public required string? Tags { get; init; }

	public required GenericType RequestType { get; init; }
	public required GenericType? ResponseType { get; init; }

	public required bool IsStreaming { get; init; }

	public EquatableReadOnlyList<BehaviorRegistration>? OverrideBehaviors { get; init; }
}

public sealed record ConstraintInfo
{
	public required string? ExactType { get; init; }
	public required EquatableReadOnlyList<string> TypeConstraints { get; init; }

	public static ConstraintInfo Empty { get; } = new() { ExactType = null, TypeConstraints = [] };
}
