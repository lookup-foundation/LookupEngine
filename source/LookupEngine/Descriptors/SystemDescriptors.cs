using System.Collections;
using LookupEngine.Abstractions.Decomposition;

namespace LookupEngine.Descriptors;

/// <summary>
///     Defines the set of the built-in descriptors.
/// </summary>
[PublicAPI]
public static class SystemDescriptors
{
    /// <summary>
    ///     Gets the set that describes <see cref="bool" />, <see cref="string" />, collections, dictionary entries, and exceptions.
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
        .Add(typeof(KeyValuePair<,>), typeof(KeyValuePairDescriptorFactory<,>))
        .Build();
}
