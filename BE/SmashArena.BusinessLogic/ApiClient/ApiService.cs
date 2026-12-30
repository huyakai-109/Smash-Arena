using System.Net.Http.Headers;
using System.Text;
using SmashArena.Common.Helpers;
using Microsoft.Extensions.Logging;

namespace SmashArena.BusinessLogic.ApiClient
{
    // Calls to external HTTP APIs through the typed HttpClient registered in
    // ApiServiceInjection (IHttpClientFactory pools the connections). Headers are
    // set per request, never on the shared client.
    public interface IApiService
    {
        Task<TResult?> Get<TResult>(string url, Dictionary<string, string>? headers = null, int timeoutSeconds = 30, CancellationToken cancellationToken = default)
            where TResult : class;

        Task<TResult?> Post<TResult>(string url, object? body, Dictionary<string, string>? headers = null, int timeoutSeconds = 30, CancellationToken cancellationToken = default)
            where TResult : class;
    }

    public class ApiService(
        HttpClient httpClient,
        ILogger<ApiService> logger) : IApiService
    {
        public Task<TResult?> Get<TResult>(string url, Dictionary<string, string>? headers = null, int timeoutSeconds = 30, CancellationToken cancellationToken = default)
            where TResult : class
        {
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            return Send<TResult>(request, headers, timeoutSeconds, cancellationToken);
        }

        public Task<TResult?> Post<TResult>(string url, object? body, Dictionary<string, string>? headers = null, int timeoutSeconds = 30, CancellationToken cancellationToken = default)
            where TResult : class
        {
            var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(body.ToJson(), Encoding.UTF8, "application/json"),
            };
            return Send<TResult>(request, headers, timeoutSeconds, cancellationToken);
        }

        private async Task<TResult?> Send<TResult>(HttpRequestMessage request, Dictionary<string, string>? headers, int timeoutSeconds, CancellationToken cancellationToken)
            where TResult : class
        {
            using (request)
            {
                foreach (var header in headers ?? [])
                {
                    request.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }

                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

                using var response = await httpClient.SendAsync(request, timeout.Token);
                if (!response.IsSuccessStatusCode)
                {
                    // The URL may carry query secrets: log only the host and path.
                    logger.LogError("External call {Method} {Host}{Path} failed with {StatusCode}",
                        request.Method, request.RequestUri?.Host, request.RequestUri?.AbsolutePath, (int)response.StatusCode);
                    return null;
                }

                var content = await response.Content.ReadAsStringAsync(timeout.Token);
                return typeof(TResult) == typeof(string) ? (TResult)(object)content : content.ToObject<TResult>();
            }
        }
    }
}
