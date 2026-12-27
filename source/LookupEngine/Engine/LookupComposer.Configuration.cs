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

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Enums;

// ReSharper disable once CheckNamespace
namespace LookupEngine;

[SuppressMessage("ReSharper", "SuspiciousTypeConversion.Global")]
public partial class LookupComposer : IMemberConfigurator
{
    private static readonly ConcurrentDictionary<(Type Descriptor, Type Interface), bool> ImplementationOwnerCache = new();
    private readonly List<ExtensionRegistration> _extensionRegistrations = [];

    private readonly Dictionary<string, List<MemberRegistration>> _memberRegistrations = new();

    private HashSet<(Type Descriptor, string Name)>? _decomposedExtensions;

    /// <summary>
    ///     Configures an existing member of the described type by name
    /// </summary>
    public MemberResolverBuilder Member(string name)
    {
        return new MemberResolverBuilder(name, AddMemberRegistration);
    }

    /// <summary>
    ///     Defines a synthetic member that the described type does not have
    /// </summary>
    public ExtensionBuilder Extension(string name)
    {
        return new ExtensionBuilder(name, AddExtensionRegistration, AddExtensionRegistration);
    }

    /// <summary>
    ///     Describe the type of the current hierarchy level and collect the configuration of its members
    /// </summary>
    private void ConfigureDeclaringType(object? value)
    {
        MemberDeclaringDescriptor = DescribeMembers(value, MemberDeclaringType, out _declaringDescriptorFailure);

        try
        {
            ConfigureMembers();
        }
        catch (Exception exception)
        {
            _declaringDescriptorFailure = exception;
            _memberRegistrations.Clear();
            _extensionRegistrations.Clear();
        }
    }

    /// <summary>
    ///     Collect the descriptor configuration for the current hierarchy level
    /// </summary>
    private protected virtual void ConfigureMembers()
    {
        _memberRegistrations.Clear();
        _extensionRegistrations.Clear();

        if (MemberDeclaringDescriptor is IDescriptorConfigurator configurator && DeclaresOwnImplementation(configurator, typeof(IDescriptorConfigurator)))
        {
            configurator.Configure(this);
        }
    }

    /// <summary>
    ///     Add the registered extensions after the real members
    /// </summary>
    /// <remarks>
    ///     The descriptor of an interface or of <see cref="object" /> configures several hierarchy levels.
    ///     The result contains its extension only at the first of them.
    /// </remarks>
    private void DecomposeExtensions(bool hasNextLevel)
    {
        if (!_options.EnableExtensions || _extensionRegistrations.Count == 0)
        {
            return;
        }

        var descriptorType = MemberDeclaringDescriptor.GetType();
        foreach (var registration in _extensionRegistrations)
        {
            if (!IsIncluded(registration))
            {
                continue;
            }

            if (_decomposedExtensions is null || !_decomposedExtensions.Contains((descriptorType, registration.Name)))
            {
                DecomposedMembers.Add(DecomposeExtension(registration));
            }
        }

        if (!hasNextLevel)
        {
            return;
        }

        _decomposedExtensions ??= [];
        foreach (var registration in _extensionRegistrations)
        {
            _decomposedExtensions.Add((descriptorType, registration.Name));
        }
    }

    /// <summary>
    ///     Check the extension against the options of the decomposition
    /// </summary>
    private bool IsIncluded(ExtensionRegistration registration)
    {
        if ((registration.Attributes & MemberAttributes.Static) != 0 && !_options.IncludeStaticMembers)
        {
            return false;
        }

        return registration.Handler is not null || _options.IncludeUnsupported;
    }

    /// <summary>
    ///     Decompose the extension at the current hierarchy level
    /// </summary>
    private DecomposedMember DecomposeExtension(ExtensionRegistration registration)
    {
        var (name, attributes, handler, evaluationPolicy) = registration;
        if (handler is null)
        {
            return CreateExtensionResultMember(name, attributes, evaluationPolicy);
        }

        if (evaluationPolicy == MemberEvaluationPolicy.Deferred)
        {
            return CreateDeferredExtension(name, attributes, handler, MemberEvaluationPolicy.Deferred);
        }

        if (_options.DeferEvaluation)
        {
            return CreateDeferredExtension(name, attributes, handler, MemberEvaluationPolicy.Pending);
        }

        return EvaluateExtension(name, attributes, handler, out _);
    }

    /// <summary>
    ///     Evaluate the extension at the current hierarchy level
    /// </summary>
    private DecomposedMember EvaluateExtension(string name, MemberAttributes attributes, Func<object?> handler, out bool isEvaluated)
    {
        try
        {
            var member = CreateExtensionMember(EvaluateValue(handler), name, attributes, handler);
            isEvaluated = true;
            return member;
        }
        catch (Exception exception)
        {
            isEvaluated = false;
            return CreateExtensionMember(exception, name, attributes, handler);
        }
    }

    /// <summary>
    ///     Find the member configuration matching the member name and runtime parameters
    /// </summary>
    private bool TryLookupMember(string name, ParameterInfo[] parameters, out Func<object?>? handler, out MemberEvaluationPolicy? evaluationPolicy)
    {
        handler = null;
        evaluationPolicy = null;

        if (!_memberRegistrations.TryGetValue(name, out var registrations))
        {
            return false;
        }

        foreach (var registration in registrations)
        {
            if (registration.Predicate is not null && !registration.Predicate.Invoke(parameters))
            {
                continue;
            }

            handler = registration.Handler;
            evaluationPolicy = registration.EvaluationPolicy;
            return true;
        }

        return false;
    }

    private protected void AddMemberRegistration(string name, Func<ParameterInfo[], bool>? predicate, Func<object?>? handler, MemberEvaluationPolicy? evaluationPolicy)
    {
        if (!_memberRegistrations.TryGetValue(name, out var registrations))
        {
            registrations = new List<MemberRegistration>(1);
            _memberRegistrations[name] = registrations;
        }

        registrations.Add(new MemberRegistration(predicate, handler, evaluationPolicy));
    }

    private protected void AddExtensionRegistration(string name, MemberAttributes attributes, Func<object?> handler, MemberEvaluationPolicy? evaluationPolicy)
    {
        _extensionRegistrations.Add(new ExtensionRegistration(name, attributes, handler, evaluationPolicy ?? MemberEvaluationPolicy.Evaluated));
    }

    private protected void AddExtensionRegistration(string name, MemberAttributes attributes, MemberEvaluationPolicy evaluationPolicy)
    {
        _extensionRegistrations.Add(new ExtensionRegistration(name, attributes, Handler: null, evaluationPolicy));
    }

    /// <summary>
    ///     Checks whether the descriptor type declares its own implementation of the given interface
    /// </summary>
    private protected static bool DeclaresOwnImplementation(IDescriptorCollector descriptor, Type interfaceType)
    {
        var type = descriptor.GetType();
        var key = (type, interfaceType);

        if (ImplementationOwnerCache.TryGetValue(key, out var owns))
        {
            return owns;
        }

        var map = type.GetInterfaceMap(interfaceType);
        owns = map.TargetMethods[0].DeclaringType == type;
        ImplementationOwnerCache[key] = owns;

        return owns;
    }

    /// <summary>
    ///     A descriptor-declared configuration of a member
    /// </summary>
    private readonly struct MemberRegistration(Func<ParameterInfo[], bool>? predicate, Func<object?>? handler, MemberEvaluationPolicy? evaluationPolicy)
    {
        public readonly Func<ParameterInfo[], bool>? Predicate = predicate;
        public readonly Func<object?>? Handler = handler;
        public readonly MemberEvaluationPolicy? EvaluationPolicy = evaluationPolicy;
    }

    /// <summary>
    ///     A descriptor-declared extension
    /// </summary>
    private readonly record struct ExtensionRegistration(string Name, MemberAttributes Attributes, Func<object?>? Handler, MemberEvaluationPolicy EvaluationPolicy);
}
