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

using System.Diagnostics;
using LookupEngine.Abstractions.Configuration;

namespace LookupEngine.Abstractions.Decomposition;

/// <summary>
///     Base class for all descriptors. A descriptor provides the display name for the object it describes
///     and an optional contextual description shown alongside it in decomposition results.
/// </summary>
/// <remarks>
///     Implement <see cref="IDescriptorConfigurator" />, <see cref="IDescriptorRedirector" />,
///     or <see cref="IDescriptorEnumerator" /> on a derived class to add member configuration,
///     object redirection, or collection enumeration behavior.
/// </remarks>
[PublicAPI]
[DebuggerDisplay("Name = {Name}")]
public abstract class Descriptor
{
    /// <summary>
    ///     The display name of the described object shown in decomposition results.
    ///     When <see langword="null" />, the engine falls back to the formatted type name.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    ///     Gets the other names of the described object, for example an identifier that is the same in every language.
    /// </summary>
    /// <value>The names other than <see cref="Name" />. Defaults to an empty list.</value>
    /// <remarks>The key of a member path selects an item of a collection by <see cref="Name" /> or by one of these names.</remarks>
    public virtual IReadOnlyList<string> Aliases => [];

    /// <summary>
    ///     An optional description of the described object or the context in which it was resolved.
    /// </summary>
    public string? Description { get; set; }
}
