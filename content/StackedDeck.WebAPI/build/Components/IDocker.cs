using System;
using System.Linq;

using Fallout.Common;
using Fallout.Common.Git;
using Fallout.Common.IO;
using Fallout.Common.Tooling;
using Fallout.Common.Tools.Docker;
using Fallout.Common.Utilities;

using Polly;

using Serilog;

using static Fallout.Common.Tools.Docker.DockerTasks;

namespace Components;

internal interface IDocker : IHasSolution, IHasGitVersion, IHasGitRepository
{
    const string IMAGE_NAME = "sd-web-api-image";
    const string LATEST_IMAGE_TAG = "latest";
    const char IMAGE_TAG_DELIMITER = ':';

    [Secret]
    [Parameter("The PAT used in order to push the OCI compatible image to the container registry.")]
    string ContainerRegistryPAT => TryGetValue(() => ContainerRegistryPAT);

    [Parameter("The username used to login into the container registry.")]
    string ContainerRegistryUsername => TryGetValue(() => ContainerRegistryUsername);

    [Parameter("The container registry URL.")]
    string ContainerRegistryUrl => TryGetValue(() => ContainerRegistryUrl);

    AbsolutePath Dockerfile => Solution.StackedDeck_WebAPI_Template_API.Directory / "Dockerfile";

    private string LatestImageTag => IMAGE_NAME + IMAGE_TAG_DELIMITER + LATEST_IMAGE_TAG;
    private string SemVerImageTag => IMAGE_NAME + IMAGE_TAG_DELIMITER + SemanticVersion;

    private bool ContainsPlaceholderCredentials
        => new[] { ContainerRegistryPAT, ContainerRegistryUrl, ContainerRegistryUsername }
            .Any(x => x == "placeholder");

    Target BuildImage => _ => _
        .Description("Builds an OCI compatible image of the API.")
        .DependsOn<IDotNet>(t => t.Publish)
        .Executes(() =>
        {
            DockerBuild(s => s
                .SetPath(Solution.StackedDeck_WebAPI_Template_API.Directory)
                .SetFile(Dockerfile)
                .SetTag(LatestImageTag)
                .SetProcessLogger((_, msg) => Log.Debug(msg)));
        });

    Target PublishImage => _ => _
        .Description("Publishes an OCI compatible image to a provided container registry.")
        .OnlyWhenDynamic(() => !ContainsPlaceholderCredentials)
        .WhenSkipped(DependencyBehavior.Execute)
        .When(ContainsPlaceholderCredentials, t => t.WhenSkipped(DependencyBehavior.Skip))
        .DependsOn(BuildImage)
        .Requires(
            () => ContainerRegistryUrl,
            () => ContainerRegistryPAT,
            () => ContainerRegistryUsername)
        .Executes(() =>
        {
            Policy
                .Handle<Exception>()
                .WaitAndRetry(5,
                    retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                    (ex, _, retryCount, _) =>
                    {
                        Log.Warning(ex, "Docker login was unsuccessful");
                        Log.Information("Attempting to login into Docker image registry. Try #{RetryCount}", retryCount);
                    })
                .Execute(() => DockerLogin(s => s
                    .SetServer(ContainerRegistryUrl)
                    .SetUsername(ContainerRegistryUsername)
                    .SetPassword(ContainerRegistryPAT)
                    .DisableProcessOutputLogging()));

            // NOTE: The current image identifier format is for 'DockerHub'. If you plan to use
            // another registry, such as GHCR, you need to update this variable with the expected
            // format.
            var SemanticallyVersionedImageName = $"{ContainerRegistryUsername}/{SemVerImageTag}";
            DockerTag(s => s.SetSourceImage(LatestImageTag).SetTargetImage(SemanticallyVersionedImageName));
            DockerPush(s => s.SetName(SemanticallyVersionedImageName));

            if (GitRepository.IsOnMainOrMasterBranch())
            {
                // NOTE: This variable also needs changing to the expected format of your image
                // registry of choice. By default this uses the 'DockerHub' format.
                var LatestImageName = $"{ContainerRegistryUsername}/{LatestImageTag}";
                DockerTag(s => s.SetSourceImage(LatestImageTag).SetTargetImage(LatestImageName));
                DockerPush(s => s.SetName(LatestImageName));
            }
        });
}
