using System.IO;
using System.Linq;

using Fallout.Common;
using Fallout.Common.IO;
using Fallout.Common.Tooling;
using Fallout.Common.Tools.DotNet;
using Fallout.Common.Utilities;

using Serilog;

namespace Components;

internal interface IDotNet : IHasSolution, IHasConfiguration, IHasGitVersion, IHasCodeCoverageArtifacts
{
    static readonly string[] TEST_TARGET_ARGS = [
        "--coverlet",
        "--coverlet-output-format",
        "cobertura",
        "--coverlet-exclude-assemblies-without-sources",
        "MissingAll",
        "--output",
        "Detailed",
        "--show-live-output",
        "on",
        // The 'Microsoft.Testing.Platform' runner launches the test assembly as an application, so it
        // resolves the launch profile the same way 'dotnet run' does. The integration tests project
        // uses the 'Microsoft.NET.Sdk.Web' package and therefore carries a profile-less 'launchSettings.json'
        // document which the launcher reports as unusable profile. Skip the lookup, the test host configures
        // its own environment via 'ApiFactory.cs'. The environment used there is E2E.
        "--no-launch-profile"
    ];

    AbsolutePath PublicationDirectory => Solution.StackedDeck_WebAPI_Template_API.Directory / "publish";

    Target Clean => _ => _
        .Description("Cleans-up the compilation & publication artifacts.")
        .Executes(() =>
        {
            var artifactDirectoriesToDelete = RootDirectory
                .GlobDirectories($"**/{{obj,bin,{Path.GetFileName(PublicationDirectory)},{Path.GetFileName(CoverageDirectory)}}}")
                .Where(ap => ap.Parent != BuildProjectDirectory)
                .ToArray();

            if (artifactDirectoriesToDelete.Length == 0)
            {
                Log.Information("✨ Everything is sparkling clean! No artifacts found to delete.");
            }
            else
            {
                foreach (var artifactDir in artifactDirectoriesToDelete)
                {
                    Log.Information("🧹 Deleting directory: {ArtifactDirectory}", artifactDir);
                    artifactDir.DeleteDirectory();
                }
            }
        });

    Target Build => _ => _
        .Description("Builds the assemblies in the solution.")
        .DependsOn(Restore)
        .Executes(() =>
        {
            Log.Information("🗂️ Solution File: {Solution}", Solution.Path);
            Log.Information("⚙️ Configuration: {Configuration}", Configuration);
            Log.Information("🎯 Assembly Version: {AssemblySemVer}", GitVersion.AssemblySemVer);
            Log.Information("🎯 File Version: {AssemblySemFileVer}", GitVersion.AssemblySemFileVer);
            Log.Information("🎯 Informational Version: {InformationalVersion}", GitVersion.InformationalVersion);
            Log.Information("🎯 Semantic Version: {SemVer}", SemanticVersion);

            DotNetTasks.DotNetBuild(s => s
                .SetProjectFile(Solution)
                .SetConfiguration(Configuration)
                .SetAssemblyVersion(GitVersion.AssemblySemVer)
                .SetFileVersion(GitVersion.AssemblySemFileVer)
                .SetInformationalVersion(GitVersion.InformationalVersion)
                .SetVersion(SemanticVersion)
                .EnableNoRestore());
        });

    Target Publish => _ => _
        .Description("Publishes the API artifacts to local file system.")
        .DependsOn(Build)
        .After(IntegrationTest)
        .When(IsServerBuild, t => t.DependsOn(IntegrationTest, UnitTest))
        .Executes(() =>
        {
            DotNetTasks.DotNetPublish(s => s
                .SetProject(Solution.StackedDeck_WebAPI_Template_API)
                .SetConfiguration(Configuration)
                .SetOutput(PublicationDirectory)
                .AddProperty("UseAppHost", false)
                .EnableNoBuild()
                .EnableNoRestore());
        });

    Target UnitTest => _ => _
        .Description("Evaluates the unit test suite.")
        .DependsOn(Build)
        .Executes(() =>
        {
            DotNetTasks.DotNetTest(s => s
                .SetProjectFile(Solution.tests.StackedDeck_WebAPI_Template_Unit_Tests)
                .SetConfiguration(Configuration)
                .EnableNoBuild()
                .SetResultsDirectory(CoverageDirectory)
                .SetProcessAdditionalArguments(TEST_TARGET_ARGS));
        });

    Target IntegrationTest => _ => _
        .Description("Evaluates the integration test suite.")
        .DependsOn(Build)
        .After(UnitTest)
        .Executes(() =>
        {
            DotNetTasks.DotNetTest(s => s
                .SetProjectFile(Solution.tests.StackedDeck_WebAPI_Template_Integration_Tests)
                .SetConfiguration(Configuration)
                .EnableNoBuild()
                .SetResultsDirectory(CoverageDirectory)
                .SetProcessAdditionalArguments(TEST_TARGET_ARGS));
        });

    Target Restore => _ => _
        .Description("Restores the NuGet package dependencies for the assemblies in the solution.")
        .DependsOn(Clean)
        .Executes(() => DotNetTasks.DotNetRestore(s => s.SetProjectFile(Solution)));
}
