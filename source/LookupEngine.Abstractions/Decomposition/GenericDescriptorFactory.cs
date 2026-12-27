namespace LookupEngine.Abstractions.Decomposition;

/// <summary>
///     Represents the descriptor factories of all closed types of a generic type.
/// </summary>
/// <param name="factoryType">The generic type of the factories. It derives from <see cref="DescriptorFactory" /> and has the type parameters of the described type.</param>
internal sealed class GenericDescriptorFactory(Type factoryType) : DescriptorFactory
{
    /// <summary>
    ///     Creates the descriptor factory of a closed type.
    /// </summary>
    public DescriptorFactory CreateFactory(Type type)
    {
        return (DescriptorFactory)Activator.CreateInstance(factoryType.MakeGenericType(type.GetGenericArguments()))!;
    }

    /// <inheritdoc />
    public override Descriptor Create(object? value)
    {
        throw new ArgumentException("An object isn't an instance of an open generic type.", nameof(value));
    }
}
