using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using SENTRXAI_Dashboard.Services;

namespace SENTRXAI_Dashboard
{
    public partial class LoginWindow : Window
    {
        private static readonly string SavedEmailPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SENTRIX", "last_email.txt");

        public LoginWindow()
        {
            InitializeComponent();

            string savedEmail = ReadSavedEmail();
            EmailBox.Text = savedEmail;
            RememberMeCheckBox.IsChecked = savedEmail.Length > 0;
        }

        private void SignUpButton_Click(object sender, RoutedEventArgs e)
        {
            new SignupWindow().Show();
            Close();
        }

        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string email = EmailBox.Text.Trim();
            string password = PasswordBox.Password;

            if (email.Length == 0 || password.Length == 0)
            {
                StatusText.Text = "Enter your email and password";
                return;
            }

            LoginButton.IsEnabled = false;
            StatusText.Text = "Checking...";

            try
            {
                App.CurrentUser = await App.Firebase.SignInAsync(email, password);
                SaveEmail(RememberMeCheckBox.IsChecked == true ? email : "");

                if (App.CurrentUser.IsAdmin)
                    new AdminDashboard().Show();
                else
                    new PlayerDashboard().Show();

                Close();
            }
            catch (FirebaseException ex)
            {
                StatusText.Text = ex.Message;
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is UriFormatException || ex is InvalidOperationException)
            {
                StatusText.Text = "Could not connect. Check your settings and internet.";
            }
            finally
            {
                LoginButton.IsEnabled = true;
            }
        }

        private static string ReadSavedEmail()
        {
            try
            {
                return File.Exists(SavedEmailPath) ? File.ReadAllText(SavedEmailPath).Trim() : "";
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return "";
            }
        }

        // Only the email is remembered. The password is never saved.
        private static void SaveEmail(string email)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SavedEmailPath));
                File.WriteAllText(SavedEmailPath, email);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                System.Diagnostics.Debug.WriteLine("Could not save the email: " + ex.Message);
            }
        }
    }
}
