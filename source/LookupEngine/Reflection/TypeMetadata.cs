using System.Reflection;
using System.Runtime.CompilerServices;
using LookupEngine.Formatters;
using LookupEngine.Reflection;
#if NET
using System.Reflection.Metadata;

[assembly: MetadataUpdateHandler(typeof(TypeMetadata))]
#endif

namespace LookupEngine.Reflection;

/// <summary>
///     Represents the names and the declared members of a type.
/// </summary>
/// <remarks>All decompositions share the instance of a type. The instance exists as long as the type, and its assembly can unload.</remarks>
internal sealed class TypeMetadata
{
    private static readonly ConditionalWeakTable<Type, TypeMetadata> Cache = new();

    /// <summary>
    ///     The members of the last decompositions.
    /// </summary>
    /// <remarks>A <see cref="MemberInfo" /> prevents the runtime from releasing all reflection data of its type. The garbage collector releases the members with this data.</remarks>
    private WeakReference<DeclaredMembers>? _declaredMembers;

    private TypeMetadata(Type type)
    {
        Type = type;
        Name = ReflectionFormatter.FormatTypeName(type);
        FullName = ReflectionFormatter.FormatTypeFullName(type, Name);
    }

    public Type Type { get; }

    /// <summary>
    ///     Gets the name of the type without its namespace and with its generic arguments.
    /// </summary>
    public string Name { get; }

    /// <summary>
    ///     Gets the name of the type with its namespace and its generic arguments.
    /// </summary>
    public string FullName { get; }

    /// <summary>
    ///     Gets the metadata of the type.
    /// </summary>
    public static TypeMetadata Get(Type type)
    {
        return Cache.GetValue(type, static type => new TypeMetadata(type));
    }

    /// <summary>
    ///     Gets the members that the type declares and that match the flags.
    /// </summary>
    public DeclaredMembers GetDeclaredMembers(BindingFlags flags)
    {
        DeclaredMembers? cachedMembers = null;
        _declaredMembers?.TryGetTarget(out cachedMembers);
        for (var members = cachedMembers; members is not null; members = members.Next)
        {
            if (members.Flags == flags)
            {
                return members;
            }
        }

        // Of two concurrent assignments, the last one wins. The next call with the flags of the other one reads its members again.
        var declaredMembers = new DeclaredMembers(Type, flags, cachedMembers);
        _declaredMembers = new WeakReference<DeclaredMembers>(declaredMembers);

        return declaredMembers;
    }

#if NET
    /// <summary>
    ///     Clears the cache after a hot reload.
    /// </summary>
    [UsedImplicitly]
    private static void ClearCache(Type[]? updatedTypes)
    {
        Cache.Clear();
    }
#endif
}
