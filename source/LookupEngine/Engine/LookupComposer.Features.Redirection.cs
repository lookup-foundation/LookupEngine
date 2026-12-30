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
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Exceptions;

// ReSharper disable once CheckNamespace
namespace LookupEngine;

[SuppressMessage("ReSharper", "SuspiciousTypeConversion.Global")]
public partial class LookupComposer
{
    /// <summary>
    ///     The redirection limit to protect against cyclic redirects
    /// </summary>
    private const int MaxRedirections = 32;

    /// <summary>
    ///     Redirect the input value to another object
    /// </summary>
    private object RedirectValue(object value, out Descriptor valueDescriptor, out string? description)
    {
        return RedirectValue(value, string.Empty, out valueDescriptor, out description);
    }

    /// <summary>
    ///     Redirect the decomposed value to another object
    /// </summary>
    private object RedirectValue(object value, string target, out Descriptor valueDescriptor, out string? description)
    {
        var variant = value as IVariant;
        if (variant is not null)
        {
            value = variant.Exception ?? variant.Value ?? throw new EngineException("Nullable variant must be handled before decomposition");
        }

        valueDescriptor = DescribeValue(value);
        description = valueDescriptor.Description ?? variant?.Description;

        return _options.EnableRedirection ? FollowRedirections(value, target, ref valueDescriptor, ref description) : value;
    }

    /// <summary>
    ///     Redirect the value until its descriptor returns no other object
    /// </summary>
    /// <remarks>If a redirection throws, the result is the last object with the message of the exception as its description.</remarks>
    private object FollowRedirections(object value, string target, ref Descriptor valueDescriptor, ref string? description)
    {
        for (var redirections = 0; redirections < MaxRedirections; redirections++)
        {
            try
            {
                if (!TryRedirect(valueDescriptor, target, out var result) || result is null)
                {
                    break;
                }

                value = result;
            }
            catch (Exception exception)
            {
                _valueDescriptorFailure = exception;
                description = GetMessage(exception);
                break;
            }

            valueDescriptor = DescribeValue(value);
            description = valueDescriptor.Description ?? description;
        }

        return value;
    }

    /// <summary>
    ///     Request another object from the descriptor
    /// </summary>
    private protected virtual bool TryRedirect(Descriptor descriptor, string target, out object? result)
    {
        if (descriptor is IDescriptorRedirector redirector)
        {
            return redirector.TryRedirect(target, out result);
        }

        result = null;
        return false;
    }
}
