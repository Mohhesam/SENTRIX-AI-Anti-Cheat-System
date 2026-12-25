using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Newtonsoft.Json.Linq;
using SENTRXAI_Dashboard.Services;

namespace SENTRXAI_Dashboard
{
    public class PlayerRow
    {
        public string Player { get; set; }
        public string Initials { get; set; }
        public string Status { get; set; }
        public double Risk { get; set; }
        public string RiskText { get; set; }
        public bool NeedsReview { get; set; }
        public string StatsText { get; set; }
        public int Matches { get; set; }
        public double Kd { get; set; }
        public Brush StatusColor { get { return StatusColors.For(Status); } }
    }

    public partial class AdminDashboard : Window
    {
        private List<PlayerRow> players = new List<PlayerRow>();

        public AdminDashboard()
        {
            InitializeComponent();
            Loaded += async (s, e) => await LoadPlayersAsync();
        }

        private async Task LoadPlayersAsync()
        {
            MessageText.Text = "Loading players...";
            try
            {
                JObject data = await App.Firebase.GetAsync("players") as JObject;
                players = data == null
                    ? new List<PlayerRow>()
                    : data.Properties().Select(p => ToRow(p.Value)).ToList();
                ShowTotals();
                ApplyFilter();
            }
            catch (Exception ex) when (ex is FirebaseException || ex is HttpRequestException || ex is TaskCanceledException)
            {
                MessageText.Text = "Could not load players. " + ex.Message;
            }
        }

        private static PlayerRow ToRow(JToken player)
        {
            PlayerStats stats = player["stats"] == null ? new PlayerStats() : player["stats"].ToObject<PlayerStats>();
            RiskResult risk = player["risk"] == null ? null : player["risk"].ToObject<RiskResult>();
            bool needsReview = (bool?)player["needsReview"] == true;
            string name = string.IsNullOrEmpty(stats.PlayerName) ? "Unknown" : stats.PlayerName;

            return new PlayerRow
            {
                Player = name,
                Initials = name.Substring(0, Math.Min(2, name.Length)).ToUpperInvariant(),
                Status = risk == null ? "not checked" : risk.Status,
                Risk = risk == null ? 0 : risk.Score,
                RiskText = needsReview ? "Needs review"
                    : risk == null ? "No risk result yet"
                    : "Risk " + risk.Score.ToString("0.#") + "%",
                NeedsReview = needsReview,
                StatsText = stats.Kills + " kills, " + stats.Deaths + " deaths, K/D " + stats.Kd.ToString("0.00"),
                Matches = stats.Matches,
                Kd = stats.Kd
            };
        }

        private void ShowTotals()
        {
            TotalPlayersText.Text = players.Count.ToString();
            TotalMatchesText.Text = players.Sum(p => p.Matches).ToString();
            SuspiciousText.Text = players.Count(p => p.Status == "suspicious").ToString();
            CleanText.Text = players.Count(p => p.Status == "clean").ToString();
            AverageKdText.Text = players.Count == 0 ? "--" : players.Average(p => p.Kd).ToString("0.00");
        }

        private void ApplyFilter()
        {
            // The controls raise events while the window is still loading.
            if (PlayerList == null || MessageText == null) return;

            string search = SearchBox.Text.Trim();
            var item = StatusFilter.SelectedItem as ComboBoxItem;
            string status = item == null ? "all" : (string)item.Tag;

            List<PlayerRow> rows = players
                .Where(p => p.Player.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                .Where(p => status == "all" || (status == "needs review" ? p.NeedsReview : p.Status == status))
                .OrderByDescending(p => p.NeedsReview)
                .ThenByDescending(p => p.Risk)
                .ToList();

            PlayerList.ItemsSource = rows;
            MessageText.Text = rows.Count == 0 ? "No players to show." : "";
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilter();
        }

        private void StatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilter();
        }

        private async void Refresh_Click(object sender, RoutedEventArgs e)
        {
            await LoadPlayersAsync();
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            App.CurrentUser = null;
            new LoginWindow().Show();
            Close();
        }
    }
}
