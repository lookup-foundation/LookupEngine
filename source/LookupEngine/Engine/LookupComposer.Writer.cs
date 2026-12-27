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
using LookupEngine.Formatters;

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
        var formatTypeName = ReflectionFormatter.FormatTypeName(type);

        return new DecomposedObject
        {
            Name = descriptor.Name ?? formatTypeName,
            Description = description,
            RawValue = instance,
            TypeName = formatTypeName,
            TypeFullName = ReflectionFormatter.FormatTypeFullName(type, formatTypeName),
            Descriptor = descriptor,
            Members = members,
            HasMoreItems = _hasMoreItems
        };
    }

    private static DecomposedObject CreateStaticDecomposition(Type type, Descriptor descriptor, List<DecomposedMember> members)
    {
        var formatTypeName = ReflectionFormatter.FormatTypeName(type);

        return new DecomposedObject
        {
            Name = descriptor.Name ?? formatTypeName,
            Description = descriptor.Description,
            RawValue = type,
            TypeName = formatTypeName,
            TypeFullName = ReflectionFormatter.FormatTypeFullName(type, formatTypeName),
            Descriptor = descriptor,
            Members = members
        };
    }

    private DecomposedMember CreateEnumerableMember(DecomposedValue value, int index, MemberState state)
    {
        return new DecomposedMember
        {
            Depth = _depth,
            Value = value,
            Name = $"{ReflectionFormatter.FormatTypeName(MemberDeclaringType).Replace("[]", string.Empty)}[{index}]",
            MemberAttributes = MemberAttributes.Property,
            State = state,
            DeclaringTypeName = nameof(IEnumerable),
            DeclaringTypeFullName = $"{nameof(System)}.{nameof(System.Collections)}.{nameof(IEnumerable)}"
        };
    }

    private DecomposedMember CreateExtensionMember(object? value, MemberState state, string name, MemberAttributes attributes, Func<object?> handler)
    {
        var formatTypeName = ReflectionFormatter.FormatTypeName(MemberDeclaringType);

        return new DecomposedMember
        {
            Depth = _depth,
            Name = name,
            Value = CreateRuntimeValue(name, value),
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflectionFormatter.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = attributes,
            ComputationTime = TimeDiagnoser.GetElapsed().TotalMilliseconds,
            AllocatedBytes = MemoryDiagnoser.GetAllocatedBytes(),
            State = state,
            Evaluator = target => CreateComposer(Input).EvaluateDeferredExtension(target, name, handler)
        };
    }

    private DecomposedMember CreateEvaluatedMember(object? value, MemberState state, MemberInfo memberInfo, ParameterInfo[] parameters, Func<object?>? handler)
    {
        var formatTypeName = ReflectionFormatter.FormatTypeName(MemberDeclaringType);

        return new DecomposedMember
        {
            Depth = _depth,
            Value = CreateMemberValue(memberInfo, value),
            Name = ReflectionFormatter.FormatMemberName(memberInfo, parameters),
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflectionFormatter.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = ModifiersFormatter.FormatAttributes(memberInfo),
            MemberInfo = memberInfo,
            ComputationTime = TimeDiagnoser.GetElapsed().TotalMilliseconds,
            AllocatedBytes = MemoryDiagnoser.GetAllocatedBytes(),
            State = state,
            Evaluator = target => CreateComposer(Input).EvaluateDeferredMember(target, memberInfo, handler)
        };
    }

    private DecomposedMember CreateEventMember(object? value, MemberInfo memberInfo)
    {
        var formatTypeName = ReflectionFormatter.FormatTypeName(MemberDeclaringType);

        return new DecomposedMember
        {
            Depth = _depth,
            Value = CreateRuntimeValue(memberInfo.Name, value),
            Name = memberInfo.Name,
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflectionFormatter.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = ModifiersFormatter.FormatAttributes(memberInfo),
            MemberInfo = memberInfo,
            ComputationTime = TimeDiagnoser.GetElapsed().TotalMilliseconds,
            AllocatedBytes = MemoryDiagnoser.GetAllocatedBytes()
        };
    }

    private DecomposedMember CreateDeferredMember(MemberInfo memberInfo, Type returnType, ParameterInfo[] parameters, Func<object?>? handler, MemberState state)
    {
        return CreateUnevaluatedMember(memberInfo, returnType, parameters, state, target =>
        {
            CreateComposer(Input).EvaluateDeferredMember(target, memberInfo, handler);
        });
    }

    private DecomposedMember CreateDisabledMember(MemberInfo memberInfo, Type returnType, ParameterInfo[] parameters)
    {
        return CreateUnevaluatedMember(memberInfo, returnType, parameters, MemberState.Disabled, null);
    }

    private DecomposedMember CreateUnsupportedMember(MemberInfo memberInfo, Type returnType, ParameterInfo[] parameters)
    {
        return CreateUnevaluatedMember(memberInfo, returnType, parameters, MemberState.Unsupported, null);
    }

    /// <summary>
    ///     Create the member whose configuration failed
    /// </summary>
    /// <remarks>The failed configuration can disable the member. The engine never evaluates it.</remarks>
    private DecomposedMember CreateUnconfiguredMember(MemberInfo memberInfo, ParameterInfo[] parameters, Exception failure)
    {
        var formatTypeName = ReflectionFormatter.FormatTypeName(MemberDeclaringType);

        return new DecomposedMember
        {
            Depth = _depth,
            Name = ReflectionFormatter.FormatMemberName(memberInfo, parameters),
            Value = CreateRuntimeValue(memberInfo.Name, failure),
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflectionFormatter.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = ModifiersFormatter.FormatAttributes(memberInfo),
            MemberInfo = memberInfo,
            State = MemberState.Disabled
        };
    }

    private DecomposedMember CreateUnevaluatedMember(MemberInfo memberInfo, Type returnType, ParameterInfo[] parameters, MemberState state, Action<DecomposedMember>? evaluator)
    {
        var formatTypeName = ReflectionFormatter.FormatTypeName(MemberDeclaringType);
        var returnTypeName = ReflectionFormatter.FormatTypeName(returnType);

        return new DecomposedMember
        {
            Depth = _depth,
            Name = ReflectionFormatter.FormatMemberName(memberInfo, parameters),
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflectionFormatter.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = ModifiersFormatter.FormatAttributes(memberInfo),
            MemberInfo = memberInfo,
            State = state,
            Evaluator = evaluator,
            Value = new DecomposedValue
            {
                RawValue = null,
                Name = string.Empty,
                TypeName = returnTypeName,
                TypeFullName = ReflectionFormatter.FormatTypeFullName(returnType, returnTypeName)
            }
        };
    }

    private DecomposedMember CreateDeferredExtension(string name, MemberAttributes attributes, Func<object?> handler, MemberState state)
    {
        var formatTypeName = ReflectionFormatter.FormatTypeName(MemberDeclaringType);

        return new DecomposedMember
        {
            Depth = _depth,
            Name = name,
            Value = CreateNullableValue(),
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflectionFormatter.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = attributes,
            State = state,
            Evaluator = target => CreateComposer(Input).EvaluateDeferredExtension(target, name, handler)
        };
    }

    private DecomposedMember CreateExtensionResultMember(string name, MemberAttributes attributes, MemberState state)
    {
        var formatTypeName = ReflectionFormatter.FormatTypeName(MemberDeclaringType);

        return new DecomposedMember
        {
            Depth = _depth,
            Name = name,
            Value = CreateNullableValue(),
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflectionFormatter.FormatTypeFullName(MemberDeclaringType, formatTypeName),
            MemberAttributes = attributes,
            State = state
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
            State = member.State == MemberState.Evaluated ? MemberState.Failed : member.State
        };
    }

    /// <summary>
    ///     Create the result of a path that ended at a step without a member
    /// </summary>
    private DecomposedMember CreateMissingMember(string name, Type type, Exception exception)
    {
        var formatTypeName = ReflectionFormatter.FormatTypeName(type);

        return new DecomposedMember
        {
            Depth = _depth,
            Name = name,
            Value = CreateRuntimeValue(name, exception),
            State = MemberState.Failed,
            DeclaringTypeName = formatTypeName,
            DeclaringTypeFullName = ReflectionFormatter.FormatTypeFullName(type, formatTypeName)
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
        var formatTypeName = ReflectionFormatter.FormatTypeName(valueType);

        return new DecomposedValue
        {
            RawValue = value,
            Name = valueDescriptor.Name ?? formatTypeName,
            Description = description,
            TypeName = formatTypeName,
            TypeFullName = ReflectionFormatter.FormatTypeFullName(valueType, formatTypeName),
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
        var formatTypeName = ReflectionFormatter.FormatTypeName(typeof(void));

        return new DecomposedValue
        {
            RawValue = null,
            Name = string.Empty,
            TypeName = formatTypeName,
            TypeFullName = ReflectionFormatter.FormatTypeFullName(typeof(void), formatTypeName)
        };
    }
}
