using System.Net;
using System.Text;

namespace TtoT_Blazor.Tests.Doubles;

public class StubHttpHandler : HttpMessageHandler
{
    public HttpStatusCode StatusCode { get; set; } = HttpStatusCode.OK;
    public string Body { get; set; } = "";

    public HttpMethod? Method { get; private set; }
    public string? Url { get; private set; }
    public string? SentBody { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Method = request.Method;
        Url = request.RequestUri!.PathAndQuery;
        SentBody = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);

        return new HttpResponseMessage(StatusCode)
        {
            Content = new StringContent(Body, Encoding.UTF8, "application/json")
        };
    }
}
