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

using LookupEngine.Abstractions;
using LookupEngine.Options;

// ReSharper disable once CheckNamespace
namespace LookupEngine;

public partial class LookupComposer
{
    /// <summary>
    ///     Decomposes the object and all its members using the caller-supplied execution context, forwarding it to any context-aware descriptors and handlers registered in <paramref name="options" />.
    ///     Returns a well-defined result with no members for a <see langword="null" /> value.
    /// </summary>
    /// <param name="value">The object to decompose, or <see langword="null" />.</param>
    /// <param name="options">Controls which members are included, how they are evaluated, and the context passed to descriptors.</param>
    /// <typeparam name="TContext">The type of execution context passed through to context-aware descriptors.</typeparam>
    /// <returns>The decomposed object and its evaluated members.</returns>
    [Pure]
    public static DecomposedObject Decompose<TContext>(object? value, DecomposeOptions<TContext> options)
    {
        if (value is null)
        {
            return CreateNullableDecomposition();
        }

        return value switch
        {
            Type type => new LookupComposer<TContext>(value, options).DecomposeStatic(type),
            _ => new LookupComposer<TContext>(value, options).DecomposeInstance()
        };
    }

    /// <summary>
    ///     Decomposes the object's identity and type metadata without evaluating any members, forwarding the execution context to any context-aware descriptors.
    ///     Returns a well-defined result for a <see langword="null" /> value.
    /// </summary>
    /// <param name="value">The object to describe, or <see langword="null" />.</param>
    /// <param name="options">Controls descriptor resolution, optional redirection, and the context passed to descriptors.</param>
    /// <typeparam name="TContext">The type of execution context passed through to context-aware descriptors.</typeparam>
    /// <returns>The decomposed object with an empty <see cref="DecomposedObject.Members" /> list.</returns>
    [Pure]
    public static DecomposedObject DecomposeObject<TContext>(object? value, DecomposeOptions<TContext> options)
    {
        if (value is null)
        {
            return CreateNullableDecomposition();
        }

        return value switch
        {
            Type type => new LookupComposer<TContext>(value, options).DecomposeStaticObject(type),
            _ => new LookupComposer<TContext>(value, options).DecomposeInstanceObject()
        };
    }

    /// <summary>
    ///     Decomposes and evaluates all members of the object using the caller-supplied execution context, without producing a root object description.
    ///     Returns an empty list for a <see langword="null" /> value.
    /// </summary>
    /// <param name="value">The object whose members to decompose, or <see langword="null" />.</param>
    /// <param name="options">Controls which members are included, how they are evaluated, and the context passed to descriptors.</param>
    /// <typeparam name="TContext">The type of execution context passed through to context-aware descriptors.</typeparam>
    /// <returns>The evaluated members, or an empty list when <paramref name="value" /> is <see langword="null" />.</returns>
    [Pure]
    public static List<DecomposedMember> DecomposeMembers<TContext>(object? value, DecomposeOptions<TContext> options)
    {
        if (value is null)
        {
            return [];
        }

        return value switch
        {
            Type type => new LookupComposer<TContext>(value, options).DecomposeStaticMembers(type),
            _ => new LookupComposer<TContext>(value, options).DecomposeInstanceMembers()
        };
    }

    /// <summary>
    ///     Decomposes only the members that the paths select and passes the execution context to the descriptors.
    /// </summary>
    /// <param name="value">The object from which each path starts, or <see langword="null" />.</param>
    /// <param name="paths">The paths to the members and items.</param>
    /// <param name="options">Controls which members a path can select, how the engine describes them, and which context the descriptors receive.</param>
    /// <typeparam name="TContext">The type of the execution context.</typeparam>
    /// <returns>One member for each path, in the order of <paramref name="paths" />. Paths with the same result share one member.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="paths" /> or one of the paths is <see langword="null" />.</exception>
    /// <remarks>
    ///     <para>The <paramref name="options" /> that include members in a decomposition apply to each object on the way, such as <see cref="DecomposeOptions.IncludePrivateMembers" /> and <see cref="DecomposeOptions.EnableExtensions" />. If several types of the hierarchy declare the member, the path selects the member of the most derived type.</para>
    ///     <para>The engine evaluates each selected member once, regardless of <see cref="DecomposeOptions.EvaluationPolicy" />, <see cref="DecomposeOptions.DeferEvaluation" />, and a deferral by a descriptor. A disabled member keeps its state.</para>
    ///     <para>If a path ends before its last step, the result is the step at which it ended, and its value is an exception:</para>
    ///     <list type="bullet">
    ///         <item><description><see cref="MissingMemberException" /> if the object doesn't have the member or the item.</description></item>
    ///         <item><description><see cref="InvalidOperationException" /> if the value of the step is <see langword="null" /> or the member is disabled or unsupported.</description></item>
    ///         <item><description>The exception that the member threw.</description></item>
    ///         <item><description>The exception of the descriptor if the descriptor of the declaring type failed, or if no item has the key and the descriptor of an item failed.</description></item>
    ///     </list>
    /// </remarks>
    [Pure]
    public static List<DecomposedMember> DecomposeMembers<TContext>(object? value, IReadOnlyList<MemberPath> paths, DecomposeOptions<TContext> options)
    {
        ArgumentNullException.ThrowIfNull(paths);

        return new LookupComposer<TContext>(value ?? typeof(object), options).DecomposePaths(value, paths);
    }
}
