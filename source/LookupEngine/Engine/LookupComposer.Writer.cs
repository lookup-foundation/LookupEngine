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
    ///     Write a nullable object to the decomposition result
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
    ///     Write an object metadata to the decomposition result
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

    private void WriteEnumerableMember(object? value, int index)
    {
        var member = new DecomposedMember
        {
            Depth = _depth,
            Value = CreateRuntimeValue(nameof(IEnumerable), value),
            Name = $"{ReflexionFormater.FormatTypeName(MemberDeclaringType).Replace("[]", string.Empty)}[{index}]",
            MemberAttributes = MemberAttributes.Property,
            DeclaringTypeName = nameof(IEnumerable),
            DeclaringTypeFullName = $"{nameof(System)}.{nameof(System.Collections)}.{nameof(IEnumerable)}"
        };

        DecomposedMembers.Add(member);
    }

    private protected void WriteExtensionMember(object? value, string name, MemberAttributes attributes, Action<DecomposedMember> evaluator)
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(MemberDeclaringType);

        var member = new DecomposedMember
        {
            Depth = _depth,
            Name = name,
            Value = CreateRuntimeValue(name, value),
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflexionFormater.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = attributes,
            ComputationTime = TimeDiagnoser.GetElapsed().TotalMilliseconds,
            AllocatedBytes = MemoryDiagnoser.GetAllocatedBytes(),
            Evaluator = evaluator
        };

        DecomposedMembers.Add(member);
    }

    private void WriteDecompositionMember(object? value, MemberInfo memberInfo, Action<DecomposedMember> evaluator)
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(MemberDeclaringType);

        var member = new DecomposedMember
        {
            Depth = _depth,
            Value = CreateRuntimeValue(memberInfo.Name, value),
            Name = memberInfo.Name,
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflexionFormater.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = ModifiersFormater.FormatAttributes(memberInfo),
            MemberInfo = memberInfo,
            ComputationTime = TimeDiagnoser.GetElapsed().TotalMilliseconds,
            AllocatedBytes = MemoryDiagnoser.GetAllocatedBytes(),
            Evaluator = evaluator
        };

        DecomposedMembers.Add(member);
    }

    private void WriteDecompositionMember(object? value, MemberInfo memberInfo, ParameterInfo[] parameters, Action<DecomposedMember> evaluator)
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(MemberDeclaringType);

        var member = new DecomposedMember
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
            Evaluator = evaluator
        };

        DecomposedMembers.Add(member);
    }

    private void WriteEventMember(object? value, MemberInfo memberInfo)
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(MemberDeclaringType);

        var member = new DecomposedMember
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

        DecomposedMembers.Add(member);
    }

    private void WriteDeferredMember(MemberInfo memberInfo, Type returnType, ParameterInfo[] parameters, Func<object?>? handler, MemberEvaluationPolicy policy)
    {
        WriteUnevaluatedMember(memberInfo, returnType, parameters, policy, target =>
        {
            CreateEvaluationComposer().EvaluateDeferredMember(target, memberInfo, handler);
        });
    }

    private void WriteDisabledMember(MemberInfo memberInfo, Type returnType, ParameterInfo[] parameters)
    {
        WriteUnevaluatedMember(memberInfo, returnType, parameters, MemberEvaluationPolicy.Disabled, null);
    }

    private void WriteUnsupportedMember(MemberInfo memberInfo, Type returnType, ParameterInfo[] parameters)
    {
        WriteUnevaluatedMember(memberInfo, returnType, parameters, MemberEvaluationPolicy.Unsupported, null);
    }

    private void WriteUnevaluatedMember(MemberInfo memberInfo, Type returnType, ParameterInfo[] parameters, MemberEvaluationPolicy policy, Action<DecomposedMember>? evaluator)
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(MemberDeclaringType);
        var returnTypeName = ReflexionFormater.FormatTypeName(returnType);

        var member = new DecomposedMember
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

        DecomposedMembers.Add(member);
    }

    private protected void WriteDeferredExtension(string name, MemberAttributes attributes, Func<object?> handler, MemberEvaluationPolicy policy)
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(MemberDeclaringType);

        var member = new DecomposedMember
        {
            Depth = _depth,
            Name = name,
            Value = CreateNullableValue(),
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflexionFormater.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = attributes,
            EvaluationPolicy = policy,
            Evaluator = target => CreateEvaluationComposer().EvaluateDeferredExtension(target, name, handler)
        };

        DecomposedMembers.Add(member);
    }

    private protected void WriteExtensionResultMember(string name, MemberAttributes attributes, MemberEvaluationPolicy policy)
    {
        var formatTypeName = ReflexionFormater.FormatTypeName(MemberDeclaringType);

        var member = new DecomposedMember
        {
            Depth = _depth,
            Name = name,
            Value = CreateNullableValue(),
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflexionFormater.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = attributes,
            EvaluationPolicy = policy
        };

        DecomposedMembers.Add(member);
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
