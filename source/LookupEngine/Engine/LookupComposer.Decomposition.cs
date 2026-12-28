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
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Descriptors;
using LookupEngine.Reflection;

// ReSharper disable once CheckNamespace
namespace LookupEngine;

public partial class LookupComposer
{
    private static readonly ObjectDescriptor UndescribedMembers = new(value: null);

    /// <summary>
    ///     Decompose the object instance and its structure
    /// </summary>
    [Pure]
    private DecomposedObject DecomposeInstance()
    {
        Input = RedirectValue(Input, out var instanceDescriptor, out var instanceDescription);

        var objectType = Input.GetType();
        var members = DecomposeInstanceMembers(objectType);
        return CreateInstanceDecomposition(Input, objectType, instanceDescriptor, instanceDescription, members);
    }

    /// <summary>
    ///     Decompose the object instance without a structure
    /// </summary>
    [Pure]
    private DecomposedObject DecomposeInstanceObject()
    {
        Input = RedirectValue(Input, out var instanceDescriptor, out var instanceDescription);

        var objectType = Input.GetType();
        return CreateInstanceDecomposition(Input, objectType, instanceDescriptor, instanceDescription, members: []);
    }

    /// <summary>
    ///     Decompose the static object and its structure
    /// </summary>
    [Pure]
    private DecomposedObject DecomposeStatic(Type type)
    {
        var staticDescriptor = DescribeValue(value: null, type);
        var members = DecomposeStaticMembers(type);
        return CreateStaticDecomposition(type, staticDescriptor, members);
    }

    /// <summary>
    ///     Decompose the static object without a structure
    /// </summary>
    [Pure]
    private DecomposedObject DecomposeStaticObject(Type type)
    {
        var staticDescriptor = DescribeValue(value: null, type);
        return CreateStaticDecomposition(type, staticDescriptor, members: []);
    }

    /// <summary>
    ///     Decompose the object instance structure
    /// </summary>
    [Pure]
    private List<DecomposedMember> DecomposeInstanceMembers()
    {
        return DecomposeInstanceMembers(Input.GetType());
    }

    /// <summary>
    ///     Decompose the object instance structure
    /// </summary>
    [Pure]
    private List<DecomposedMember> DecomposeInstanceMembers(Type objectType)
    {
        DecomposedMembers = new List<DecomposedMember>(32);

        var flags = GetInstanceFlags();
        var objectTypeHierarchy = GetTypeHierarchy(objectType);
        for (var i = objectTypeHierarchy.Count - 1; i >= 0; i--)
        {
            MemberDeclaringType = TypeMetadata.Get(objectTypeHierarchy[i]);
            ConfigureDeclaringType(Input);

            var declaredMembers = MemberDeclaringType.GetDeclaredMembers(flags);
            DecomposeFields(declaredMembers);
            DecomposeProperties(declaredMembers);
            DecomposeMethods(declaredMembers);
            DecomposeEvents(declaredMembers);
            DecomposeExtensions(hasNextLevel: i > 0);

            _depth--;
        }

        MemberDeclaringType = TypeMetadata.Get(objectType);
        AddEnumerableItems();

        return DecomposedMembers;
    }

    /// <summary>
    ///     Decompose the static object structure
    /// </summary>
    [Pure]
    private List<DecomposedMember> DecomposeStaticMembers(Type objectType)
    {
        DecomposedMembers = new List<DecomposedMember>(32);

        var flags = GetStaticFlags();
        var objectTypeHierarchy = GetTypeHierarchy(objectType);
        for (var i = objectTypeHierarchy.Count - 1; i >= 0; i--)
        {
            MemberDeclaringType = TypeMetadata.Get(objectTypeHierarchy[i]);
            ConfigureDeclaringType(value: null);

            var declaredMembers = MemberDeclaringType.GetDeclaredMembers(flags);
            DecomposeFields(declaredMembers);
            DecomposeProperties(declaredMembers);
            DecomposeMethods(declaredMembers);
            DecomposeExtensions(hasNextLevel: i > 0);

            _depth--;
        }

        return DecomposedMembers;
    }

    [Pure]
    private protected Descriptor DescribeValue(object? value, Type? type = null)
    {
        var descriptor = CreateDescriptor(value, type, out var failure);
        if (failure is not null)
        {
            _valueDescriptorFailure = failure;
            return new ObjectDescriptor(value) { Description = GetMessage(failure) };
        }

        return descriptor ?? new ObjectDescriptor(value);
    }

    [Pure]
    private Descriptor DescribeMembers(object? value, Type type, out Exception? failure)
    {
        // An ObjectDescriptor of the value calls ToString(). The ToString() of a record reads its members.
        return CreateDescriptor(value, type, out failure) ?? UndescribedMembers;
    }

    private Descriptor? CreateDescriptor(object? value, Type? type, out Exception? failure)
    {
        try
        {
            failure = null;
            return _options.Descriptors.GetDescriptor(value, type);
        }
        catch (Exception exception)
        {
            failure = exception;
            return null;
        }
    }

    [Pure]
    private static string? GetMessage(Exception failure)
    {
        return new ExceptionDescriptor(failure).Name;
    }

    /// <summary>
    ///     Get the filter for the members of an object
    /// </summary>
    [Pure]
    private BindingFlags GetInstanceFlags()
    {
        var flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        if (_options.IncludeStaticMembers)
        {
            flags |= BindingFlags.Static;
        }

        if (_options.IncludePrivateMembers)
        {
            flags |= BindingFlags.NonPublic;
        }

        return flags;
    }

    /// <summary>
    ///     Get the filter for the static members of a type
    /// </summary>
    [Pure]
    private BindingFlags GetStaticFlags()
    {
        var flags = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;
        if (_options.IncludePrivateMembers)
        {
            flags |= BindingFlags.NonPublic;
        }

        return flags;
    }

    /// <summary>
    ///     Get the type hierarchy of the input type
    /// </summary>
    [Pure]
    private List<Type> GetTypeHierarchy(Type inputType)
    {
        var types = new List<Type>();
        while (inputType.BaseType is not null)
        {
            types.Add(inputType);
            inputType = inputType.BaseType;
        }

        if (_options.IncludeRoot)
        {
            types.Add(inputType);
        }

        return types;
    }
}
