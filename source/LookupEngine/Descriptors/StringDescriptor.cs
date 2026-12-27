using LookupEngine.Abstractions.Decomposition;

namespace LookupEngine.Descriptors;

/// <summary>
///     Descriptor for <see cref="string" /> values. Uses the string value itself as the display name.
/// </summary>
public sealed class StringDescriptor : Descriptor
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="StringDescriptor" /> class.
    /// </summary>
    /// <param name="text">The text to describe.</param>
    public StringDescriptor(string text)
    {
        Name = text;
    }
}
