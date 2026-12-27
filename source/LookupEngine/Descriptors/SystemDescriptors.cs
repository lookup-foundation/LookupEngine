using System.Collections;
using LookupEngine.Abstractions.Decomposition;

namespace LookupEngine.Descriptors;

/// <summary>
///     Provides the descriptors of the common system types.
/// </summary>
[PublicAPI]
public static class SystemDescriptors
{
    /// <summary>
    ///     Gets the set that describes <see cref="bool" />, <see cref="string" />, collections, exceptions, and every other object by its text representation.
    /// </summary>
    /// <remarks>
    ///     An application replaces a descriptor of the set by a later set in <see cref="DescriptorMap.Combine" />.
    ///     To describe every object without another descriptor, register <see cref="object" />.
    /// </remarks>
    public static DescriptorMap Default { get; } = new DescriptorMapBuilder()
        .Add<bool>(static value => new BooleanDescriptor(value))
        .Add<string>(static value => new StringDescriptor(value))
        .Add<IEnumerable>(static value => new EnumerableDescriptor(value))
        .Add<Exception>(static value => new ExceptionDescriptor(value))
        .Add<object?>(static value => new ObjectDescriptor(value))
        .Build();
}
