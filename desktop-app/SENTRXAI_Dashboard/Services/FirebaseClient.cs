using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SENTRXAI_Dashboard.Services
{
    public class FirebaseException : Exception
    {
        public FirebaseException(string message) : base(message) { }
    }

    public class UserSession
    {
        public string Uid { get; set; }
        public string Email { get; set; }
        public string Username { get; set; }
        public string Role { get; set; }
        public bool IsAdmin { get { return Role == "admin"; } }
    }

    /// <summary>
    /// Signs users in with Firebase Authentication and sends the user's token
    /// with every database request, so the database rules decide who sees what.
    /// </summary>
    public class FirebaseClient
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        private static readonly Regex UsernamePattern = new Regex("^[a-z0-9_]{3,20}$");

        private readonly string apiKey;
        private readonly string databaseUrl;
        private readonly string authUrl;
        private readonly string tokenUrl;

        private string idToken;
        private string refreshToken;
        private DateTime tokenExpiresUtc;

        public FirebaseClient(
            string apiKey,
            string databaseUrl,
            string authUrl = "https://identitytoolkit.googleapis.com/v1",
            string tokenUrl = "https://securetoken.googleapis.com/v1")
        {
            this.apiKey = apiKey;
            this.databaseUrl = (databaseUrl ?? "").TrimEnd('/');
            this.authUrl = authUrl;
            this.tokenUrl = tokenUrl;
        }

        // The username becomes part of file names, so only safe characters are allowed.
        public static bool IsValidUsername(string username)
        {
            return username != null && UsernamePattern.IsMatch(username);
        }

        public async Task<UserSession> SignInAsync(string email, string password)
        {
            email = email.Trim().ToLowerInvariant();
            string uid = await AuthenticateAsync("signInWithPassword", email, password);
            JObject profile = await GetAsync("users/" + uid) as JObject;

            if (profile == null)
                return await CreateProfileAsync(uid, email, UsernameFromEmail(email));

            JToken banned = await GetAsync("players/" + uid + "/banned");
            if (banned != null && banned.Type == JTokenType.Boolean && (bool)banned)
                throw new FirebaseException("This account is banned.");

            string username = (string)profile["username"];
            return new UserSession
            {
                Uid = uid,
                Email = email,
                Username = IsValidUsername(username) ? username : UsernameFromEmail(email),
                Role = (string)profile["role"] ?? "player"
            };
        }

        public async Task<UserSession> SignUpAsync(string username, string email, string password)
        {
            if (!IsValidUsername(username))
                throw new FirebaseException("Username must be 3 to 20 letters, numbers or underscores.");

            email = email.Trim().ToLowerInvariant();
            string uid = await AuthenticateAsync("signUp", email, password);
            return await CreateProfileAsync(uid, email, username);
        }

        public async Task<JToken> GetAsync(string path)
        {
            return await SendAsync(HttpMethod.Get, path, null);
        }

        public async Task PutAsync(string path, object value)
        {
            await SendAsync(HttpMethod.Put, path, value);
        }

        private async Task<UserSession> CreateProfileAsync(string uid, string email, string username)
        {
            // New accounts are always players. An admin is set by hand in the Firebase console.
            await PutAsync("users/" + uid, new
            {
                username,
                email,
                role = "player",
                createdAt = DateTime.UtcNow.ToString("o")
            });

            return new UserSession { Uid = uid, Email = email, Username = username, Role = "player" };
        }

        private static string UsernameFromEmail(string email)
        {
            string name = Regex.Replace(email.Split('@')[0].ToLowerInvariant(), "[^a-z0-9_]", "_");
            if (name.Length > 20) name = name.Substring(0, 20);
            return name.PadRight(3, '_');
        }

        private async Task<string> AuthenticateAsync(string action, string email, string password)
        {
            string body = JsonConvert.SerializeObject(new { email, password, returnSecureToken = true });
            string url = authUrl + "/accounts:" + action + "?key=" + Uri.EscapeDataString(apiKey);

            using (var content = new StringContent(body, Encoding.UTF8, "application/json"))
            using (var response = await Http.PostAsync(url, content))
            {
                JObject data = ParseObject(await response.Content.ReadAsStringAsync());
                if (!response.IsSuccessStatusCode)
                    throw new FirebaseException(FriendlyAuthError((string)data.SelectToken("error.message")));

                StoreToken((string)data["idToken"], (string)data["refreshToken"], (string)data["expiresIn"]);
                return (string)data["localId"];
            }
        }

        private async Task<string> GetTokenAsync()
        {
            if (idToken == null)
                throw new FirebaseException("Please sign in first.");

            if (DateTime.UtcNow < tokenExpiresUtc)
                return idToken;

            var form = new Dictionary<string, string>
            {
                { "grant_type", "refresh_token" },
                { "refresh_token", refreshToken }
            };

            using (var content = new FormUrlEncodedContent(form))
            using (var response = await Http.PostAsync(tokenUrl + "/token?key=" + Uri.EscapeDataString(apiKey), content))
            {
                if (!response.IsSuccessStatusCode)
                    throw new FirebaseException("Your session has expired. Please sign in again.");

                JObject data = ParseObject(await response.Content.ReadAsStringAsync());
                StoreToken((string)data["id_token"], (string)data["refresh_token"], (string)data["expires_in"]);
                return idToken;
            }
        }

        private void StoreToken(string token, string refresh, string expiresIn)
        {
            int seconds;
            if (!int.TryParse(expiresIn, out seconds)) seconds = 3600;

            idToken = token;
            refreshToken = refresh;
            tokenExpiresUtc = DateTime.UtcNow.AddSeconds(seconds - 60);
        }

        private async Task<JToken> SendAsync(HttpMethod method, string path, object value)
        {
            string token = await GetTokenAsync();
            string url = databaseUrl + "/" + path + ".json?auth=" + Uri.EscapeDataString(token);

            using (var request = new HttpRequestMessage(method, url))
            {
                if (value != null)
                    request.Content = new StringContent(JsonConvert.SerializeObject(value), Encoding.UTF8, "application/json");

                using (var response = await Http.SendAsync(request))
                {
                    if (!response.IsSuccessStatusCode)
                        throw new FirebaseException("The database refused the request (" + (int)response.StatusCode + ").");

                    string text = await response.Content.ReadAsStringAsync();
                    return string.IsNullOrWhiteSpace(text) ? null : JToken.Parse(text);
                }
            }
        }

        private static JObject ParseObject(string text)
        {
            try { return JObject.Parse(text); }
            catch (JsonException) { return new JObject(); }
        }

        private static string FriendlyAuthError(string code)
        {
            code = code ?? "";
            if (code.StartsWith("EMAIL_EXISTS")) return "This email already has an account.";
            if (code.StartsWith("WEAK_PASSWORD")) return "Password must be at least 6 characters.";
            if (code.StartsWith("TOO_MANY_ATTEMPTS")) return "Too many attempts. Try again later.";
            if (code.StartsWith("INVALID_") || code.StartsWith("EMAIL_NOT_FOUND"))
                return "Wrong email or password.";
            return "Could not sign in. Check your Firebase settings and connection.";
        }
    }
}
