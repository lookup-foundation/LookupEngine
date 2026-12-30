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
using LookupEngine.Reflection;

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
        var typeMetadata = TypeMetadata.Get(type);

        return new DecomposedObject
        {
            Name = descriptor.Name ?? typeMetadata.Name,
            Description = description,
            RawValue = instance,
            TypeName = typeMetadata.Name,
            TypeFullName = typeMetadata.FullName,
            Descriptor = descriptor,
            Members = members,
            HasMoreItems = _hasMoreItems
        };
    }

    private static DecomposedObject CreateStaticDecomposition(Type type, Descriptor descriptor, List<DecomposedMember> members)
    {
        var typeMetadata = TypeMetadata.Get(type);

        return new DecomposedObject
        {
            Name = descriptor.Name ?? typeMetadata.Name,
            Description = descriptor.Description,
            RawValue = type,
            TypeName = typeMetadata.Name,
            TypeFullName = typeMetadata.FullName,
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
            Name = $"{MemberDeclaringType.Name.Replace("[]", string.Empty)}[{index}]",
            MemberAttributes = MemberAttributes.Property,
            State = state,
            DeclaringTypeName = nameof(IEnumerable),
            DeclaringTypeFullName = $"{nameof(System)}.{nameof(System.Collections)}.{nameof(IEnumerable)}"
        };
    }

    private DecomposedMember CreateExtensionMember(object? value, MemberState state, string name, MemberAttributes attributes, Func<object?> handler)
    {
        return new DecomposedMember
        {
            Depth = _depth,
            Name = name,
            Value = CreateRuntimeValue(name, value),
            DeclaringTypeName = MemberDeclaringType.Name,
            DeclaringTypeFullName = MemberDeclaringType.FullName,
            MemberAttributes = attributes,
            ComputationTime = TimeDiagnoser.GetElapsed().TotalMilliseconds,
            AllocatedBytes = MemoryDiagnoser.GetAllocatedBytes(),
            State = state,
            Evaluator = target => CreateComposer(Input).EvaluateDeferredExtension(target, name, handler)
        };
    }

    private DecomposedMember CreateEvaluatedMember(object? value, MemberState state, MemberMetadata member, Func<object?>? handler)
    {
        return new DecomposedMember
        {
            Depth = _depth,
            Value = CreateMemberValue(member, value),
            Name = member.DisplayName,
            DeclaringTypeName = MemberDeclaringType.Name,
            DeclaringTypeFullName = MemberDeclaringType.FullName,
            MemberAttributes = member.Attributes,
            MemberInfo = member.MemberInfo,
            ComputationTime = TimeDiagnoser.GetElapsed().TotalMilliseconds,
            AllocatedBytes = MemoryDiagnoser.GetAllocatedBytes(),
            State = state,
            Evaluator = target => CreateComposer(Input).EvaluateDeferredMember(target, member, handler)
        };
    }

    private DecomposedMember CreateEventMember(object? value, MemberMetadata member)
    {
        return new DecomposedMember
        {
            Depth = _depth,
            Value = CreateRuntimeValue(member.MemberInfo.Name, value),
            Name = member.MemberInfo.Name,
            DeclaringTypeName = MemberDeclaringType.Name,
            DeclaringTypeFullName = MemberDeclaringType.FullName,
            MemberAttributes = member.Attributes,
            MemberInfo = member.MemberInfo,
            ComputationTime = TimeDiagnoser.GetElapsed().TotalMilliseconds,
            AllocatedBytes = MemoryDiagnoser.GetAllocatedBytes()
        };
    }

    private DecomposedMember CreateDeferredMember(MemberMetadata member, Func<object?>? handler, MemberState state)
    {
        return CreateUnevaluatedMember(member, state, target =>
        {
            CreateComposer(Input).EvaluateDeferredMember(target, member, handler);
        });
    }

    private DecomposedMember CreateDisabledMember(MemberMetadata member)
    {
        return CreateUnevaluatedMember(member, MemberState.Disabled, null);
    }

    private DecomposedMember CreateUnsupportedMember(MemberMetadata member)
    {
        return CreateUnevaluatedMember(member, MemberState.Unsupported, null);
    }

    /// <summary>
    ///     Create the member whose configuration failed
    /// </summary>
    /// <remarks>The failed configuration can disable the member. The engine never evaluates it.</remarks>
    private DecomposedMember CreateUnconfiguredMember(MemberMetadata member, Exception failure)
    {
        return new DecomposedMember
        {
            Depth = _depth,
            Name = member.DisplayName,
            Value = CreateRuntimeValue(member.MemberInfo.Name, failure),
            DeclaringTypeName = MemberDeclaringType.Name,
            DeclaringTypeFullName = MemberDeclaringType.FullName,
            MemberAttributes = member.Attributes,
            MemberInfo = member.MemberInfo,
            State = MemberState.Disabled
        };
    }

    private DecomposedMember CreateUnevaluatedMember(MemberMetadata member, MemberState state, Action<DecomposedMember>? evaluator)
    {
        var valueTypeMetadata = TypeMetadata.Get(member.ValueType);

        return new DecomposedMember
        {
            Depth = _depth,
            Name = member.DisplayName,
            DeclaringTypeName = MemberDeclaringType.Name,
            DeclaringTypeFullName = MemberDeclaringType.FullName,
            MemberAttributes = member.Attributes,
            MemberInfo = member.MemberInfo,
            State = state,
            Evaluator = evaluator,
            Value = new DecomposedValue
            {
                RawValue = null,
                Name = string.Empty,
                TypeName = valueTypeMetadata.Name,
                TypeFullName = valueTypeMetadata.FullName
            }
        };
    }

    private DecomposedMember CreateDeferredExtension(string name, MemberAttributes attributes, Func<object?> handler, MemberState state)
    {
        return new DecomposedMember
        {
            Depth = _depth,
            Name = name,
            Value = CreateNullableValue(),
            DeclaringTypeName = MemberDeclaringType.Name,
            DeclaringTypeFullName = MemberDeclaringType.FullName,
            MemberAttributes = attributes,
            State = state,
            Evaluator = target => CreateComposer(Input).EvaluateDeferredExtension(target, name, handler)
        };
    }

    private DecomposedMember CreateExtensionResultMember(string name, MemberAttributes attributes, MemberState state)
    {
        return new DecomposedMember
        {
            Depth = _depth,
            Name = name,
            Value = CreateNullableValue(),
            DeclaringTypeName = MemberDeclaringType.Name,
            DeclaringTypeFullName = MemberDeclaringType.FullName,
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
        var typeMetadata = TypeMetadata.Get(type);

        return new DecomposedMember
        {
            Depth = _depth,
            Name = name,
            Value = CreateRuntimeValue(name, exception),
            State = MemberState.Failed,
            DeclaringTypeName = typeMetadata.Name,
            DeclaringTypeFullName = typeMetadata.FullName
        };
    }

    private DecomposedValue CreateMemberValue(MemberMetadata member, object? value)
    {
        if (value is null && member.MemberInfo is MethodInfo && member.ValueType == typeof(void))
        {
            return CreateVoidValue();
        }

        return CreateRuntimeValue(member.MemberInfo.Name, value);
    }

    private DecomposedValue CreateRuntimeValue(string targetMember, object? value)
    {
        if (value is null)
        {
            return CreateNullableValue();
        }

        if (value is IVariant { Value: null, Exception: null })
        {
            return CreateNullableValue();
        }

        value = RedirectValue(value, targetMember, out var valueDescriptor, out var description);

        var valueType = value.GetType();
        var typeMetadata = TypeMetadata.Get(valueType);

        return new DecomposedValue
        {
            RawValue = value,
            Name = valueDescriptor.Name ?? typeMetadata.Name,
            Description = description,
            TypeName = typeMetadata.Name,
            TypeFullName = typeMetadata.FullName,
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
        var typeMetadata = TypeMetadata.Get(typeof(void));

        return new DecomposedValue
        {
            RawValue = null,
            Name = string.Empty,
            TypeName = typeMetadata.Name,
            TypeFullName = typeMetadata.FullName
        };
    }
}
