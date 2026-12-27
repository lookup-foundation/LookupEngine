namespace LookupEngine.Paths;

/// <summary>
///     A step of a <see cref="MemberPath" />: the name of a member, the index of an item, or the key of an item
/// </summary>
internal readonly record struct MemberPathStep
{
    private MemberPathStep(string? member, string? key, int index)
    {
        Member = member;
        Key = key;
        Index = index;
    }

    public string? Member { get; }
    public string? Key { get; }
    public int Index { get; }

    public static MemberPathStep FromMember(string name)
    {
        return new MemberPathStep(name, key: null, index: -1);
    }

    public static MemberPathStep FromKey(string key)
    {
        return new MemberPathStep(member: null, key, index: -1);
    }

    public static MemberPathStep FromIndex(int index)
    {
        return new MemberPathStep(member: null, key: null, index);
    }

    public override string ToString()
    {
        if (Member is not null)
        {
            return Member;
        }

        return Key is null ? $"[{Index}]" : $"[\"{Key.Replace("\\", @"\\").Replace("\"", "\\\"")}\"]";
    }
}
