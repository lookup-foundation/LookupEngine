namespace LookupEngine.Abstractions.Decomposition;

/// <summary>
///     Represents the variants of a single member. A descriptor handler adds the values and returns the collection.
/// </summary>
/// <typeparam name="T">The element type of each added value.</typeparam>
public interface IVariantsCollection<in T> : IVariant
{
    /// <summary>
    ///     Adds a value to the collection and returns the collection for chaining.
    ///     Null values and empty collections are silently ignored.
    /// </summary>
    /// <param name="result">The value to add.</param>
    IVariantsCollection<T> Add(T? result);

    /// <summary>
    ///     Adds a value with a description to the collection and returns the collection for chaining.
    ///     Null values and empty collections are silently ignored.
    /// </summary>
    /// <param name="result">The value to add.</param>
    /// <param name="description">A description of the context in which this value was resolved.</param>
    IVariantsCollection<T> Add(T? result, string description);

    /// <summary>
    ///     Evaluates a value, adds it with a description to the collection, and returns the collection for chaining.
    ///     Null values and empty collections are silently ignored.
    /// </summary>
    /// <param name="resolve">The function that returns the value to add.</param>
    /// <param name="description">A description of the context in which this value was resolved.</param>
    /// <remarks>If <paramref name="resolve" /> throws an exception, the collection contains a variant with <see cref="IVariant.Exception" />. The other variants are unchanged.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="resolve" /> is <see langword="null" />.</exception>
    IVariantsCollection<T> Add(Func<T?> resolve, string description);
}
