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

// ReSharper disable once CheckNamespace
namespace LookupEngine;

public partial class LookupComposer
{
    /// <summary>
    ///     Add methods to the decomposition
    /// </summary>
    private void DecomposeMethods(BindingFlags bindingFlags)
    {
        var members = MemberDeclaringType.GetMethods(bindingFlags);
        foreach (var member in members)
        {
            if (member.IsSpecialName)
            {
                continue;
            }

            if (member is { IsFamily: true, IsSecurityCritical: true })
            {
                continue; //Object-critical methods cause CLR exception
            }

            var parameters = member.GetParameters();
            TryLookupMember(member.Name, parameters, out var handler, out var evaluationOverride);

            if (evaluationOverride == MemberEvaluationPolicy.Disabled)
            {
                DecomposedMembers.Add(CreateDisabledMember(member, member.ReturnType, parameters));
                continue;
            }

            if (handler is null && parameters.Length > 0)
            {
                if (!_options.IncludeUnsupported)
                {
                    continue;
                }

                DecomposedMembers.Add(CreateUnsupportedMember(member, member.ReturnType, parameters));
                continue;
            }

            var allowEvaluation = !_options.DeferEvaluation && evaluationOverride switch
            {
                MemberEvaluationPolicy.Evaluated => true,
                MemberEvaluationPolicy.Deferred => false,
                _ => _options.EvaluationPolicy.IsEvaluationAllowed(member, MemberDeclaringType)
            };

            if (!allowEvaluation)
            {
                DecomposedMembers.Add(CreateDeferredMember(member, member.ReturnType, parameters, handler));
                continue;
            }

            TryEvaluate(member, handler, out var value);
            DecomposedMembers.Add(CreateEvaluatedMember(value, member, parameters, handler));
        }
    }
}
