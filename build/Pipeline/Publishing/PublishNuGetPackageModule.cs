using Build.Pipeline.Packaging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using ModularPipelines.FileSystem;
using Shouldly;

namespace Build.Pipeline.Publishing;

/// <summary>
///     Represents the pipeline step that pushes the NuGet packages of the build to the NuGet feed of the organization.
/// </summary>
/// <remarks>
///     The feed accepts each package version once.
///     The step skips a package that an interrupted release has already pushed.
/// </remarks>
[DependsOn<VerifyVersionModule>]
[DependsOn<PackNuGetPackageModule>]
public sealed partial class PublishNuGetPackageModule(IOptions<NuGetOptions> nugetOptions) : Module
{
    /// <summary>
    ///     The line that <c>dotnet nuget push</c> writes in English after the feed accepts a package.
    /// </summary>
    /// <remarks>The command writes no such line for a package that it skips.</remarks>
    private const string PackagePushedMessage = "Your package was pushed.";

    /// <inheritdoc />
    protected override async Task ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var packResult = await context.GetModule<PackNuGetPackageModule>();
        var packageFolder = packResult.Value;

        var packages = packageFolder
            .GetFiles(file => file.Extension == ".nupkg")
            .ToArray();

        packages.ShouldNotBeEmpty($"Cannot publish the packages. No NuGet package was found in '{packageFolder}'.");

        foreach (var package in packages)
        {
            var isPushed = await PushAsync(context, package, cancellationToken);
            if (!isPushed)
            {
                LogPackageSkipped(context.Logger, package.Name);
            }
        }
    }

    /// <summary>
    ///     Pushes one package to the feed.
    /// </summary>
    /// <returns><see langword="true" /> if the feed accepts the package; <see langword="false" /> if its version is already in the feed.</returns>
    private async Task<bool> PushAsync(IModuleContext context, FilePath package, CancellationToken cancellationToken)
    {
        var pushResult = await context.Tools.DotNet.NuGet.PushAsync(new DotNetNuGetPushOptions([package.Path])
        {
            Source = nugetOptions.Value.Source,
            ApiKey = nugetOptions.Value.ApiKey,
            SkipDuplicate = true,
            ForceEnglishOutput = true
        }, cancellationToken: cancellationToken);

        return pushResult.StandardOutput.Contains(PackagePushedMessage, StringComparison.Ordinal);
    }

    [LoggerMessage(LogLevel.Warning, "Package {Package} exists in the feed; the push is skipped")]
    private static partial void LogPackageSkipped(ILogger logger, string package);
}
