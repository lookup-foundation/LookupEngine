using System.Diagnostics;
using System.Reflection;
using System.Text.Json.Serialization;
using LookupEngine.Abstractions.Enums;

// ReSharper disable once CheckNamespace
namespace LookupEngine.Abstractions;

/// <summary>
///     Represents a single evaluated member of a decomposed object.
/// </summary>
[PublicAPI]
[DebuggerDisplay("Name = {Name}, Value = {Value.Name}")]
public sealed class DecomposedMember
{
    private MemberState _state;

    /// <summary>
    ///     Inheritance depth at which this member was declared, where 0 is the most derived type.
    /// </summary>
    public required int Depth { get; init; }

    /// <summary>
    ///     The member name. Methods are formatted with their parameter types (e.g. <c>GetValue (Int32)</c>).
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     The short name of the type that declares this member.
    /// </summary>
    public required string DeclaringTypeName { get; init; }

    /// <summary>
    ///     The fully qualified name of the type that declares this member.
    /// </summary>
    public required string DeclaringTypeFullName { get; init; }

    /// <summary>
    ///     Flags describing the kind and visibility of this member.
    /// </summary>
    public MemberAttributes MemberAttributes { get; init; }

    /// <summary>
    ///     Gets or initializes the reflection data of this member: its declared type, its parameters, and its setter.
    /// </summary>
    /// <value><see langword="null" /> for an extension, for an item of a collection, and for a member restored from JSON.</value>
    [JsonIgnore]
    public MemberInfo? MemberInfo { get; init; }

    /// <summary>
    ///     Time elapsed while evaluating this member, in milliseconds.
    ///     Zero for pending, deferred, disabled, and unsupported members.
    /// </summary>
    public double ComputationTime { get; set; }

    /// <summary>
    ///     Bytes allocated on the managed heap while evaluating this member.
    ///     Zero for pending, deferred, disabled, and unsupported members.
    /// </summary>
    public long AllocatedBytes { get; set; }

    /// <summary>
    ///     Gets or initializes the state of this member.
    /// </summary>
    /// <remarks><see cref="Evaluate" /> changes the state to <see cref="MemberState.Evaluated" /> or <see cref="MemberState.Failed" />.</remarks>
    public MemberState State
    {
        get => _state;
        init => _state = value;
    }

    /// <summary>
    ///     The value of this member. If <see cref="State" /> is <see cref="MemberState.Failed" />, the value is the exception.
    /// </summary>
    public required DecomposedValue Value { get; set; }

    /// <summary>
    ///     Gets a value that indicates whether <see cref="Evaluate" /> can evaluate this member.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> for a field, a property, a method, and an extension that is pending, deferred, evaluated, or failed.
    ///     <see langword="false" /> for a disabled or unsupported member, an event, an item of a collection, a member restored from JSON, and the result of a member path that ended before its last step.
    /// </value>
    [JsonIgnore]
    public bool CanEvaluate => Evaluator is not null;

    /// <summary>
    ///     Initializes the function of the engine that evaluates this member
    /// </summary>
    internal Action<DecomposedMember>? Evaluator { private get; init; }

    /// <summary>
    ///     Evaluates this member and updates <see cref="Value" />, <see cref="State" />, <see cref="ComputationTime" />, and <see cref="AllocatedBytes" />.
    /// </summary>
    /// <remarks>Each call evaluates the member again.</remarks>
    /// <exception cref="InvalidOperationException"><see cref="CanEvaluate" /> is <see langword="false" />.</exception>
    public void Evaluate()
    {
        if (Evaluator is null)
        {
            throw new InvalidOperationException("The member cannot be evaluated");
        }

        Evaluator.Invoke(this);
    }

    /// <summary>
    ///     Sets the result of an evaluation
    /// </summary>
    internal void Update(DecomposedValue value, MemberState state, double computationTime, long allocatedBytes)
    {
        Value = value;
        _state = state;
        ComputationTime = computationTime;
        AllocatedBytes = allocatedBytes;
    }
}
