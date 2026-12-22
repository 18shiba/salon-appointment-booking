using System.Net;
using System.Text;

namespace Booking.Tests.Catalog;

/// <summary>
/// Answers HTTP requests from a queue of scripted responses and records every request it sees.
/// When the queue runs out, the last response is repeated.
/// </summary>
internal sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Queue<Func<HttpRequestMessage, HttpResponseMessage>> _responses = new();
    private Func<HttpRequestMessage, HttpResponseMessage>? _last;

    public List<Uri> Requests { get; } = [];

    public StubHttpMessageHandler Respond(HttpStatusCode status, string? json = null)
    {
        _responses.Enqueue(_ => new HttpResponseMessage(status)
        {
            Content = json is null ? null : new StringContent(json, Encoding.UTF8, "application/json"),
        });
        return this;
    }

    public StubHttpMessageHandler Throw(Exception exception)
    {
        _responses.Enqueue(_ => throw exception);
        return this;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Requests.Add(request.RequestUri!);

        if (_responses.TryDequeue(out var next))
        {
            _last = next;
        }

        var respond = _last ?? throw new InvalidOperationException("No response scripted.");
        return Task.FromResult(respond(request));
    }
}
