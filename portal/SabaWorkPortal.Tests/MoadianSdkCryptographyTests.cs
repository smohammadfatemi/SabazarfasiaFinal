using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using TaxCollectData.Library.Factories;
using TaxCollectData.Library.Models;
using TaxCollectData.Library.Providers;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class MoadianSdkCryptographyTests
{
    [Fact]
    public void SignatoryFactory_CreatesCompactJwsForNonceAndMemoryId()
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest(
            "CN=UMI-MOM Moadian Integration Test",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddMinutes(-5),
            DateTimeOffset.UtcNow.AddDays(1));

        var signatory = new SignatoryFactory(new CurrentDateProvider()).Create(rsa, certificate);
        var compactJws = signatory.Sign(new TokenModel("nonce-for-unit-test", "test-memory-id"));

        Assert.False(string.IsNullOrWhiteSpace(compactJws));
        var segments = compactJws.Split('.');
        Assert.Equal(3, segments.Length);
        Assert.NotEmpty(segments[0]);
        Assert.NotEmpty(segments[1]);
        Assert.NotEmpty(segments[2]);

        var headerJson = Encoding.UTF8.GetString(Base64UrlDecode(segments[0]));
        using var header = JsonDocument.Parse(headerJson);
        Assert.Equal("RS256", header.RootElement.GetProperty("alg").GetString());
    }

    private static byte[] Base64UrlDecode(string value)
    {
        var normalized = value.Replace('-', '+').Replace('_', '/');
        normalized = normalized.PadRight(normalized.Length + ((4 - normalized.Length % 4) % 4), '=');
        return Convert.FromBase64String(normalized);
    }
}
