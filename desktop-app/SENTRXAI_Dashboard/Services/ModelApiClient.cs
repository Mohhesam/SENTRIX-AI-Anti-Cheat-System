using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SENTRXAI_Dashboard.Services
{
    public class RiskResult
    {
        // Share of the session's time windows that the model flagged, from 0 to 100.
        [JsonProperty("score")] public double Score { get; set; }
        [JsonProperty("status")] public string Status { get; set; }
        [JsonProperty("model")] public string Model { get; set; }
        [JsonProperty("windows")] public int Windows { get; set; }
        [JsonProperty("flaggedWindows")] public int FlaggedWindows { get; set; }
        [JsonProperty("checkedAt")] public string CheckedAt { get; set; }
        // Suspicious sessions in a row, counted by the app.
        [JsonProperty("suspiciousStreak")] public int SuspiciousStreak { get; set; }
    }

    /// <summary>Sends one game session to the model API and returns its risk.</summary>
    public class ModelApiClient
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(90) };

        private readonly string baseUrl;
        private readonly string apiKey;

        public ModelApiClient(string baseUrl, string apiKey)
        {
            this.baseUrl = (baseUrl ?? "").TrimEnd('/');
            this.apiKey = apiKey;
        }

        /// <summary>Returns null when the session is too short to judge.</summary>
        public async Task<RiskResult> CheckSessionAsync(string telemetryCsv)
        {
            using (var form = new MultipartFormDataContent())
            using (var request = new HttpRequestMessage(HttpMethod.Post, baseUrl + "/predict-csv"))
            {
                form.Add(new ByteArrayContent(Encoding.UTF8.GetBytes(telemetryCsv)), "file", "session.csv");
                request.Content = form;
                if (!string.IsNullOrEmpty(apiKey))
                    request.Headers.Add("X-API-Key", apiKey);

                using (var response = await Http.SendAsync(request))
                {
                    if (!response.IsSuccessStatusCode)
                        throw new HttpRequestException("Model API returned " + (int)response.StatusCode + ".");

                    JObject data = JObject.Parse(await response.Content.ReadAsStringAsync());
                    if ((string)data["status"] != "ok")
                        return null;

                    return new RiskResult
                    {
                        Score = Math.Round((double)data["cheat_window_ratio"] * 100, 1),
                        Status = StatusFromLevel((string)data["risk_level"]),
                        Model = (string)data["model_name"],
                        Windows = (int)data["window_count"],
                        FlaggedWindows = (int)data["cheating_window_count"],
                        CheckedAt = DateTime.UtcNow.ToString("o")
                    };
                }
            }
        }

        private static string StatusFromLevel(string level)
        {
            switch (level)
            {
                case "High": return "suspicious";
                case "Medium": return "warning";
                default: return "clean";
            }
        }
    }
}
