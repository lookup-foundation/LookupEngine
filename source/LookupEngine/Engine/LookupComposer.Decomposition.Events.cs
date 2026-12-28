using LookupEngine.Reflection;

// ReSharper disable once CheckNamespace
namespace LookupEngine;

public partial class LookupComposer
{
    /// <summary>
    ///     Add events to the decomposition
    /// </summary>
    private void DecomposeEvents(DeclaredMembers declaredMembers)
    {
        if (!_options.IncludeEvents)
        {
            return;
        }

        foreach (var member in declaredMembers.Events)
        {
            DecomposedMembers.Add(CreateEventMember(TypeMetadata.Get(member.ValueType).Name, member));
        }
    }
}
