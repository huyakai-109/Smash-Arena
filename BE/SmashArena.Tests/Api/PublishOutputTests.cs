using System.Diagnostics;
using System.Reflection;
using Xunit;

namespace SmashArena.Tests.Api
{
    public class PublishOutputTests
    {
        private static readonly TimeSpan PublishTimeout = TimeSpan.FromMinutes(3);

        [Fact]
        [Trait("AC", "AC-1")]
        public async Task Publish_ExcludesDevelopmentSettings()
        {
            var outputDirectory = Directory.CreateTempSubdirectory("smasharena-publish-");

            try
            {
                var log = await PublishApiAsync(outputDirectory.FullName);

                // The base settings must be there, so an empty output cannot pass.
                Assert.True(
                    File.Exists(Path.Combine(outputDirectory.FullName, "appsettings.json")),
                    $"appsettings.json is missing from the publish output.{Environment.NewLine}{log}");
                Assert.False(
                    File.Exists(Path.Combine(outputDirectory.FullName, "appsettings.Development.json")),
                    $"appsettings.Development.json is in the publish output.{Environment.NewLine}{log}");
            }
            finally
            {
                outputDirectory.Delete(recursive: true);
            }
        }

        private static async Task<string> PublishApiAsync(string outputDirectory)
        {
            // The configuration this test assembly was built with, which the referenced API shares.
            var configuration = typeof(PublishOutputTests).Assembly
                .GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration; // The SDK always emits it.

            var startInfo = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };

            // No build servers or reused nodes: they would outlive the publish and hold the redirected pipes open.
            string[] arguments =
            [
                "publish", FindApiProject(), "--no-build", "--configuration", configuration,
                "--output", outputDirectory, "--disable-build-servers", "-nodeReuse:false",
            ];
            foreach (var argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            using var process = Process.Start(startInfo)!; // Null only when an existing process is reused.
            using var timeout = new CancellationTokenSource(PublishTimeout);

            // Both streams are read while the process runs, so a full pipe buffer cannot block it.
            var standardOutput = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var standardError = process.StandardError.ReadToEndAsync(timeout.Token);

            try
            {
                await process.WaitForExitAsync(timeout.Token);
                var log = await standardOutput + await standardError;
                Assert.True(process.ExitCode == 0, $"dotnet publish exited with {process.ExitCode}.{Environment.NewLine}{log}");
                return log;
            }
            catch (OperationCanceledException)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
                throw new TimeoutException($"dotnet publish did not finish within {PublishTimeout}.");
            }
        }

        private static string FindApiProject()
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
            {
                if (File.Exists(Path.Combine(directory.FullName, "SmashArena.sln")))
                {
                    return Path.Combine(directory.FullName, "SmashArena.Api", "SmashArena.Api.csproj");
                }
            }

            throw new DirectoryNotFoundException($"SmashArena.sln was not found above {AppContext.BaseDirectory}.");
        }
    }
}
