namespace LookupEngine.Benchmarks.Benchmarks;

/// <summary>
///     Specifies the object that a lookup benchmark describes.
/// </summary>
public enum DescriptorLookup
{
    /// <summary>
    ///     An object of the described type that the <c>switch</c> expression checks first.
    /// </summary>
    FirstType,

    /// <summary>
    ///     An object of the described type that the <c>switch</c> expression checks last.
    /// </summary>
    LastType,

    /// <summary>
    ///     An object whose base type is described.
    /// </summary>
    DerivedType,

    /// <summary>
    ///     A collection whose base type is described.
    /// </summary>
    Collection,

    /// <summary>
    ///     An object without a descriptor.
    /// </summary>
    Miss,

    /// <summary>
    ///     A base type without a descriptor in the hierarchy of a described object.
    /// </summary>
    HierarchyLevel
}

internal static class DescriptorLookups
{
    public static object CreateValue(DescriptorLookup lookup, int types)
    {
        return lookup switch
        {
            DescriptorLookup.FirstType => new Sample001(),
            DescriptorLookup.LastType or DescriptorLookup.HierarchyLevel => types == 10 ? new Sample010() : new Sample120(),
            DescriptorLookup.DerivedType => new DerivedSample(),
            DescriptorLookup.Collection => new SampleCollection(),
            DescriptorLookup.Miss => new UnknownSample(),
            _ => throw new ArgumentOutOfRangeException(nameof(lookup))
        };
    }
}
