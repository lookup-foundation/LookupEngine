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

using LookupEngine.Abstractions.Decomposition;

namespace LookupEngine.Descriptors;

/// <summary>
///     Default fallback descriptor for any object type. Derives the display name from <see cref="object.ToString()" />.
/// </summary>
public sealed class ObjectDescriptor : Descriptor
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ObjectDescriptor" /> class.
    /// </summary>
    /// <param name="value">The object to describe, or <see langword="null" /> for a static type.</param>
    /// <remarks>If <see cref="object.ToString()" /> of the object throws an exception, <see cref="Descriptor.Name" /> is <see langword="null" />, and the engine shows the type name.</remarks>
    public ObjectDescriptor(object? value)
    {
        try
        {
            Name = value?.ToString();
        }
        catch (Exception)
        {
            Name = null;
        }
    }
}
