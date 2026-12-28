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
using LookupEngine.Abstractions.Enums;
using LookupEngine.Reflection;

// ReSharper disable once CheckNamespace
namespace LookupEngine;

public partial class LookupComposer
{
    /// <summary>
    ///     Create a fresh composer of the object with the same options
    /// </summary>
    private protected virtual LookupComposer CreateComposer(object value)
    {
        return new LookupComposer(value, _options);
    }

    /// <summary>
    ///     Evaluate a deferred member, updating the value, the state, and the metrics in place
    /// </summary>
    internal void EvaluateDeferredMember(DecomposedMember target, MemberMetadata member, Func<object?>? handler)
    {
        var state = Evaluate(member, handler, out var value);
        target.Update(CreateMemberValue(member, value), state, TimeDiagnoser.GetElapsed().TotalMilliseconds, MemoryDiagnoser.GetAllocatedBytes());
    }

    /// <summary>
    ///     Evaluate a deferred extension, updating the value, the state, and the metrics in place
    /// </summary>
    internal void EvaluateDeferredExtension(DecomposedMember target, string name, Func<object?> handler)
    {
        var state = Evaluate(handler, out var value);
        target.Update(CreateRuntimeValue(name, value), state, TimeDiagnoser.GetElapsed().TotalMilliseconds, MemoryDiagnoser.GetAllocatedBytes());
    }

    /// <summary>
    ///     Evaluate a member through its handler or by reflection
    /// </summary>
    /// <returns><see cref="MemberState.Failed" /> if the member threw the exception that <paramref name="value" /> contains, otherwise <see cref="MemberState.Evaluated" />.</returns>
    private MemberState Evaluate(MemberMetadata member, Func<object?>? handler, out object? value)
    {
        try
        {
            value = handler is not null ? EvaluateValue(handler) : EvaluateMember(member.MemberInfo);
            return MemberState.Evaluated;
        }
        catch (TargetInvocationException exception)
        {
            value = exception.InnerException;
        }
        catch (Exception exception)
        {
            value = exception;
        }

        return MemberState.Failed;
    }

    /// <summary>
    ///     Evaluate an extension through its handler
    /// </summary>
    /// <returns><see cref="MemberState.Failed" /> if the extension threw the exception that <paramref name="value" /> contains, otherwise <see cref="MemberState.Evaluated" />.</returns>
    private MemberState Evaluate(Func<object?> handler, out object? value)
    {
        try
        {
            value = EvaluateValue(handler);
            return MemberState.Evaluated;
        }
        catch (Exception exception)
        {
            value = exception;
            return MemberState.Failed;
        }
    }

    /// <summary>
    ///     Evaluate a member value by reflection
    /// </summary>
    private object? EvaluateMember(MemberInfo member)
    {
        return member switch
        {
            MethodInfo method => EvaluateValue(method),
            PropertyInfo property => EvaluateValue(property),
            FieldInfo field => EvaluateValue(field),
            _ => throw new NotSupportedException($"Unsupported member type: {member.MemberType}")
        };
    }
}
