using System.Reflection;
using LookupEngine.Formatters;

// ReSharper disable once CheckNamespace
namespace LookupEngine;

public partial class LookupComposer
{
    /// <summary>
    ///     Add events to the decomposition
    /// </summary>
    private void DecomposeEvents(BindingFlags bindingFlags)
    {
        if (!_options.IncludeEvents)
        {
            return;
        }

        var members = MemberDeclaringType.GetEvents(bindingFlags);
        foreach (var member in members)
        {
            // ReSharper disable once NullCoalescingConditionIsAlwaysNotNullAccordingToAPIContract
            DecomposedMembers.Add(CreateEventMember(ReflectionFormatter.FormatTypeName(member.EventHandlerType ?? typeof(object)), member));
        }
    }
}
