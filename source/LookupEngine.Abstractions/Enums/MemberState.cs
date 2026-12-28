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

namespace LookupEngine.Abstractions.Enums;

/// <summary>
///     Specifies the state of a decomposed member.
/// </summary>
public enum MemberState
{
    /// <summary>
    ///     The member returned its value. The value can be an exception.
    /// </summary>
    Evaluated = 0,

    /// <summary>
    ///     The member threw an exception. The exception is its value.
    /// </summary>
    /// <remarks>
    ///     If the enumeration of a collection throws an exception, the last item has this state.
    ///     If a member path ends before its last step at a member that isn't disabled or unsupported, the result of the path has this state.
    /// </remarks>
    Failed = 1,

    /// <summary>
    ///     The <c>DeferEvaluation</c> option lists the member without evaluating it. <see cref="DecomposedMember.Evaluate()" /> evaluates it.
    /// </summary>
    /// <remarks>If the option is <see langword="false" />, the engine evaluates the member during the decomposition.</remarks>
    Pending = 2,

    /// <summary>
    ///     The <c>EvaluationPolicy</c> option or the descriptor defers the member. <see cref="DecomposedMember.Evaluate()" /> evaluates it.
    /// </summary>
    Deferred = 3,

    /// <summary>
    ///     The descriptor disables the member, or the descriptor of the declaring type failed in its constructor or in its configuration.
    /// </summary>
    /// <remarks>If the descriptor failed, the value of the member is the exception of the descriptor.</remarks>
    Disabled = 4,

    /// <summary>
    ///     The engine can't evaluate the member.
    /// </summary>
    Unsupported = 5
}
