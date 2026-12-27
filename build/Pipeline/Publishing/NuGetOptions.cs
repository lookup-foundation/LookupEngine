using System.ComponentModel.DataAnnotations;
using ModularPipelines.Secrets;

namespace Build.Pipeline.Publishing;

/// <summary>
///     Represents the options of the NuGet feed of the organization.
/// </summary>
/// <remarks>The pipeline validates the options when it starts with the <c>release</c> argument.</remarks>
[UsedImplicitly(ImplicitUseKindFlags.Assign, ImplicitUseTargetFlags.Members)]
public sealed class NuGetOptions
{
    /// <summary>
    ///     The name of the configuration section that contains the options.
    /// </summary>
    public const string ConfigurationSectionName = "NuGet";

    /// <summary>
    ///     Gets or sets the URL of the NuGet feed.
    /// </summary>
    /// <example><c>https://nuget.pkg.github.com/lookup-foundation/index.json</c>.</example>
    [Required(ErrorMessage =
        "The NuGet:Source setting is required. Set it in build/appsettings.json or as the NuGet__Source environment variable.")]
    [Url(ErrorMessage = "The NuGet:Source setting is not a valid URL. Set it to the address of the NuGet feed.")]
    public string Source { get; set; } = null!;

    /// <summary>
    ///     Gets or sets the API key of the NuGet feed.
    /// </summary>
    [Required(ErrorMessage =
        "The NuGet:ApiKey setting is required. Set it in the user secrets of the build project or as the NuGet__ApiKey environment variable.")]
    [SecretValue]
    public string ApiKey { get; set; } = null!;
}
