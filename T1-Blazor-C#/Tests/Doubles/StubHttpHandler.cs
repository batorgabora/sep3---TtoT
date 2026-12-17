using System.Net;

namespace TtoT_Blazor.Tests.Doubles;

public class StubHttpHandler : HttpMessageHandler
{
    public HttpStatusCode StatusCode { get; set; } = HttpStatusCode.OK;
    public string Body { get; set; } = "";
    public string? Url { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Url = request.RequestUri!.PathAndQuery;
        return Task.FromResult(new HttpResponseMessage(StatusCode) { Content = new StringContent(Body) });
    }
}
