using Microsoft.Extensions.Options;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class IssabelAmiConnectionServiceTests
{
    [Fact]
    public async Task DisabledIntegration_DoesNotAttemptNetworkConnection()
    {
        var service = new IssabelAmiConnectionService(Options.Create(new IssabelIntegrationOptions()));

        var result = await service.TestConnectionAsync();

        Assert.False(result.Succeeded);
        Assert.Contains("غیرفعال", result.Message);
    }

    [Fact]
    public async Task EnabledIntegration_RejectsCredentialLineBreaksBeforeConnecting()
    {
        var settings = new IssabelIntegrationOptions
        {
            Enabled = true,
            Host = "127.0.0.1",
            Port = 5039,
            Username = "crm\r\nAction: Command",
            Secret = "secret",
            RequireTls = true
        };
        var service = new IssabelAmiConnectionService(Options.Create(settings));

        var result = await service.TestConnectionAsync();

        Assert.False(result.Succeeded);
        Assert.Contains("ناامن", result.Message);
    }

    [Fact]
    public async Task EnabledIntegration_RejectsPlainTextConfigurationBeforeConnecting()
    {
        var settings = new IssabelIntegrationOptions
        {
            Enabled = true,
            Host = "127.0.0.1",
            Port = 5038,
            Username = "crm-readonly",
            Secret = "secret",
            RequireTls = false
        };
        var service = new IssabelAmiConnectionService(Options.Create(settings));

        var result = await service.TestConnectionAsync();

        Assert.False(result.Succeeded);
        Assert.Contains("ناامن", result.Message);
    }
    [Fact]
    public async Task BoundedLineReader_ReadsLineWithinLimit()
    {
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("Response: Success\r\n"));
        using var reader = new StreamReader(stream);

        var line = await IssabelAmiConnectionService.ReadBoundedLineAsync(reader, 32, CancellationToken.None);

        Assert.Equal("Response: Success", line);
    }

    [Fact]
    public async Task BoundedLineReader_RejectsOversizedLineBeforeCompletingRead()
    {
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("123456789"));
        using var reader = new StreamReader(stream);

        await Assert.ThrowsAsync<IOException>(() =>
            IssabelAmiConnectionService.ReadBoundedLineAsync(reader, 8, CancellationToken.None));
    }

    [Fact]
    public async Task BoundedLineReader_ReturnsNullAtEmptyEndOfStream()
    {
        using var stream = new MemoryStream();
        using var reader = new StreamReader(stream);

        var line = await IssabelAmiConnectionService.ReadBoundedLineAsync(reader, 8, CancellationToken.None);

        Assert.Null(line);
    }

    [Fact]
    public async Task ResponseBlockReader_RejectsEndOfStreamBeforeTerminator()
    {
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("Response: Success\r\nActionID: abc123\r\n"));
        using var reader = new StreamReader(stream);

        await Assert.ThrowsAsync<IOException>(() =>
            IssabelAmiConnectionService.ReadResponseBlockAsync(reader, CancellationToken.None));
    }

    [Fact]
    public async Task ResponseBlockReader_RejectsOversizedLine()
    {
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(new string('x', 2049) + "\\r\\n"));
        using var reader = new StreamReader(stream);

        await Assert.ThrowsAsync<IOException>(() =>
            IssabelAmiConnectionService.ReadResponseBlockAsync(reader, CancellationToken.None));
    }

    [Fact]
    public async Task ResponseBlockReader_RejectsBlockWithoutTerminatorWithinLineLimit()
    {
        var payload = string.Join("\\r\\n", Enumerable.Range(0, 32).Select(i => $"Header-{i}: value")) + "\\r\\n";
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(payload));
        using var reader = new StreamReader(stream);

        await Assert.ThrowsAsync<IOException>(() =>
            IssabelAmiConnectionService.ReadResponseBlockAsync(reader, CancellationToken.None));
    }

    [Fact]
    public async Task ResponseBlockReader_AcceptsOnlyTerminatedResponseBlock()
    {
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("Response: Success\r\nActionID: abc123\r\n\r\n"));
        using var reader = new StreamReader(stream);

        var lines = await IssabelAmiConnectionService.ReadResponseBlockAsync(reader, CancellationToken.None);

        Assert.Equal(new[] { "Response: Success", "ActionID: abc123" }, lines);
    }

}
