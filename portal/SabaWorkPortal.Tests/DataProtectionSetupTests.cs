using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class DataProtectionSetupTests
{
    private sealed class TestHostEnvironment(string contentRoot, string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "SabaWorkPortal.Tests";
        public string ContentRootPath { get; set; } = contentRoot;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static IConfiguration Configuration(string? keysPath, string? applicationName = null)
    {
        var values = new Dictionary<string, string?>();
        if (keysPath is not null) values["DataProtection:KeysPath"] = keysPath;
        if (applicationName is not null) values["DataProtection:ApplicationName"] = applicationName;
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    [Fact]
    public void Production_RequiresPersistentKeyDirectory()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var services = new ServiceCollection();
        var environment = new TestHostEnvironment(root, Environments.Production);

        var exception = Assert.Throws<InvalidOperationException>(
            () => DataProtectionSetup.Configure(services, Configuration(null), environment));

        Assert.Contains("DataProtection__KeysPath", exception.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Production_RejectsWebRootAndNestedWebRootPaths(bool nested)
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var webRoot = Path.Combine(root, "wwwroot");
        var keysPath = nested ? Path.Combine(webRoot, "keys") : webRoot;
        var services = new ServiceCollection();
        var environment = new TestHostEnvironment(root, Environments.Production);

        var exception = Assert.Throws<InvalidOperationException>(
            () => DataProtectionSetup.Configure(services, Configuration(keysPath), environment));

        Assert.Contains("outside the web root", exception.Message);
        Assert.False(Directory.Exists(keysPath));
    }

    [Fact]
    public void Production_CreatesPersistentDirectoryOutsideWebRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var keysPath = Path.Combine(root, "private", "data-protection");
        try
        {
            var services = new ServiceCollection();
            var environment = new TestHostEnvironment(root, Environments.Production);

            DataProtectionSetup.Configure(
                services,
                Configuration(keysPath, "SabaWorkPortal.TestInstall"),
                environment);

            Assert.True(Directory.Exists(keysPath));
            using var provider = services.BuildServiceProvider();
            Assert.NotNull(provider.GetService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>());
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Development_AllowsFrameworkDefaultWhenNoKeyDirectoryIsConfigured()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var services = new ServiceCollection();
        var environment = new TestHostEnvironment(root, Environments.Development);

        var exception = Record.Exception(
            () => DataProtectionSetup.Configure(services, Configuration(null), environment));

        Assert.Null(exception);
    }
}
