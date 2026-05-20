using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using DevOpsMonitor.VSExtension.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace DevOpsMonitor.VSExtension.Services
{
    // Thin HTTP client around the DevOps Monitor backend.
    // We use Newtonsoft.Json with a snake_case contract resolver so the wire
    // format matches the backend's System.Text.Json snake_case naming.
    public class ApiClient
    {
        private readonly SettingsStore _settings;
        private readonly HttpClient _http;
        private readonly JsonSerializerSettings _json = new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver
            {
                NamingStrategy = new SnakeCaseNamingStrategy()
            },
            NullValueHandling = NullValueHandling.Ignore
        };

        public ApiClient(SettingsStore settings)
        {
            _settings = settings;
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("DevOpsMonitor.VSExtension", "1.0"));
        }

        public async Task<LoginResponse> LoginAsync(string email, string password)
        {
            var resp = await PostAsync<LoginRequest, LoginResponse>(
                "/api/auth/login", new LoginRequest { Email = email, Password = password }, requireAuth: false);
            if (resp != null)
            {
                _settings.AuthToken = resp.Token;
                _settings.UserId = resp.User?.Id;
                _settings.UserEmail = resp.User?.Email;
                _settings.UserFullName = resp.User?.FullName;
                _settings.Save();
            }
            return resp;
        }

        public Task SendHeartbeatAsync(HeartbeatPayload payload) =>
            PostAsync<HeartbeatPayload, object>("/api/telemetry/heartbeat", payload);

        public Task SendEventAsync(TelemetryEvent ev) =>
            PostAsync<TelemetryEvent, object>("/api/telemetry/event", ev);

        public Task SendBuildAsync(BuildEventPayload payload) =>
            PostAsync<BuildEventPayload, object>("/api/telemetry/build", payload);

        public Task StartSessionAsync() =>
            PostAsync<object, object>("/api/telemetry/session/start", new
            {
                machineName = Environment.MachineName,
                vsVersion = GetVsVersion()
            });

        public Task EndSessionAsync(int activeMinutes, int idleMinutes) =>
            PostAsync<object, object>("/api/telemetry/session/end", new { activeMinutes, idleMinutes });

        // ---- transport ----

        private async Task<TResp> PostAsync<TReq, TResp>(string path, TReq body, bool requireAuth = true)
        {
            try
            {
                var req = new HttpRequestMessage(HttpMethod.Post, _settings.ServerUrl + path)
                {
                    Content = new StringContent(JsonConvert.SerializeObject(body, _json), Encoding.UTF8, "application/json")
                };
                if (requireAuth && !string.IsNullOrEmpty(_settings.AuthToken))
                {
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.AuthToken);
                }
                using (var resp = await _http.SendAsync(req).ConfigureAwait(false))
                {
                    var text = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (!resp.IsSuccessStatusCode)
                    {
                        Debug.WriteLine($"[DevOpsMonitor] {path} -> {(int)resp.StatusCode} {text}");
                        if ((int)resp.StatusCode == 401)
                        {
                            _settings.Clear();
                        }
                        return default(TResp);
                    }
                    if (typeof(TResp) == typeof(object) || string.IsNullOrEmpty(text)) return default(TResp);
                    return JsonConvert.DeserializeObject<TResp>(text, _json);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[DevOpsMonitor] HTTP error: " + ex.Message);
                return default(TResp);
            }
        }

        private static string GetVsVersion()
        {
            try { return System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "unknown"; }
            catch { return "unknown"; }
        }
    }
}
