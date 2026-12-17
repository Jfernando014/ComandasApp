using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ComandasApp.Contracts.Auth;
using Microsoft.JSInterop;

namespace ComandasApp.Client.Services
{
    public class ClientAuthService
    {
        private const string TokenKey = "comandas_auth_token";
        private const string UserKey = "comandas_auth_user";

        private readonly HttpClient _http;
        private readonly IJSRuntime _js;
        private bool _initialized;

        public ClientAuthService(HttpClient http, IJSRuntime js)
        {
            _http = http;
            _js = js;
        }

        public string? Token { get; private set; }
        public StaffUserDto? CurrentUser { get; private set; }
        public bool IsInitialized => _initialized;
        public bool IsAuthenticated => !string.IsNullOrWhiteSpace(Token) && CurrentUser is not null;
        public bool IsAdmin => string.Equals(CurrentUser?.Role, "Admin", StringComparison.OrdinalIgnoreCase);

        public event Action? AuthStateChanged;

        public async Task InitializeAsync()
        {
            if (_initialized)
                return;

            try
            {
                var storedToken = await _js.InvokeAsync<string?>("localStorage.getItem", TokenKey);
                var storedUserJson = await _js.InvokeAsync<string?>("localStorage.getItem", UserKey);

                if (!string.IsNullOrWhiteSpace(storedToken))
                {
                    Token = storedToken;
                    ApplyAuthHeader(storedToken);

                    if (!string.IsNullOrWhiteSpace(storedUserJson))
                    {
                        CurrentUser = JsonSerializer.Deserialize<StaffUserDto>(storedUserJson);
                    }

                    // Validar sesión vigente contra el servidor
                    using var meResponse = await _http.GetAsync("/api/auth/me");
                    if (meResponse.IsSuccessStatusCode)
                    {
                        CurrentUser = await meResponse.Content.ReadFromJsonAsync<StaffUserDto>();
                        if (CurrentUser != null)
                        {
                            await _js.InvokeVoidAsync("localStorage.setItem", UserKey, JsonSerializer.Serialize(CurrentUser));
                        }
                    }
                    else if (meResponse.StatusCode == HttpStatusCode.Unauthorized)
                    {
                        await ClearSessionAsync();
                    }
                }
            }
            catch
            {
                // Mantener estado local si la red está temporalmente caída
            }
            finally
            {
                _initialized = true;
                AuthStateChanged?.Invoke();
            }
        }

        public async Task<List<StaffUserDto>> GetActiveStaffAsync()
        {
            var result = await _http.GetFromJsonAsync<List<StaffUserDto>>("/api/auth/staff");
            return result ?? new List<StaffUserDto>();
        }

        public async Task<List<StaffUserDto>> GetAllStaffAsync()
        {
            using var response = await _http.GetAsync("/api/auth/staff/all");
            if (!response.IsSuccessStatusCode)
                return new List<StaffUserDto>();

            return await response.Content.ReadFromJsonAsync<List<StaffUserDto>>() ?? new List<StaffUserDto>();
        }

        public async Task<(bool Success, string? Error)> LoginWithPinAsync(string pin, Guid? staffId = null)
        {
            try
            {
                using var response = await _http.PostAsJsonAsync(
                    "/api/auth/login-pin",
                    new LoginPinRequestDto { Pin = pin, StaffId = staffId });

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    return (false, "PIN incorrecto. Verifica e intenta de nuevo.");

                if (!response.IsSuccessStatusCode)
                {
                    var err = await response.Content.ReadFromJsonAsync<ErrorPayload>();
                    return (false, err?.Error ?? "No se pudo iniciar sesión.");
                }

                var payload = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
                if (payload is null || string.IsNullOrWhiteSpace(payload.Token))
                    return (false, "Respuesta de autenticación inválida.");

                Token = payload.Token;
                CurrentUser = payload.User;
                _initialized = true;

                ApplyAuthHeader(Token);

                await _js.InvokeVoidAsync("localStorage.setItem", TokenKey, Token);
                await _js.InvokeVoidAsync("localStorage.setItem", UserKey, JsonSerializer.Serialize(CurrentUser));

                AuthStateChanged?.Invoke();
                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, $"Error de conexión: {ex.Message}");
            }
        }

        public async Task<(StaffUserDto? Created, string? Error)> CreateStaffAsync(CreateStaffRequestDto request)
        {
            try
            {
                using var response = await _http.PostAsJsonAsync("/api/auth/staff", request);
                if (!response.IsSuccessStatusCode)
                {
                    var err = await response.Content.ReadFromJsonAsync<ErrorPayload>();
                    return (null, err?.Error ?? "No se pudo crear el integrante.");
                }

                var created = await response.Content.ReadFromJsonAsync<StaffUserDto>();
                return (created, null);
            }
            catch (Exception ex)
            {
                return (null, ex.Message);
            }
        }

        public async Task<(StaffUserDto? Updated, string? Error)> ToggleStaffActiveAsync(Guid staffId)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Patch, $"/api/auth/staff/{staffId}/toggle");
                using var response = await _http.SendAsync(req);
                if (!response.IsSuccessStatusCode)
                {
                    var err = await response.Content.ReadFromJsonAsync<ErrorPayload>();
                    return (null, err?.Error ?? "No se pudo actualizar el estado.");
                }

                var updated = await response.Content.ReadFromJsonAsync<StaffUserDto>();
                return (updated, null);
            }
            catch (Exception ex)
            {
                return (null, ex.Message);
            }
        }

        public async Task LogoutAsync()
        {
            await ClearSessionAsync();
            AuthStateChanged?.Invoke();
        }

        public string GetDefaultRouteForCurrentUser() => CurrentUser?.Role?.ToUpperInvariant() switch
        {
            "KITCHEN" => "/kitchen",
            _ => "/"
        };

        private async Task ClearSessionAsync()
        {
            Token = null;
            CurrentUser = null;
            _http.DefaultRequestHeaders.Authorization = null;
            try
            {
                await _js.InvokeVoidAsync("localStorage.removeItem", TokenKey);
                await _js.InvokeVoidAsync("localStorage.removeItem", UserKey);
            }
            catch
            {
            }
        }

        private void ApplyAuthHeader(string token)
        {
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        private class ErrorPayload
        {
            public string? Error { get; set; }
        }
    }
}
