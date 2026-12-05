using System.Net.Http.Json;
using System.Text.Json;

namespace ComandasApp.Client.Services
{
    public class GraphQlClientException : Exception
    {
        public string? ErrorCode { get; }

        public GraphQlClientException(string message, string? errorCode = null) : base(message)
        {
            ErrorCode = errorCode;
        }
    }

    public class GraphQlClientService
    {
        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly HttpClient _http;

        public GraphQlClientService(HttpClient http)
        {
            _http = http;
        }

        public async Task<TData> SendAsync<TData>(
            string query,
            object? variables = null,
            CancellationToken cancellationToken = default)
        {
            var payload = new
            {
                query,
                variables
            };

            using var response = await _http.PostAsJsonAsync("/graphql", payload, cancellationToken);
            var envelope = await response.Content.ReadFromJsonAsync<GraphQlEnvelope<TData>>(SerializerOptions, cancellationToken);

            if (envelope?.Errors is { Count: > 0 })
            {
                var first = envelope.Errors[0];
                var code = first.Extensions?.TryGetValue("code", out var codeEl) == true
                    ? codeEl.GetString()
                    : null;
                throw new GraphQlClientException(
                    string.IsNullOrWhiteSpace(first.Message) ? "Ocurrió un error al procesar la solicitud." : first.Message,
                    code);
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new GraphQlClientException($"Error del servidor ({(int)response.StatusCode}).");
            }

            if (envelope is null || envelope.Data is null)
            {
                throw new GraphQlClientException("Respuesta vacía del servidor GraphQL.");
            }

            return envelope.Data;
        }

        private class GraphQlEnvelope<TData>
        {
            public TData? Data { get; set; }
            public List<GraphQlError>? Errors { get; set; }
        }

        private class GraphQlError
        {
            public string Message { get; set; } = string.Empty;
            public Dictionary<string, JsonElement>? Extensions { get; set; }
        }
    }
}
