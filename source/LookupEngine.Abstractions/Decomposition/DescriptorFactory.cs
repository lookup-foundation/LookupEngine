namespace LookupEngine.Abstractions.Decomposition;

/// <summary>
///     Represents a function that creates the descriptor of an object of a type that is known only at run time.
/// </summary>
internal abstract class DescriptorFactory
{
    /// <summary>
    ///     Creates the descriptor of the object.
    /// </summary>
    /// <param name="value">The object to describe, or <see langword="null" />.</param>
    /// <returns>The descriptor of the object.</returns>
    /// <exception cref="ArgumentException"><paramref name="value" /> isn't an instance of the described type.</exception>
    public abstract Descriptor Create(object? value);
}

/// <summary>
///     Represents a function that creates the descriptor of an object of the described type.
/// </summary>
/// <typeparam name="T">The described type.</typeparam>
/// <param name="factory">The function that the caller registered.</param>
internal sealed class DescriptorFactory<T>(Func<T, Descriptor> factory) : DescriptorFactory
{
    /// <inheritdoc />
    public override Descriptor Create(object? value)
    {
        return value switch
        {
            T describedValue => factory.Invoke(describedValue),
            null when default(T) is null => factory.Invoke(default!),
            _ => throw new ArgumentException($"The value isn't an instance of the type '{typeof(T)}'.", nameof(value))
        };
    }
}
