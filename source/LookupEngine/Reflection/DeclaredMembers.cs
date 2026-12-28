using System.Reflection;

namespace LookupEngine.Reflection;

/// <summary>
///     Represents the members that a type declares and that match the binding flags.
/// </summary>
/// <param name="type">The type that declares the members.</param>
/// <param name="flags">The filter for the members.</param>
/// <param name="next">The members of the same type for other binding flags.</param>
/// <remarks>The first request for a kind of members reads them through reflection.</remarks>
internal sealed class DeclaredMembers(Type type, BindingFlags flags, DeclaredMembers? next)
{
    public BindingFlags Flags { get; } = flags;
    public DeclaredMembers? Next { get; } = next;

    public MemberMetadata[] Fields => field ??= CreateFields();
    public MemberMetadata[] Properties => field ??= CreateProperties();
    public MemberMetadata[] Methods => field ??= CreateMethods();
    public MemberMetadata[] Events => field ??= CreateEvents();

    private MemberMetadata[] CreateFields()
    {
        var fields = type.GetFields(Flags);
        var members = new List<MemberMetadata>(fields.Length);
        foreach (var member in fields)
        {
            if (!member.IsSpecialName)
            {
                members.Add(new MemberMetadata(member, [], isReadable: true));
            }
        }

        return members.ToArray();
    }

    private MemberMetadata[] CreateProperties()
    {
        var properties = type.GetProperties(Flags);
        var members = new List<MemberMetadata>(properties.Length);
        foreach (var member in properties)
        {
            if (member.IsSpecialName)
            {
                continue;
            }

            var parameters = member.CanRead ? member.GetMethod!.GetParameters() : [];
            members.Add(new MemberMetadata(member, parameters, isReadable: member.CanRead && parameters.Length == 0));
        }

        return members.ToArray();
    }

    private MemberMetadata[] CreateMethods()
    {
        var methods = type.GetMethods(Flags);
        var members = new List<MemberMetadata>(methods.Length);
        foreach (var member in methods)
        {
            // Object-critical methods cause CLR exception
            if (member.IsSpecialName || member is { IsFamily: true, IsSecurityCritical: true })
            {
                continue;
            }

            var parameters = member.GetParameters();
            members.Add(new MemberMetadata(member, parameters, isReadable: parameters.Length == 0));
        }

        return members.ToArray();
    }

    private MemberMetadata[] CreateEvents()
    {
        return Array.ConvertAll(type.GetEvents(Flags), static member => new MemberMetadata(member, [], isReadable: false));
    }
}
