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
using LookupEngine.Abstractions.Enums;

// ReSharper disable once CheckNamespace
namespace LookupEngine;

public partial class LookupComposer
{
    /// <summary>
    ///     Add enumerable items to the decomposition
    /// </summary>
    /// <remarks>If the enumeration fails, the last item is the exception.</remarks>
    private void AddEnumerableItems()
    {
        if (_options.MaxItems == 0 || Input is not IEnumerable enumerable)
        {
            return;
        }

        var index = 0;
        try
        {
            foreach (var item in enumerable)
            {
                if (index == _options.MaxItems)
                {
                    _hasMoreItems = true;
                    break;
                }

                DecomposedMembers.Add(CreateEnumerableMember(CreateRuntimeValue(nameof(IEnumerable), item), index, MemberState.Evaluated));
                index++;
            }
        }
        catch (Exception exception)
        {
            DecomposedMembers.Add(CreateEnumerableMember(CreateRuntimeValue(nameof(IEnumerable), exception), index, MemberState.Failed));
        }
    }
}
