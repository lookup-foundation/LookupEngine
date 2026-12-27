using Build.Pipeline.Versioning;
using ModularPipelines.Context;
using Octokit;

namespace Build.Pipeline.Publishing;

/// <summary>
///     Represents the pipeline step that creates the GitHub release of the version.
/// </summary>
/// <remarks>GitHub tags the released commit with the version when the tag doesn't exist.</remarks>
[DependsOn<ResolveVersioningModule>]
[DependsOn<ReadChangelogModule>]
[DependsOn<PublishNuGetPackageModule>]
public sealed class PublishGitHubModule : Module
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var versioningResult = await context.GetModule<ResolveVersioningModule>();
        var versioning = versioningResult.Value;

        var changelogResult = await context.GetModule<ReadChangelogModule>();
        var changelog = changelogResult.Value;

        var repository = await context.Tools.Git.Information.GetRequiredInfoAsync(cancellationToken);
        var repositoryInfo = context.Tools.GitHub.RepositoryInfo;

        await context.Tools.GitHub.Client.Repository.Release.Create(repositoryInfo.Owner, repositoryInfo.RepositoryName,
            new NewRelease(versioning.Version)
            {
                Name = versioning.Version,
                Body = changelog,
                Prerelease = versioning.IsPrerelease,
                TargetCommitish = repository.LastCommitSha,
                GenerateReleaseNotes = changelog.Length == 0
            });
    }
}
