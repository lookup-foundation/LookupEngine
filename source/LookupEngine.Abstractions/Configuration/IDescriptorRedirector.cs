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

namespace LookupEngine.Abstractions.Configuration;

/// <summary>
///     Allows a descriptor to substitute the described object with a different one during decomposition.
///     Active only when <c>DecomposeOptions.EnableRedirection</c> is <see langword="true" />.
/// </summary>
public interface IDescriptorRedirector
{
    /// <summary>
    ///     Attempts to resolve a substitute object for the described value.
    /// </summary>
    /// <param name="target">The member name that triggered the redirect attempt.</param>
    /// <param name="result">The substitute object when redirection succeeds.</param>
    /// <returns><see langword="true" /> if a substitute was resolved; otherwise <see langword="false" />.</returns>
    /// <remarks>
    ///     If the method returns <see langword="false" /> or a <see langword="null" /> substitute, the result contains the described value.
    ///     If the method throws an exception, the result contains the described value with the message of the exception as its description.
    /// </remarks>
    bool TryRedirect(string target, out object result);
}
