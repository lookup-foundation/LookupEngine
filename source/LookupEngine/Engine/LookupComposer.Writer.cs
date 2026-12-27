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
using System.Reflection;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Abstractions.Enums;
using LookupEngine.Formaters;

// ReSharper disable once CheckNamespace
namespace LookupEngine;

public partial class LookupComposer
{
    /// <summary>
    ///     Create the decomposition of a null value
    /// </summary>
    private protected static DecomposedObject CreateNullableDecomposition()
    {
        return new DecomposedObject
        {
            Name = $"{nameof(System)}.{nameof(Object)}",
            RawValue = null,
            TypeName = nameof(Object),
            TypeFullName = $"{nameof(System)}.{nameof(Object)}"
        };
    }

    /// <summary>
    ///     Create the decomposition of an object from its metadata
    /// </summary>
    private DecomposedObject CreateInstanceDecomposition(object instance, Type type, Descriptor descriptor, string? description, List<DecomposedMember> members)
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(type);
        var hasUnknownName = descriptor.Name is null ||
                             type.Namespace is null ||
                             descriptor.Name!.StartsWith(type.Namespace, StringComparison.OrdinalIgnoreCase);

        return new DecomposedObject
        {
            Name = hasUnknownName ? formatTypeName : descriptor.Name!,
            Description = description,
            RawValue = instance,
            TypeName = formatTypeName,
            TypeFullName = ReflexionFormater.FormatTypeFullName(type, formatTypeName),
            Descriptor = descriptor,
            Members = members,
            HasMoreItems = _hasMoreItems
        };
    }

    private static DecomposedObject CreateStaticDecomposition(Type type, Descriptor descriptor, List<DecomposedMember> members)
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(type);
        var hasUnknownName = descriptor.Name is null ||
                             type.Namespace is null ||
                             descriptor.Name!.StartsWith(type.Namespace, StringComparison.OrdinalIgnoreCase);

        return new DecomposedObject
        {
            Name = hasUnknownName ? formatTypeName : descriptor.Name!,
            Description = descriptor.Description,
            RawValue = type,
            TypeName = formatTypeName,
            TypeFullName = ReflexionFormater.FormatTypeFullName(type, formatTypeName),
            Descriptor = descriptor,
            Members = members
        };
    }

    private DecomposedMember CreateEnumerableMember(DecomposedValue value, int index)
    {
        return new DecomposedMember
        {
            Depth = _depth,
            Value = value,
            Name = $"{ReflexionFormater.FormatTypeName(MemberDeclaringType).Replace("[]", string.Empty)}[{index}]",
            MemberAttributes = MemberAttributes.Property,
            DeclaringTypeName = nameof(IEnumerable),
            DeclaringTypeFullName = $"{nameof(System)}.{nameof(System.Collections)}.{nameof(IEnumerable)}"
        };
    }

    private DecomposedMember CreateExtensionMember(object? value, string name, MemberAttributes attributes, Func<object?> handler)
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(MemberDeclaringType);

        return new DecomposedMember
        {
            Depth = _depth,
            Name = name,
            Value = CreateRuntimeValue(name, value),
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflexionFormater.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = attributes,
            ComputationTime = TimeDiagnoser.GetElapsed().TotalMilliseconds,
            AllocatedBytes = MemoryDiagnoser.GetAllocatedBytes(),
            Evaluator = target => CreateComposer(Input).EvaluateDeferredExtension(target, name, handler)
        };
    }

    private DecomposedMember CreateEvaluatedMember(object? value, MemberInfo memberInfo, ParameterInfo[] parameters, Func<object?>? handler)
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(MemberDeclaringType);

        return new DecomposedMember
        {
            Depth = _depth,
            Value = CreateMemberValue(memberInfo, value),
            Name = ReflexionFormater.FormatMemberName(memberInfo, parameters),
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflexionFormater.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = ModifiersFormater.FormatAttributes(memberInfo),
            MemberInfo = memberInfo,
            ComputationTime = TimeDiagnoser.GetElapsed().TotalMilliseconds,
            AllocatedBytes = MemoryDiagnoser.GetAllocatedBytes(),
            Evaluator = target => CreateComposer(Input).EvaluateDeferredMember(target, memberInfo, handler)
        };
    }

    private DecomposedMember CreateEventMember(object? value, MemberInfo memberInfo)
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(MemberDeclaringType);

        return new DecomposedMember
        {
            Depth = _depth,
            Value = CreateRuntimeValue(memberInfo.Name, value),
            Name = memberInfo.Name,
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflexionFormater.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = ModifiersFormater.FormatAttributes(memberInfo),
            MemberInfo = memberInfo,
            ComputationTime = TimeDiagnoser.GetElapsed().TotalMilliseconds,
            AllocatedBytes = MemoryDiagnoser.GetAllocatedBytes()
        };
    }

    private DecomposedMember CreateDeferredMember(MemberInfo memberInfo, Type returnType, ParameterInfo[] parameters, Func<object?>? handler, MemberEvaluationPolicy policy)
    {
        return CreateUnevaluatedMember(memberInfo, returnType, parameters, policy, target =>
        {
            CreateComposer(Input).EvaluateDeferredMember(target, memberInfo, handler);
        });
    }

    private DecomposedMember CreateDisabledMember(MemberInfo memberInfo, Type returnType, ParameterInfo[] parameters)
    {
        return CreateUnevaluatedMember(memberInfo, returnType, parameters, MemberEvaluationPolicy.Disabled, null);
    }

    private DecomposedMember CreateUnsupportedMember(MemberInfo memberInfo, Type returnType, ParameterInfo[] parameters)
    {
        return CreateUnevaluatedMember(memberInfo, returnType, parameters, MemberEvaluationPolicy.Unsupported, null);
    }

    /// <summary>
    ///     Create the member of a type whose descriptor failed
    /// </summary>
    /// <remarks>The failed descriptor can disable the member, so the engine never evaluates it.</remarks>
    private DecomposedMember CreateUnconfiguredMember(MemberInfo memberInfo, ParameterInfo[] parameters, Exception failure)
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(MemberDeclaringType);

        return new DecomposedMember
        {
            Depth = _depth,
            Name = ReflexionFormater.FormatMemberName(memberInfo, parameters),
            Value = CreateRuntimeValue(memberInfo.Name, failure),
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflexionFormater.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = ModifiersFormater.FormatAttributes(memberInfo),
            MemberInfo = memberInfo,
            EvaluationPolicy = MemberEvaluationPolicy.Disabled
        };
    }

    private DecomposedMember CreateUnevaluatedMember(MemberInfo memberInfo, Type returnType, ParameterInfo[] parameters, MemberEvaluationPolicy policy, Action<DecomposedMember>? evaluator)
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(MemberDeclaringType);
        var returnTypeName = ReflexionFormater.FormatTypeName(returnType);

        return new DecomposedMember
        {
            Depth = _depth,
            Name = ReflexionFormater.FormatMemberName(memberInfo, parameters),
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflexionFormater.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = ModifiersFormater.FormatAttributes(memberInfo),
            MemberInfo = memberInfo,
            EvaluationPolicy = policy,
            Evaluator = evaluator,
            Value = new DecomposedValue
            {
                RawValue = null,
                Name = string.Empty,
                TypeName = returnTypeName,
                TypeFullName = ReflexionFormater.FormatTypeFullName(returnType, returnTypeName)
            }
        };
    }

    private DecomposedMember CreateDeferredExtension(string name, MemberAttributes attributes, Func<object?> handler, MemberEvaluationPolicy policy)
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(MemberDeclaringType);

        return new DecomposedMember
        {
            Depth = _depth,
            Name = name,
            Value = CreateNullableValue(),
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflexionFormater.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = attributes,
            EvaluationPolicy = policy,
            Evaluator = target => CreateComposer(Input).EvaluateDeferredExtension(target, name, handler)
        };
    }

    private DecomposedMember CreateExtensionResultMember(string name, MemberAttributes attributes, MemberEvaluationPolicy policy)
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(MemberDeclaringType);

        return new DecomposedMember
        {
            Depth = _depth,
            Name = name,
            Value = CreateNullableValue(),
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflexionFormater.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = attributes,
            EvaluationPolicy = policy
        };
    }

    /// <summary>
    ///     Create the result of a path that ended at the evaluated or disabled member
    /// </summary>
    private static DecomposedMember CreateFailedMember(DecomposedMember member, DecomposedValue value)
    {
        return new DecomposedMember
        {
            Depth = member.Depth,
            Name = member.Name,
            Value = value,
            DeclaringTypeName = member.DeclaringTypeName,
            DeclaringTypeFullName = member.DeclaringTypeFullName,
            MemberAttributes = member.MemberAttributes,
            MemberInfo = member.MemberInfo,
            ComputationTime = member.ComputationTime,
            AllocatedBytes = member.AllocatedBytes,
            EvaluationPolicy = member.EvaluationPolicy
        };
    }

    /// <summary>
    ///     Create the result of a path that ended at a step without a member
    /// </summary>
    private DecomposedMember CreateMissingMember(string name, Type type, Exception exception)
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(type);

        return new DecomposedMember
        {
            Depth = _depth,
            Name = name,
            Value = CreateRuntimeValue(name, exception),
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflexionFormater.FormatTypeFullName(type, formatTypeName)
        };
    }

    private DecomposedValue CreateMemberValue(MemberInfo memberInfo, object? value)
    {
        if (value is null && memberInfo is MethodInfo { ReturnType: var returnType } && returnType == typeof(void))
        {
            return CreateVoidValue();
        }

        return CreateRuntimeValue(memberInfo.Name, value);
    }

    private DecomposedValue CreateRuntimeValue(string targetMember, object? value)
    {
        if (value is null)
        {
            return CreateNullableValue();
        }

        if (value is IVariant { Value: null })
        {
            return CreateNullableValue();
        }

        value = RedirectValue(value, targetMember, out var valueDescriptor, out var description);

        var valueType = value.GetType();
        var formatTypeName = ReflexionFormater.FormatTypeName(valueType);
        var hasUnknownName = valueDescriptor.Name is null ||
                             valueType.Namespace is null ||
                             valueDescriptor.Name.StartsWith(valueType.Namespace, StringComparison.OrdinalIgnoreCase);

        return new DecomposedValue
        {
            RawValue = value,
            Name = hasUnknownName ? formatTypeName : valueDescriptor.Name!,
            Description = description,
            TypeName = formatTypeName,
            TypeFullName = ReflexionFormater.FormatTypeFullName(valueType, formatTypeName),
            Descriptor = valueDescriptor
        };
    }

    private DecomposedValue CreateNullableValue()
    {
        return new DecomposedValue
        {
            RawValue = null,
            Name = string.Empty,
            TypeName = nameof(Object),
            TypeFullName = $"{nameof(System)}.{nameof(Object)}"
        };
    }

    private static DecomposedValue CreateVoidValue()
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(typeof(void));

        return new DecomposedValue
        {
            RawValue = null,
            Name = string.Empty,
            TypeName = formatTypeName,
            TypeFullName = ReflexionFormater.FormatTypeFullName(typeof(void), formatTypeName)
        };
    }
}
