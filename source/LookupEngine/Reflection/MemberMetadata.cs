using System.Reflection;
using LookupEngine.Abstractions.Enums;
using LookupEngine.Formatters;

namespace LookupEngine.Reflection;

/// <summary>
///     Represents the reflection data of a member that is the same for every object of its type.
/// </summary>
/// <param name="memberInfo">The reflection object of the member.</param>
/// <param name="parameters">The parameters of the method or the getter.</param>
/// <param name="isReadable"><see langword="true" /> if the member returns a value without arguments; otherwise, <see langword="false" />.</param>
internal sealed class MemberMetadata(MemberInfo memberInfo, ParameterInfo[] parameters, bool isReadable)
{
    public MemberInfo MemberInfo { get; } = memberInfo;
    public ParameterInfo[] Parameters { get; } = parameters;
    public bool IsReadable { get; } = isReadable;
    public MemberAttributes Attributes { get; } = ModifiersFormatter.FormatAttributes(memberInfo);

    /// <summary>
    ///     Gets the type of the field, the property, or the event handler, or the return type of the method.
    /// </summary>
    /// <remarks>Throws an exception if the assembly with the type isn't available.</remarks>
    public Type ValueType => field ??= MemberInfo switch
    {
        FieldInfo info => info.FieldType,
        PropertyInfo info => info.PropertyType,
        MethodInfo info => info.ReturnType,
        // ReSharper disable once NullCoalescingConditionIsAlwaysNotNullAccordingToAPIContract
        EventInfo info => info.EventHandlerType ?? typeof(object),
        _ => throw new NotSupportedException($"Unsupported member type: {MemberInfo.MemberType}")
    };

    /// <summary>
    ///     Gets the name of the member with the types of its parameters.
    /// </summary>
    public string DisplayName => field ??= ReflectionFormatter.FormatMemberName(MemberInfo, Parameters);
}
