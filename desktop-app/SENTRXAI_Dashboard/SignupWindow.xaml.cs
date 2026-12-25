using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using SENTRXAI_Dashboard.Services;

namespace SENTRXAI_Dashboard
{
    public partial class SignupWindow : Window
    {
        public SignupWindow()
        {
            InitializeComponent();
        }

        private async void Signup_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameBox.Text.Trim().ToLowerInvariant();
            string email = EmailBox.Text.Trim();
            string password = PasswordBox.Password;

            if (username.Length == 0 || email.Length == 0 || password.Length == 0)
            {
                MessageBox.Show("Please fill all fields.");
                return;
            }

            try
            {
                await App.Firebase.SignUpAsync(username, email, password);
                MessageBox.Show("Account created. You can sign in now.");
                new LoginWindow().Show();
                Close();
            }
            catch (FirebaseException ex)
            {
                MessageBox.Show(ex.Message);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is UriFormatException || ex is InvalidOperationException)
            {
                MessageBox.Show("Could not connect. Check your settings and internet.");
            }
        }
    }
}
