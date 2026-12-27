using System.Collections;
using System.Collections.Concurrent;
#if NET
using System.Collections.Frozen;
#endif
using System.Runtime.CompilerServices;

namespace LookupEngine.Abstractions.Decomposition;

/// <summary>
///     Represents an immutable set of descriptors that finds the descriptor of an object by its type.
/// </summary>
/// <remarks>
///     <para>A package publishes one set of its descriptors. An application merges the sets with <see cref="Combine" />.</para>
///     <para>All members of the set are safe for concurrent use.</para>
/// </remarks>
/// <example>
///     <code>
///         var options = new DecomposeOptions
///         {
///             Descriptors = DescriptorMap.Combine(SystemDescriptors.Default, SampleDescriptors.Default)
///         };
///     </code>
/// </example>
[PublicAPI]
public sealed class DescriptorMap
{
    /// <summary>
    ///     The number of slots for the recent matches, a power of two.
    /// </summary>
    private const int RecentMatchCount = 256;

#if NET
    private readonly FrozenDictionary<Type, DescriptorFactory> _factories;
#else
    private readonly Dictionary<Type, DescriptorFactory> _factories;
#endif

    /// <summary>
    ///     The described interfaces in the ordinal order of their full names.
    /// </summary>
    private readonly Type[] _interfaces;

    /// <summary>
    ///     The factory of <see cref="object" />, the last match of every lookup.
    /// </summary>
    private readonly DescriptorFactory? _rootFactory;

    /// <summary>
    ///     The descriptor factories of the types that the callers have looked up.
    /// </summary>
    private readonly ConcurrentDictionary<Type, TypeMatch> _matches = new();

    /// <summary>
    ///     The recent matches by the hash code of the type.
    /// </summary>
    /// <remarks>A slot answers a repeated lookup faster than the dictionary. Two types with the same slot replace each other.</remarks>
    private readonly TypeMatch?[] _recentMatches = new TypeMatch?[RecentMatchCount];

    internal DescriptorMap(Dictionary<Type, DescriptorFactory> factories)
    {
#if NET
        _factories = factories.ToFrozenDictionary();
#else
        _factories = new Dictionary<Type, DescriptorFactory>(factories);
#endif
        _interfaces = factories.Keys
            .Where(static type => type.IsInterface)
            .OrderBy(static type => type.FullName, StringComparer.Ordinal)
            .ThenBy(static type => type.AssemblyQualifiedName, StringComparer.Ordinal)
            .ToArray();

        factories.TryGetValue(typeof(object), out _rootFactory);
    }

    /// <summary>
    ///     Merges several sets into one.
    /// </summary>
    /// <param name="maps">The sets to merge.</param>
    /// <returns>A <see cref="DescriptorMap" /> that contains the descriptors of all sets.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="maps" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException"><paramref name="maps" /> contains <see langword="null" />.</exception>
    /// <remarks>If several sets describe the same type, the last of them describes it.</remarks>
    public static DescriptorMap Combine(params DescriptorMap[] maps)
    {
        ArgumentNullException.ThrowIfNull(maps);

        var factories = new Dictionary<Type, DescriptorFactory>();
        foreach (var map in maps)
        {
            if (map is null)
            {
                throw new ArgumentException("The array of the sets contains null.", nameof(maps));
            }

            foreach (var registration in map._factories)
            {
                factories[registration.Key] = registration.Value;
            }
        }

        return new DescriptorMap(factories);
    }

    /// <summary>
    ///     Creates the descriptor of an object.
    /// </summary>
    /// <param name="value">The object to describe, or <see langword="null" />.</param>
    /// <param name="type">
    ///     The type whose members the descriptor configures: the type of <paramref name="value" />, its base type, or its interface.
    ///     <see langword="null" /> describes the object as a whole.
    /// </param>
    /// <returns>The descriptor, or <see langword="null" /> if the set describes neither the object nor <see cref="object" />.</returns>
    /// <exception cref="ArgumentException"><paramref name="value" /> isn't an instance of the described type that matches <paramref name="type" />.</exception>
    /// <remarks>
    ///     <para>
    ///         Without <paramref name="type" />, the first match describes the object:
    ///         <list type="number">
    ///             <item><description>The type of the object.</description></item>
    ///             <item><description>For a collection, its nearest base type that is a collection.</description></item>
    ///             <item><description>For a collection, its interface that is a collection, for example <see cref="IEnumerable" />.</description></item>
    ///             <item><description>The nearest base type.</description></item>
    ///             <item><description>An interface.</description></item>
    ///             <item><description><see cref="object" />.</description></item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         With <paramref name="type" />, the first match is the type, its interface that is a collection, another interface, or <see cref="object" />.
    ///     </para>
    ///     <para>
    ///         An interface that extends another matching interface precedes it.
    ///         If several unrelated interfaces match, the first full name in the ordinal order wins.
    ///         To select another descriptor, register the type itself.
    ///     </para>
    ///     <para>If <paramref name="value" /> is <see langword="null" />, only <see cref="object" /> matches.</para>
    /// </remarks>
    [Pure]
    public Descriptor? GetDescriptor(object? value, Type? type = null)
    {
        if (value is null)
        {
            return _rootFactory?.Create(value: null);
        }

        if (type is null)
        {
            return GetMatch(value.GetType()).ValueFactory?.Create(value);
        }

        return GetMatch(type).DeclaredTypeFactory?.Create(value);
    }

    private TypeMatch GetMatch(Type type)
    {
        var slot = RuntimeHelpers.GetHashCode(type) & (RecentMatchCount - 1);
        var recentMatch = _recentMatches[slot];
        if (recentMatch is not null && recentMatch.Type == type)
        {
            return recentMatch;
        }

        if (!_matches.TryGetValue(type, out var match))
        {
            match = FindMatch(type);

#if NET
            // A reference to the type in the cache prevents the unload of its assembly.
            if (type.IsCollectible)
            {
                return match;
            }
#endif

            match = _matches.GetOrAdd(type, match);
        }

        _recentMatches[slot] = match;
        return match;
    }

    private TypeMatch FindMatch(Type type)
    {
        if (_factories.TryGetValue(type, out var ownFactory) && ownFactory is not GenericDescriptorFactory)
        {
            return new TypeMatch(type, valueFactory: ownFactory, declaredTypeFactory: ownFactory);
        }

        var isCollection = IsCollection(type);
        var collectionFactory = isCollection ? FindInterface(type, collectionsOnly: true) : null;
        var interfaceFactory = collectionFactory ?? FindInterface(type, collectionsOnly: false);
        var valueFactory = isCollection ? FindBaseType(type, collectionsOnly: true) ?? collectionFactory : null;
        valueFactory ??= FindGenericType(type) ?? FindBaseType(type, collectionsOnly: false) ?? interfaceFactory ?? _rootFactory;

        return new TypeMatch(type, valueFactory, declaredTypeFactory: interfaceFactory ?? _rootFactory);
    }

    private DescriptorFactory? FindGenericType(Type type)
    {
        if (type is { IsGenericType: true, ContainsGenericParameters: false } && _factories.TryGetValue(type.GetGenericTypeDefinition(), out var factory))
        {
            return ((GenericDescriptorFactory)factory).CreateFactory(type);
        }

        return null;
    }

    private DescriptorFactory? FindBaseType(Type type, bool collectionsOnly)
    {
        for (var baseType = type.BaseType; baseType is not null && baseType != typeof(object); baseType = baseType.BaseType)
        {
            if (collectionsOnly && !IsCollection(baseType))
            {
                return null;
            }

            if (_factories.TryGetValue(baseType, out var factory))
            {
                return factory;
            }
        }

        return null;
    }

    /// <summary>
    ///     Finds the factory of the most specific described interface.
    /// </summary>
    private DescriptorFactory? FindInterface(Type type, bool collectionsOnly)
    {
        foreach (var candidate in _interfaces)
        {
            if (IsMatch(candidate) && !Array.Exists(_interfaces, other => IsMatch(other) && IsMoreSpecific(other, candidate)))
            {
                return _factories[candidate];
            }
        }

        return null;

        bool IsMatch(Type candidate)
        {
            return candidate.IsAssignableFrom(type) && (!collectionsOnly || IsCollection(candidate));
        }
    }

    /// <summary>
    ///     Checks whether the interface extends the other interface or is its variant with a more derived type argument.
    /// </summary>
    private static bool IsMoreSpecific(Type candidate, Type other)
    {
        return other.IsAssignableFrom(candidate) && !candidate.IsAssignableFrom(other);
    }

    private static bool IsCollection(Type type)
    {
        return typeof(IEnumerable).IsAssignableFrom(type);
    }

    /// <summary>
    ///     Represents the descriptor factories of a type.
    /// </summary>
    /// <param name="type">The type that a caller looked up.</param>
    /// <param name="valueFactory">The factory for an object of the type.</param>
    /// <param name="declaredTypeFactory">The factory for the members that the type declares.</param>
    private sealed class TypeMatch(Type type, DescriptorFactory? valueFactory, DescriptorFactory? declaredTypeFactory)
    {
        public Type Type { get; } = type;
        public DescriptorFactory? ValueFactory { get; } = valueFactory;
        public DescriptorFactory? DeclaredTypeFactory { get; } = declaredTypeFactory;
    }
}
