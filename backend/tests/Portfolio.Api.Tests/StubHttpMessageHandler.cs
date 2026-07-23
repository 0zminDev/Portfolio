using System.Net;
using System.Text;

namespace Portfolio.Api.Tests;

/// <summary>Minimal HttpMessageHandler stub so GitHub API calls never hit the network in tests.</summary>
public class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;
    private HttpStatusCode? _failWith;

    public int CallCount { get; private set; }

    private StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        _respond = respond;
    }

    public static StubHttpMessageHandler ReturningJson(string json) =>
        new(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        });

    public static StubHttpMessageHandler Failing(HttpStatusCode statusCode) =>
        new(_ => new HttpResponseMessage(statusCode));

    public void FailNextRequestsWith(HttpStatusCode statusCode) => _failWith = statusCode;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        CallCount++;
        var response = _failWith is { } status ? new HttpResponseMessage(status) : _respond(request);
        return Task.FromResult(response);
    }
}
