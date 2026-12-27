namespace LookupEngine.Abstractions.Decomposition;

/// <summary>
///     Represents a builder that registers the descriptors of types and creates a <see cref="DescriptorMap" />.
/// </summary>
/// <remarks><see cref="DescriptorMap.GetDescriptor" /> defines the search order of the registered types.</remarks>
/// <example>
///     <code>
///         var descriptors = new DescriptorMapBuilder()
///             .Add&lt;Color&gt;(static color => new ColorDescriptor(color))
///             .Add&lt;Shape&gt;(static shape => new ShapeDescriptor(shape))
///             .Build();
///     </code>
/// </example>
[PublicAPI]
public sealed class DescriptorMapBuilder
{
    private readonly Dictionary<Type, DescriptorFactory> _factories = new();

    /// <summary>
    ///     Registers the descriptor of the objects of a type.
    /// </summary>
    /// <typeparam name="T">The described type: a class, a structure, an enumeration, or an interface.</typeparam>
    /// <param name="factory">A function that creates the descriptor of an object.</param>
    /// <returns>The <see cref="DescriptorMapBuilder" /> for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="factory" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">The builder already contains a descriptor of the type.</exception>
    /// <remarks>
    ///     <para>
    ///         The descriptor of <see cref="object" /> describes every object without another descriptor.
    ///         Only its factory receives <see langword="null" />: for a missing value and for the static members of a type.
    ///     </para>
    ///     <para>A nullable value type registers its underlying type.</para>
    /// </remarks>
    public DescriptorMapBuilder Add<T>(Func<T, Descriptor> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        var type = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
        if (!_factories.TryAdd(type, new DescriptorFactory<T>(factory)))
        {
            throw new ArgumentException($"The set already contains a descriptor of the type '{type}'. To replace a descriptor of another set, combine both sets.", nameof(factory));
        }

        return this;
    }

    /// <summary>
    ///     Registers the descriptors of the objects of all closed types of a generic type.
    /// </summary>
    /// <param name="type">The described open generic type.</param>
    /// <param name="factoryType">The open generic type of the factories. It derives from <see cref="DescriptorFactory" /> and has the type parameters of <paramref name="type" />.</param>
    /// <returns>The <see cref="DescriptorMapBuilder" /> for chaining.</returns>
    /// <remarks>The factories describe a value. The descriptor of an interface or of <see cref="object" /> configures the members of the type.</remarks>
    internal DescriptorMapBuilder Add(Type type, Type factoryType)
    {
        _factories.Add(type, new GenericDescriptorFactory(factoryType));
        return this;
    }

    /// <summary>
    ///     Creates the set of the registered descriptors.
    /// </summary>
    /// <returns>An immutable <see cref="DescriptorMap" />.</returns>
    /// <remarks>The set contains the registrations at the time of the call.</remarks>
    public DescriptorMap Build()
    {
        return new DescriptorMap(_factories);
    }
}
