using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;
using SENTRXAI_Dashboard.Services;

namespace SENTRXAI_Dashboard
{
    public partial class PlayerDashboard : Window
    {
        private const double BarWidth = 120;

        private readonly UserSession user = App.CurrentUser;
        private readonly string playerPath;
        private readonly GameFiles files;
        private readonly DispatcherTimer refreshTimer;

        private bool isRefreshing;
        private int uploadedKills = -1;
        private int uploadedDeaths = -1;

        public PlayerDashboard()
        {
            InitializeComponent();

            string baseFolder = AppDomain.CurrentDomain.BaseDirectory;
            playerPath = "players/" + user.Uid;
            files = new GameFiles(Path.Combine(baseFolder, "Game", "data"), user.Username);

            PlayerNameText.Text = user.Username;
            InitialsText.Text = user.Username.Substring(0, Math.Min(2, user.Username.Length)).ToUpperInvariant();
            ShowRisk(null, "Not checked yet");

            refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            refreshTimer.Tick += async (s, e) => await RefreshAsync();
            Closed += (s, e) => refreshTimer.Stop();
            Loaded += async (s, e) =>
            {
                await LoadSavedDataAsync();
                await RefreshAsync();
                refreshTimer.Start();
            };
        }

        // Shows what was saved online, so a player sees their stats on a new computer too.
        private async Task LoadSavedDataAsync()
        {
            try
            {
                JObject saved = await App.Firebase.GetAsync(playerPath) as JObject;
                if (saved == null) return;

                if (saved["stats"] != null)
                {
                    PlayerStats stats = saved["stats"].ToObject<PlayerStats>();
                    uploadedKills = stats.Kills;
                    uploadedDeaths = stats.Deaths;
                    ShowStats(stats);
                }
                if (saved["risk"] != null)
                    ShowRisk(saved["risk"].ToObject<RiskResult>(), null);
            }
            catch (Exception ex) when (IsConnectionError(ex))
            {
                SyncText.Text = "Offline. Showing stats from this computer.";
            }
        }

        private async Task RefreshAsync()
        {
            if (isRefreshing) return;
            isRefreshing = true;
            try
            {
                PlayerStats stats = files.ReadStats();
                MatchHistoryList.ItemsSource = files.ReadLastMatches(5);

                // No local matches means the player is on another computer. Keep the saved stats.
                if (stats.Matches == 0) return;
                ShowStats(stats);

                if (stats.Kills == uploadedKills && stats.Deaths == uploadedDeaths) return;
                await App.Firebase.PutAsync(playerPath + "/stats", stats);
                uploadedKills = stats.Kills;
                uploadedDeaths = stats.Deaths;
                SyncText.Text = "Stats saved online.";
            }
            catch (Exception ex) when (IsConnectionError(ex) || ex is IOException)
            {
                SyncText.Text = "Could not save online. Trying again.";
            }
            finally
            {
                isRefreshing = false;
            }
        }

        private async void LaunchGameButton_Click(object sender, RoutedEventArgs e)
        {
            LaunchGameButton.IsEnabled = false;
            try
            {
                var session = new GameSession(AppDomain.CurrentDomain.BaseDirectory, user.Username, files);
                string telemetry = await session.PlayAsync();
                await CheckRiskAsync(telemetry);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Launch error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                LaunchGameButton.IsEnabled = true;
            }
        }

        private async Task CheckRiskAsync(string telemetry)
        {
            if (telemetry == null)
            {
                ShowRisk(null, "No game data");
                return;
            }

            RiskResult result;
            ShowRisk(null, "Checking...");
            try
            {
                result = await App.ModelApi.CheckSessionAsync(telemetry);
            }
            catch (Exception ex) when (IsConnectionError(ex))
            {
                ShowRisk(null, "Model API is offline");
                return;
            }

            if (result == null)
            {
                ShowRisk(null, "Match was too short");
                return;
            }

            ShowRisk(result, null);
            try
            {
                await App.Firebase.PutAsync(playerPath + "/risk", result);
            }
            catch (Exception ex) when (IsConnectionError(ex))
            {
                SyncText.Text = "The risk result could not be saved online.";
            }
        }

        private void ShowRisk(RiskResult risk, string message)
        {
            Brush color = StatusColors.For(risk == null ? null : risk.Status);
            RiskScoreText.Text = risk == null ? "--" : risk.Score.ToString("0.#") + "%";
            RiskStatusText.Text = risk == null ? message : risk.Status.ToUpperInvariant();
            RiskScoreText.Foreground = color;
            RiskStatusText.Foreground = color;
        }

        private void ShowStats(PlayerStats stats)
        {
            KillsText.Text = stats.Kills.ToString();
            DeathsText.Text = stats.Deaths.ToString();
            HeadshotsText.Text = stats.Headshots.ToString();
            KdText.Text = stats.Kd.ToString("0.00");
            HsText.Text = stats.HsRatio.ToString("0") + "%";
            FavWeaponText.Text = stats.FavWeapon ?? "-";

            SetBar(KdBar, stats.Kd, 3);
            SetBar(HsBar, stats.HsRatio, 50);
            SetBar(KillsBar, stats.Kills, 50);
            SetBar(DeathsBar, stats.Deaths, 50);
            SetBar(HeadshotsBar, stats.Headshots, 50);
        }

        private static void SetBar(Border bar, double value, double full)
        {
            bar.Width = Math.Min(value / full, 1) * BarWidth;
        }

        private static bool IsConnectionError(Exception ex)
        {
            return ex is FirebaseException || ex is HttpRequestException || ex is TaskCanceledException
                || ex is UriFormatException || ex is InvalidOperationException;
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            App.CurrentUser = null;
            new LoginWindow().Show();
            Close();
        }
    }
}
