using System.Net;
using System.Text;
using System.Text.Json;
using Xunit;

public sealed class UmiMomOptimizerClientTests
{
    [Fact]
    public async Task Parses_Validated_Solver_Result()
    {
        const string payload = """
        {
          "status":"OPTIMAL",
          "objective":"MINIMIZE_MAKESPAN",
          "makespan":7,
          "solver_version":"1.15.2",
          "validation":{"passed":true},
          "requires_human_approval":true,
          "dispatch_issued":false
        }
        """;
        using var http = new HttpClient(new StubHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        }))) { BaseAddress = new Uri("http://optimizer") };
        var client = new UmiMomOptimizerClient(http);
        using var request = JsonDocument.Parse("{\"jobs\":[]}");

        var result = await client.SolveAsync(request.RootElement, CancellationToken.None);

        Assert.Equal("OPTIMAL", result.Status);
        Assert.Equal(7, result.Makespan);
        Assert.True(result.ValidationPassed);
        Assert.True(result.RequiresHumanApproval);
        Assert.False(result.DispatchIssued);
    }

    [Fact]
    public async Task Maps_Invalid_Or_Infeasible_Optimizer_Request()
    {
        using var http = new HttpClient(new StubHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.UnprocessableEntity)
        {
            Content = new StringContent("{\"detail\":\"infeasible\"}", Encoding.UTF8, "application/json")
        }))) { BaseAddress = new Uri("http://optimizer") };
        var client = new UmiMomOptimizerClient(http);
        using var request = JsonDocument.Parse("{}");
        await Assert.ThrowsAsync<OptimizerRejectedException>(() => client.SolveAsync(request.RootElement, CancellationToken.None));
    }

    [Fact]
    public async Task Maps_Unavailable_Optimizer_Service()
    {
        using var http = new HttpClient(new StubHandler((_, _) => throw new HttpRequestException("offline")))
        { BaseAddress = new Uri("http://optimizer") };
        var client = new UmiMomOptimizerClient(http);
        using var request = JsonDocument.Parse("{}");
        await Assert.ThrowsAsync<OptimizerUnavailableException>(() => client.SolveAsync(request.RootElement, CancellationToken.None));
    }

    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            send(request, cancellationToken);
    }
}
