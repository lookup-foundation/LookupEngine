/// <summary>
///     A type outside a namespace that has a text.
/// </summary>
// ReSharper disable once CheckNamespace
public sealed class ObjectWithoutNamespace
{
    public override string ToString()
    {
        return "Front door";
    }
}

/// <summary>
///     A type outside a namespace that has no text.
/// </summary>
// ReSharper disable once CheckNamespace
public sealed class TextlessObjectWithoutNamespace;
