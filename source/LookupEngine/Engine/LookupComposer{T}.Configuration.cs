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

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Enums;

// ReSharper disable once CheckNamespace
namespace LookupEngine;

[SuppressMessage("ReSharper", "SuspiciousTypeConversion.Global")]
public partial class LookupComposer<TContext> : IMemberConfigurator<TContext>
{
    MemberResolverBuilder<TContext> IMemberConfigurator<TContext>.Member(string name)
    {
        return new MemberResolverBuilder<TContext>(name, AddContextMemberRegistration);
    }

    ExtensionBuilder<TContext> IMemberConfigurator<TContext>.Extension(string name)
    {
        return new ExtensionBuilder<TContext>(name, AddContextExtensionRegistration, AddExtensionRegistration);
    }

    private protected override void ConfigureMembers()
    {
        base.ConfigureMembers();

        if (MemberDeclaringDescriptor is IDescriptorConfigurator<TContext> configurator && DeclaresOwnImplementation(configurator, typeof(IDescriptorConfigurator<TContext>)))
        {
            configurator.Configure(this);
        }
    }

    private void AddContextMemberRegistration(string name, Func<ParameterInfo[], bool>? predicate, Func<TContext, object?>? handler, MemberEvaluationPolicy? evaluationPolicy)
    {
        var options = _options;
        var wrapped = handler is null ? null : new Func<object?>(() => handler.Invoke(options.Context));
        AddMemberRegistration(name, predicate, wrapped, evaluationPolicy);
    }

    private void AddContextExtensionRegistration(string name, MemberAttributes attributes, Func<TContext, object?> handler, MemberEvaluationPolicy? evaluationPolicy)
    {
        var options = _options;
        AddExtensionRegistration(name, attributes, () => handler.Invoke(options.Context), evaluationPolicy);
    }
}
