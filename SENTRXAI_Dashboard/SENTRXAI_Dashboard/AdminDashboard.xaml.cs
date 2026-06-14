using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace SENTRXAI_Dashboard
{
    public partial class AdminDashboard : Window
    {
        private readonly string baseFolder = AppDomain.CurrentDomain.BaseDirectory;

        public AdminDashboard()
        {
            InitializeComponent();
            LoadPlayers();
        }

        private void LoadPlayers()
        {
            SuspiciousList.ItemsSource = new List<PlayerData>
            {
                new PlayerData("AK_Destroyer", "AK", 94, "Suspicious", "#FF4D57", "#3A1C25", "#2A1118"),
                new PlayerData("XRaptor99", "XR", 78, "Warning", "#FFB000", "#3A3016", "#2E240D"),
                new PlayerData("SnipeKing", "SN", 65, "Warning", "#FFB000", "#3A3016", "#2E240D"),
                new PlayerData("Amir_Pro", "AM", 12, "Clean", "#00FF8A", "#0A3A2B", "#0B3125")
            };
        }

        private void LaunchGame_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string gamePath = Path.Combine(baseFolder, "Game", "bin_win32", "ac_client.exe");

                if (!File.Exists(gamePath))
                {
                    MessageBox.Show(
                        "Game not found:\n" + gamePath,
                        "SENTRXAI",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );
                    return;
                }

                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = gamePath,
                    WorkingDirectory = Path.GetDirectoryName(gamePath),
                    UseShellExecute = true
                };

                Process.Start(startInfo);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Launch error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            Close();
        }

        private void PlayerProfile_Click(object sender, RoutedEventArgs e)
        {
            PlayerDashboard playerDashboard = new PlayerDashboard();
            playerDashboard.Show();
            Close();
        }

        private Brush GetBrush(string color)
        {
            Brush brush = (Brush)new BrushConverter().ConvertFromString(color);
            brush.Freeze();
            return brush;
        }
    }

    public class PlayerData
    {
        public string Player { get; set; }
        public string Initials { get; set; }
        public int Threat { get; set; }
        public string ThreatText { get; set; }
        public string Status { get; set; }
        public Brush StatusColor { get; set; }
        public Brush AvatarColor { get; set; }
        public Brush BadgeBg { get; set; }

        public PlayerData(
            string player,
            string initials,
            int threat,
            string status,
            string color,
            string avatarColor,
            string badgeBg)
        {
            Player = player;
            Initials = initials;
            Threat = threat;
            ThreatText = "Threat: " + threat + "%";
            Status = status;

            StatusColor = CreateBrush(color);
            AvatarColor = CreateBrush(avatarColor);
            BadgeBg = CreateBrush(badgeBg);
        }

        private static Brush CreateBrush(string color)
        {
            Brush brush = (Brush)new BrushConverter().ConvertFromString(color);
            brush.Freeze();
            return brush;
        }
    }
}