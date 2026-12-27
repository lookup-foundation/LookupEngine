using LookupEngine.Abstractions.Decomposition;

namespace LookupEngine.Descriptors;

/// <summary>
///     Represents a function that creates the descriptor of a dictionary entry.
/// </summary>
/// <typeparam name="TKey">The type of the key.</typeparam>
/// <typeparam name="TValue">The type of the value.</typeparam>
internal sealed class KeyValuePairDescriptorFactory<TKey, TValue> : DescriptorFactory
{
    /// <inheritdoc />
    public override Descriptor Create(object? value)
    {
        return new KeyValuePairDescriptor<TKey, TValue>((KeyValuePair<TKey, TValue>)value!);
    }
}
