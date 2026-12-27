namespace Build.Pipeline.Versioning;

/// <summary>
///     Represents the versions of the build that the package and publish steps stamp.
/// </summary>
public sealed record ResolveVersioningResult
{
    /// <summary>
    ///     Gets or initializes the release version with the optional prerelease label.
    /// </summary>
    /// <example><c>0.1.4-beta.2</c> or <c>0.1.4</c>.</example>
    public required string Version { get; init; }

    /// <summary>
    ///     Gets or initializes the major, minor, and patch components of the version.
    /// </summary>
    /// <example><c>0.1.4</c>.</example>
    public required string VersionPrefix { get; init; }

    /// <summary>
    ///     Gets or initializes the prerelease label of the version, or an empty text for a release.
    /// </summary>
    /// <example><c>beta.2</c>.</example>
    public required string VersionSuffix { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the version has a prerelease label.
    /// </summary>
    public bool IsPrerelease => VersionSuffix.Length > 0;

    /// <summary>
    ///     Gets the MSBuild properties that stamp the version on a compiled binary.
    /// </summary>
    public KeyValue[] VersionProperties =>
    [
        ("VersionPrefix", VersionPrefix),
        ("VersionSuffix", VersionSuffix)
    ];
}
