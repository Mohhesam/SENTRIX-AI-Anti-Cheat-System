using System;
using System.Net.Http;
using System.Text;
using System.Windows;
using Newtonsoft.Json;

namespace SENTRXAI_Dashboard
{
    public partial class SignupWindow : Window
    {
        private static readonly HttpClient client = new HttpClient();

        private const string FirebaseApiKey = "AIzaSyATqZnMVpOAshk7YCaTGkJKh5tFe95LcWg";
        private const string DatabaseUrl = "https://sentrix-ai-cd8b6-default-rtdb.firebaseio.com/";

        public SignupWindow()
        {
            InitializeComponent();
        }

        private async void Signup_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameBox.Text.Trim().ToLower();
            string email = EmailBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Please fill all fields!");
                return;
            }

            if (password.Length < 6)
            {
                MessageBox.Show("Password must be at least 6 characters.");
                return;
            }

            try
            {
                var authData = new
                {
                    email = email,
                    password = password,
                    returnSecureToken = true
                };

                string authUrl = $"https://identitytoolkit.googleapis.com/v1/accounts:signUp?key={FirebaseApiKey}";
                string authJson = JsonConvert.SerializeObject(authData);

                HttpResponseMessage authResponse = await client.PostAsync(
                    authUrl,
                    new StringContent(authJson, Encoding.UTF8, "application/json")
                );

                string authResult = await authResponse.Content.ReadAsStringAsync();

                if (!authResponse.IsSuccessStatusCode)
                {
                    MessageBox.Show("Signup failed. Email may already be used.");
                    return;
                }

                dynamic auth = JsonConvert.DeserializeObject(authResult);
                string uid = auth.localId;

                var userData = new
                {
                    username = username,
                    email = email,
                    uid = uid,
                    role = email.ToLower().Contains("admin") ? "admin" : "player",
                    createdAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                string dbUrl = $"{DatabaseUrl}users/{username}.json";
                string dbJson = JsonConvert.SerializeObject(userData);

                await client.PutAsync(
                    dbUrl,
                    new StringContent(dbJson, Encoding.UTF8, "application/json")
                );

                MessageBox.Show("Account created successfully!");

                LoginWindow login = new LoginWindow();
                login.Show();
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }
    }
}