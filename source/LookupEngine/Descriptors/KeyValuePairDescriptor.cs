using System.Globalization;
using LookupEngine.Abstractions.Decomposition;

namespace LookupEngine.Descriptors;

/// <summary>
///     Represents the descriptor of a dictionary entry.
/// </summary>
/// <typeparam name="TKey">The type of the key.</typeparam>
/// <typeparam name="TValue">The type of the value.</typeparam>
[PublicAPI]
public sealed class KeyValuePairDescriptor<TKey, TValue> : Descriptor
{
    private readonly TKey _key;

    /// <summary>
    ///     Initializes a new instance of the <see cref="KeyValuePairDescriptor{TKey, TValue}" /> class.
    /// </summary>
    /// <param name="pair">The entry to describe.</param>
    /// <remarks>If <see cref="object.ToString()" /> of the key or of the value throws an exception, <see cref="Descriptor.Name" /> is <see langword="null" />, and the engine shows the type name.</remarks>
    public KeyValuePairDescriptor(KeyValuePair<TKey, TValue> pair)
    {
        _key = pair.Key;

        try
        {
            Name = pair.ToString();
        }
        catch (Exception)
        {
            Name = null;
        }
    }

    /// <summary>
    ///     Gets the text of the key in the invariant culture.
    /// </summary>
    /// <value>One name, or an empty list if the key or its text is <see langword="null" />.</value>
    public override IReadOnlyList<string> Aliases => _key is not null && Convert.ToString(_key, CultureInfo.InvariantCulture) is { } key ? [key] : [];
}
