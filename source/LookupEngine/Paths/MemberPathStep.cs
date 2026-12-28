namespace LookupEngine.Paths;

/// <summary>
///     A step of a <see cref="MemberPath" />
/// </summary>
internal closed record MemberPathStep
{
    public sealed override string ToString()
    {
        return this switch
        {
            Member member => member.Name,
            Key key => $"[\"{key.Text.Replace("\\", @"\\").Replace("\"", "\\\"")}\"]",
            Item item => $"[{item.Index}]"
        };
    }

    /// <summary>
    ///     A step that selects a member of an object by its name
    /// </summary>
    public sealed record Member(string Name) : MemberPathStep;

    /// <summary>
    ///     A step that selects an item of a collection by its name or by an alias
    /// </summary>
    public sealed record Key(string Text) : MemberPathStep;

    /// <summary>
    ///     A step that selects an item of a collection by its index
    /// </summary>
    public sealed record Item(int Index) : MemberPathStep;
}
