using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Abstractions.Enums;
using LookupEngine.Descriptors;

// ReSharper disable once CheckNamespace
namespace LookupEngine;

/// <summary>
///     Controls which members are included in a decomposition and how they are evaluated.
///     All opt-in flags default to <see langword="false" />; only the features you enable are active.
/// </summary>
[PublicAPI]
public class DecomposeOptions
{
    /// <summary>
    ///     When <see langword="true" />, includes <see cref="object" /> itself at the top of the type hierarchy.
    ///     When <see langword="false" /> (default), the hierarchy stops at the first non-<see cref="object" /> base type.
    /// </summary>
    public bool IncludeRoot { get; set; }

    /// <summary>
    ///     When <see langword="true" />, includes field members in the decomposition result.
    /// </summary>
    public bool IncludeFields { get; set; }

    /// <summary>
    ///     When <see langword="true" />, includes event members in the decomposition result.
    /// </summary>
    public bool IncludeEvents { get; set; }

    /// <summary>
    ///     When <see langword="true" />, includes members with
    ///     <see cref="MemberEvaluationPolicy.Unsupported" /> or <see cref="MemberEvaluationPolicy.Disabled" /> status.
    /// </summary>
    public bool IncludeUnsupported { get; set; }

    /// <summary>
    ///     When <see langword="true" />, includes non-public members in the decomposition result.
    /// </summary>
    public bool IncludePrivateMembers { get; set; }

    /// <summary>
    ///     When <see langword="true" />, includes static members in the decomposition result.
    /// </summary>
    /// <remarks>
    ///     Applies to instance decomposition and registered extensions.
    ///     Decomposing a <see cref="Type" /> always includes static members regardless of this flag,
    ///     because static members are the entire content of a type decomposition.
    /// </remarks>
    public bool IncludeStaticMembers { get; set; }

    /// <summary>
    ///     When <see langword="true" />, calls <see cref="IDescriptorConfigurator.Configure" /> on the descriptor
    ///     for each type level, enabling synthetic extension members and member configuration overrides.
    /// </summary>
    public bool EnableExtensions { get; set; }

    /// <summary>
    ///     When <see langword="true" />, calls <see cref="IDescriptorRedirector.TryRedirect" /> on the descriptor
    ///     for each evaluated value, allowing substitution with a different object.
    /// </summary>
    public bool EnableRedirection { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the engine lists the members without evaluating them.
    /// </summary>
    /// <value>Defaults to <see langword="false" />.</value>
    /// <remarks>
    ///     <para>
    ///         A property, a field, a method, or an extension is <see cref="MemberEvaluationPolicy.Pending" />.
    ///         If <see cref="EvaluationPolicy" /> or the descriptor defers the member, its state is <see cref="MemberEvaluationPolicy.Deferred" />.
    ///         <see cref="DecomposedMember.Evaluate" /> evaluates one member.
    ///     </para>
    ///     <para>The option has no effect on disabled members, unsupported members, and the items of a collection.</para>
    /// </remarks>
    public bool DeferEvaluation { get; set; }

    /// <summary>
    ///     Gets or sets the maximum number of items that the engine reads from a collection.
    /// </summary>
    /// <value>Defaults to <see cref="int.MaxValue" />.</value>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
    /// <remarks>
    ///     <para>The engine requests one more item to set <see cref="DecomposedObject.HasMoreItems" />.</para>
    ///     <para>If the value is 0, the result contains only the members of the collection itself.</para>
    ///     <para>The index in a <see cref="MemberPath" /> selects an item at any position. The search for the key in a <see cref="MemberPath" /> ends after this number of items.</para>
    /// </remarks>
    public int MaxItems
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            field = value;
        }
    } = int.MaxValue;

    /// <summary>
    ///     Determines which methods are evaluated eagerly during decomposition.
    ///     Methods that do not match the policy are deferred and included with an evaluation handle.
    ///     Defaults to <see cref="MethodEvaluationPolicy.None" />, which defers all methods.
    /// </summary>
    public MethodEvaluationPolicy EvaluationPolicy { get; set; } = MethodEvaluationPolicy.None;

    /// <summary>
    ///     Gets or sets the set of descriptors that names, describes, and configures the decomposed objects.
    /// </summary>
    /// <value>Defaults to <see cref="SystemDescriptors.Default" />.</value>
    /// <exception cref="ArgumentNullException">The value is <see langword="null" />.</exception>
    /// <remarks>
    ///     <para>If the set describes neither an object nor <see cref="object" />, <see cref="ObjectDescriptor" /> describes the object.</para>
    ///     <para>
    ///         If the creation of a descriptor throws an exception, <see cref="ObjectDescriptor" /> describes the object.
    ///         <see cref="Descriptor.Description" /> contains the message of the exception.
    ///         If the creation or <see cref="IDescriptorConfigurator.Configure" /> throws, the members of the described type are <see cref="MemberEvaluationPolicy.Disabled" /> and have the exception as their value.
    ///     </para>
    /// </remarks>
    public DescriptorMap Descriptors
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    } = SystemDescriptors.Default;

    /// <summary>
    ///     Returns a <see cref="DecomposeOptions" /> instance with all options at their defaults.
    /// </summary>
    public static DecomposeOptions Default => new();
}
