using System.ComponentModel.DataAnnotations;

namespace Build.Pipeline;

/// <summary>
///     Represents the options that the steps of the build pipeline share.
/// </summary>
[UsedImplicitly(ImplicitUseKindFlags.Assign, ImplicitUseTargetFlags.Members)]
public sealed class BuildOptions
{
    /// <summary>
    ///     The name of the configuration section that contains the options.
    /// </summary>
    public const string ConfigurationSectionName = "Build";

    /// <summary>
    ///     Gets or sets the path to the output directory of the build artifacts.
    /// </summary>
    /// <value>A path relative to the repository root.</value>
    [Required(ErrorMessage =
        "The Build:OutputDirectory setting is required. Set it in build/appsettings.json or as the Build__OutputDirectory environment variable.")]
    public string OutputDirectory { get; set; } = null!;
}
