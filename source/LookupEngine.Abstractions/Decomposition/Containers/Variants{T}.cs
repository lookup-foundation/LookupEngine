// Copyright (c) Lookup Foundation and Contributors
//
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
//
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using System.Collections;

namespace LookupEngine.Abstractions.Decomposition.Containers;

/// <summary>
///     Represents a collection of variants
/// </summary>
/// <typeparam name="T">The variant type</typeparam>
/// <param name="capacity">The initial variants capacity. Required for atomic performance optimizations</param>
[PublicAPI]
internal sealed class Variants<T>(int capacity) : IVariantsCollection<T>, IReadOnlyCollection<Variant>
{
    private readonly List<Variant> _items = new(capacity);

    /// <summary>
    ///     Gets the number of variants
    /// </summary>
    public int Count => _items.Count;

    IEnumerator IEnumerable.GetEnumerator()
    {
        return _items.GetEnumerator();
    }

    IEnumerator<Variant> IEnumerable<Variant>.GetEnumerator()
    {
        return _items.GetEnumerator();
    }

    /// <summary>
    ///     The value of the stored variants
    /// </summary>
    public object? Value => _items.Count == 1 ? _items[0].Value : this;

    /// <summary>
    ///     The exception of the only stored variant
    /// </summary>
    public Exception? Exception => _items.Count == 1 ? _items[0].Exception : null;

    /// <summary>
    ///     The description of the evaluation context
    /// </summary>
    public string? Description => _items.Count == 1 ? _items[0].Description : null;

    /// <summary>
    ///     Adds a new variant
    /// </summary>
    /// <param name="result">The evaluated value</param>
    /// <returns>The variant collection with a new value</returns>
    public IVariantsCollection<T> Add(T? result)
    {
        if (result is null)
        {
            return this;
        }

        if (result is ICollection { Count: 0 })
        {
            return this;
        }

        _items.Add(new Variant(result));

        return this;
    }

    /// <summary>
    ///     Adds a new variant with description
    /// </summary>
    /// <param name="result">The evaluated value</param>
    /// <param name="description">The description of the evaluation context</param>
    /// <returns>The variant collection with a new value</returns>
    public IVariantsCollection<T> Add(T? result, string description)
    {
        if (result is null)
        {
            return this;
        }

        if (result is ICollection { Count: 0 })
        {
            return this;
        }

        _items.Add(new Variant(result, description));

        return this;
    }

    /// <summary>
    ///     Evaluates a value and adds it as a new variant with description
    /// </summary>
    /// <param name="resolve">The function that returns the value</param>
    /// <param name="description">The description of the evaluation context</param>
    /// <returns>The variant collection with a new value or with the exception of the evaluation</returns>
    public IVariantsCollection<T> Add(Func<T?> resolve, string description)
    {
        ArgumentNullException.ThrowIfNull(resolve);

        T? result;
        try
        {
            result = resolve.Invoke();
        }
        catch (Exception exception)
        {
            _items.Add(new Variant(null, description) { Exception = exception });
            return this;
        }

        return Add(result, description);
    }
}
