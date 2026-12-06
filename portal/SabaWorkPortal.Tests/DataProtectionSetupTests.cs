using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using System.Text;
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
    public void PersistedKeys_CanUnprotectPayloadAfterProviderRecreation()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var keysPath = Path.Combine(root, "private", "data-protection");
        const string applicationName = "SabaWorkPortal.PersistenceTest";
        const string purpose = "SabaWorkPortal.Tests.Persistence";
        const string original = "persistent-key-ring-roundtrip";
        string protectedPayload;

        try
        {
            var firstServices = new ServiceCollection();
            DataProtectionSetup.Configure(
                firstServices,
                Configuration(keysPath, applicationName),
                new TestHostEnvironment(root, Environments.Production));
            using (var firstProvider = firstServices.BuildServiceProvider())
            {
                var dataProtection = firstProvider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>();
                protectedPayload = Convert.ToBase64String(dataProtection.CreateProtector(purpose).Protect(Encoding.UTF8.GetBytes(original)));
            }

            var secondServices = new ServiceCollection();
            DataProtectionSetup.Configure(
                secondServices,
                Configuration(keysPath, applicationName),
                new TestHostEnvironment(root, Environments.Production));
            using var secondProvider = secondServices.BuildServiceProvider();
            var restartedDataProtection = secondProvider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>();

            var unprotected = restartedDataProtection.CreateProtector(purpose).Unprotect(Convert.FromBase64String(protectedPayload));
            Assert.Equal(original, Encoding.UTF8.GetString(unprotected));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Windows_EncryptsPersistedKeyRingWithMachineDpapi()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var keysPath = Path.Combine(root, "private", "data-protection");
        try
        {
            var services = new ServiceCollection();
            DataProtectionSetup.Configure(
                services,
                Configuration(keysPath, "SabaWorkPortal.DpapiTest"),
                new TestHostEnvironment(root, Environments.Production));

            using var provider = services.BuildServiceProvider();
            var dataProtection = provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>();
            _ = dataProtection.CreateProtector("SabaWorkPortal.Tests.Dpapi").Protect(Encoding.UTF8.GetBytes("dpapi-at-rest-check"));

            var keyFile = Assert.Single(Directory.GetFiles(keysPath, "*.xml"));
            var keyXml = File.ReadAllText(keyFile);
            Assert.Contains("encryptedSecret", keyXml);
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
