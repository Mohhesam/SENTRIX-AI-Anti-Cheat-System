using System;
using System.Configuration;
using System.Net.Http;
using System.Text;
using System.Windows;
using Newtonsoft.Json;
using System.IO;
namespace SENTRXAI_Dashboard
{
    public partial class LoginWindow : Window
    {
        private static readonly HttpClient client = new HttpClient();

        private const string ApiKey = "AIzaSyATqZnMVpOAshk7YCaTGkJKh5tFe95LcWg";
        private const string DatabaseUrl = "https://sentrix-ai-cd8b6-default-rtdb.firebaseio.com/";

        public LoginWindow()
        {
            InitializeComponent();
            LoadSavedCredentials();
        }

        private void LoadSavedCredentials()
        {
            try
            {
                bool rememberMe = bool.Parse(ConfigurationManager.AppSettings["RememberMe"] ?? "false");
                if (rememberMe)
                {
                    EmailBox.Text = ConfigurationManager.AppSettings["SavedEmail"] ?? "";
                    PasswordBox.Password = ConfigurationManager.AppSettings["SavedPassword"] ?? "";
                    RememberMeCheckBox.IsChecked = true;
                }
            }
            catch { }
        }

        private void SaveCredentials(string email, string password, bool remember)
        {
            try
            {
                var config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);

                if (config.AppSettings.Settings["SavedEmail"] == null)
                    config.AppSettings.Settings.Add("SavedEmail", "");
                if (config.AppSettings.Settings["SavedPassword"] == null)
                    config.AppSettings.Settings.Add("SavedPassword", "");
                if (config.AppSettings.Settings["RememberMe"] == null)
                    config.AppSettings.Settings.Add("RememberMe", "false");

                config.AppSettings.Settings["SavedEmail"].Value = remember ? email : "";
                config.AppSettings.Settings["SavedPassword"].Value = remember ? password : "";
                config.AppSettings.Settings["RememberMe"].Value = remember.ToString().ToLower();

                config.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("appSettings");
            }
            catch { }
        }

        private void SignUpButton_Click(object sender, RoutedEventArgs e)
        {
            new SignupWindow().Show();
        }

        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string userInput = EmailBox.Text.Trim();
            string password = PasswordBox.Password;
            bool remember = RememberMeCheckBox.IsChecked == true;

            if (string.IsNullOrWhiteSpace(userInput) || string.IsNullOrWhiteSpace(password))
            {
                StatusText.Text = "Enter email/username and password";
                return;
            }

            LoginButton.IsEnabled = false;
            StatusText.Text = "Checking...";

            try
            {
                string email = userInput;

                if (!userInput.Contains("@"))
                {
                    string dbUrl = $"{DatabaseUrl}users/{userInput.ToLower()}.json";
                    HttpResponseMessage dbResponse = await client.GetAsync(dbUrl);
                    string dbJson = await dbResponse.Content.ReadAsStringAsync();

                    if (!dbResponse.IsSuccessStatusCode || dbJson == "null")
                    {
                        StatusText.Text = "Username not found";
                        return;
                    }

                    dynamic userData = JsonConvert.DeserializeObject(dbJson);
                    email = userData.email;
                }

                SaveCredentials(userInput, password, remember);

                var payload = new { email, password, returnSecureToken = true };
                string authUrl = $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={ApiKey}";
                string json = JsonConvert.SerializeObject(payload);

                HttpResponseMessage response = await client.PostAsync(
                    authUrl,
                    new StringContent(json, Encoding.UTF8, "application/json")
                );

                string result = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    dynamic errorData = JsonConvert.DeserializeObject(result);
                    StatusText.Text = errorData.error.message;
                    return;
                }

                dynamic loginData = JsonConvert.DeserializeObject(result);
                App.CurrentUserId = loginData.localId;
                // جيب الـ username من Firebase
                string dbUrl2 = $"{DatabaseUrl}users.json";
                var usersResp = await client.GetAsync(dbUrl2);
                string usersJson = await usersResp.Content.ReadAsStringAsync();
                dynamic usersData = JsonConvert.DeserializeObject(usersJson);
                App.CurrentUserName = "unknown";
                foreach (var user in usersData)
                {
                    if (user.Value.email == email)
                    {
                        App.CurrentUserName = (string)user.Value.username;
                        break;
                    }
                }
                MessageBox.Show("Username: " + App.CurrentUserName);
                string userFile = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, "Game", "data", "current_user.txt");
                File.WriteAllText(userFile, App.CurrentUserName);
                if (email.ToLower() == "admin@sentrxai.com" || email.ToLower().Contains("admin"))
                    new AdminDashboard().Show();
                else
                    new PlayerDashboard().Show();

                Close();
            }
            catch (Exception ex)
            {
                StatusText.Text = "Connection error: " + ex.Message;
            }
            finally
            {
                LoginButton.IsEnabled = true;
            }
        }
    }
}