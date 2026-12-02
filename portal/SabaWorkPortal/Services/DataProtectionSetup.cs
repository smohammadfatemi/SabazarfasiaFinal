using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace SabaWorkPortal.Services;

public static class DataProtectionSetup
{
    public static void Configure(
        IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        var keysPath = configuration["DataProtection:KeysPath"];
        if (string.IsNullOrWhiteSpace(keysPath))
        {
            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException(
                    "Data Protection key storage is not configured. Set DataProtection__KeysPath to a persistent, access-controlled directory outside the application web root.");
            }

            return;
        }

        var fullKeysPath = Path.GetFullPath(keysPath);
        var webRootPath = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "wwwroot"));
        var webRootPrefix = Path.EndsInDirectorySeparator(webRootPath)
            ? webRootPath
            : webRootPath + Path.DirectorySeparatorChar;

        if (fullKeysPath.Equals(webRootPath, StringComparison.OrdinalIgnoreCase)
            || fullKeysPath.StartsWith(webRootPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Data Protection keys must be stored outside the web root.");
        }

        Directory.CreateDirectory(fullKeysPath);
        var dataProtection = services.AddDataProtection()
            .SetApplicationName(configuration["DataProtection:ApplicationName"] ?? "SabaWorkPortal")
            .PersistKeysToFileSystem(new DirectoryInfo(fullKeysPath));

        // Explicit file-system persistence disables automatic at-rest protection.
        // On Windows/IIS, protect the key ring with machine-scoped DPAPI as well as NTFS ACLs.
        if (OperatingSystem.IsWindows())
        {
            dataProtection.ProtectKeysWithDpapi(protectToLocalMachine: true);
        }
    }
}
