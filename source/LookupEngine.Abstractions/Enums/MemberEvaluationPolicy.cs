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
///     The evaluation state of a decomposed member.
/// </summary>
public enum MemberEvaluationPolicy
{
    /// <summary>The member was evaluated eagerly during decomposition.</summary>
    Evaluated = 0,

    /// <summary>
    ///     The <c>EvaluationPolicy</c> option or the descriptor defers the member. <see cref="DecomposedMember.Evaluate()" /> evaluates it.
    /// </summary>
    Deferred = 1,

    /// <summary>
    ///     The descriptor disables the member, or the descriptor of the declaring type failed in its constructor or in its configuration.
    /// </summary>
    /// <remarks>If the descriptor failed, the value of the member is the exception of the descriptor.</remarks>
    Disabled = 2,

    /// <summary>
    ///     The member cannot be evaluated by the engine.
    /// </summary>
    Unsupported = 3,

    /// <summary>
    ///     The <c>DeferEvaluation</c> option lists the member without evaluating it. <see cref="DecomposedMember.Evaluate()" /> evaluates it.
    /// </summary>
    /// <remarks>If the option is <see langword="false" />, the engine evaluates the member during the decomposition.</remarks>
    Pending = 4
}
