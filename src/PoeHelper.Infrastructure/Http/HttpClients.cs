using System.Net;

namespace PoeHelper.Infrastructure.Http;

public static class HttpClients
{
    public const string UserAgent = "poe-price-dev/0.1";

    public static HttpClient Create(TimeSpan timeout)
    {
        var http = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All })
        {
            Timeout = timeout,
        };
        http.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        return http;
    }
}
