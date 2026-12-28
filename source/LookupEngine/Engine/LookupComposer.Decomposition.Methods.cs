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

using System.Reflection;
using LookupEngine.Abstractions.Enums;
using LookupEngine.Reflection;

// ReSharper disable once CheckNamespace
namespace LookupEngine;

public partial class LookupComposer
{
    /// <summary>
    ///     Add methods to the decomposition
    /// </summary>
    private void DecomposeMethods(DeclaredMembers declaredMembers)
    {
        foreach (var member in declaredMembers.Methods)
        {
            FindConfiguration(member, out var handler, out var configuredState, out var conditionFailure);

            if (conditionFailure is not null)
            {
                DecomposedMembers.Add(CreateUnconfiguredMember(member, conditionFailure));
                continue;
            }

            if (configuredState == MemberState.Disabled)
            {
                DecomposedMembers.Add(CreateDisabledMember(member));
                continue;
            }

            if (handler is null && !member.IsReadable)
            {
                if (!_options.IncludeUnsupported)
                {
                    continue;
                }

                DecomposedMembers.Add(CreateUnsupportedMember(member));
                continue;
            }

            if (_declaringDescriptorFailure is not null)
            {
                DecomposedMembers.Add(CreateUnconfiguredMember(member, _declaringDescriptorFailure));
                continue;
            }

            var allowEvaluation = configuredState switch
            {
                MemberState.Evaluated => true,
                MemberState.Deferred => false,
                _ => _options.EvaluationPolicy.IsEvaluationAllowed((MethodInfo)member.MemberInfo, MemberDeclaringType.Type)
            };

            if (!allowEvaluation)
            {
                DecomposedMembers.Add(CreateDeferredMember(member, handler, MemberState.Deferred));
                continue;
            }

            if (_options.DeferEvaluation)
            {
                DecomposedMembers.Add(CreateDeferredMember(member, handler, MemberState.Pending));
                continue;
            }

            var state = Evaluate(member, handler, out var value);
            DecomposedMembers.Add(CreateEvaluatedMember(value, state, member, handler));
        }
    }
}
