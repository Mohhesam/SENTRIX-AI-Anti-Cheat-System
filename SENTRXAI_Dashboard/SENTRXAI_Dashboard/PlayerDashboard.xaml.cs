using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Diagnostics;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using Newtonsoft.Json;

namespace SENTRXAI_Dashboard
{
    public class MatchEntry
    {
        public string Map { get; set; }
        public string Weapon { get; set; }
        public string Duration { get; set; }
        public string Date { get; set; }
        public string Status { get; set; }
    }

    public partial class PlayerDashboard : Window
    {
        private string baseFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Game", "data");
        private const string FirebaseUrl = "https://sentrix-ai-cd8b6-default-rtdb.firebaseio.com/";
        private DispatcherTimer refreshTimer;
        private int lastUploadedKills = -1;
        public PlayerDashboard()
        {
            InitializeComponent();
            LoadPlayerStats();

            refreshTimer = new DispatcherTimer();
            refreshTimer.Interval = TimeSpan.FromSeconds(2);
            refreshTimer.Tick += (s, e) => LoadPlayerStats();
            refreshTimer.Start();
        }

        private string[] SafeReadAllLines(string path)
        {
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var sr = new StreamReader(fs))
                {
                    var lines = new List<string>();
                    while (!sr.EndOfStream)
                        lines.Add(sr.ReadLine());
                    return lines.ToArray();
                }
            }
            catch
            {
                return new string[0];
            }
        }

        private async void UploadStatsToFirebase(string playerId, string playerName, int kills, int deaths, int headshots, string favWeapon, string accuracy)
        {
            try
            {
                var stats = new
                {
                    playerName = playerName,
                    kills = kills,
                    deaths = deaths,
                    kd = deaths > 0 ? Math.Round((double)kills / deaths, 2) : kills,
                    headshots = headshots,
                    hsRatio = kills > 0 ? Math.Round((double)headshots / kills * 100, 1) : 0,
                    favWeapon = favWeapon,
                    accuracy = accuracy,
                    lastUpdated = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                string json = JsonConvert.SerializeObject(stats);
                string url = FirebaseUrl + "players/" + App.CurrentUserName + "/stats.json";

                using (var http = new HttpClient())
                {
                    await http.PutAsync(url, new StringContent(json, Encoding.UTF8, "application/json"));
                }
            }
            catch { }
        }

        private void UpdateBars(int kills, int deaths, int headshots, double accuracy)
        {
            double maxWidth = 120;
            double kd = deaths > 0 ? (double)kills / deaths : kills;
            KdBar.Width = Math.Min(kd / 3.0, 1.0) * maxWidth;
            KillsBar.Width = Math.Min(kills / 50.0, 1.0) * maxWidth;
            DeathsBar.Width = Math.Min(deaths / 50.0, 1.0) * maxWidth;
            AccuracyBar.Width = (accuracy / 100.0) * maxWidth;
            double hs = kills > 0 ? (double)headshots / kills * 100 : 0;
            HsBar.Width = Math.Min(hs / 50.0, 1.0) * maxWidth;
        }

        private Process ffmpegProcess;

        private void LaunchGameButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // اكتب الـ username قبل ما تشغل اللعبة
                string userFile = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, "Game", "data", "current_user.txt");
                File.WriteAllText(userFile, App.CurrentUserName);
                // احفظ عدد الـ kills قبل الجلسة
                string eventsFilePath = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, "Game", "data", $"events_{App.CurrentUserName}.csv");

                int killsBeforeSession = 0;
                if (File.Exists(eventsFilePath))
                {
                    killsBeforeSession = File.ReadAllLines(eventsFilePath)
                        .Skip(1)
                        .Count(l => l.Split(',').Length > 3 &&
                               l.Split(',')[3].Trim().ToLower() == "kill");
                }
                // شغّل ffmpeg للتسجيل
                string ffmpegPath = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, "ffmpeg", "ffmpeg.exe");
                string videoFile = "";
                if (File.Exists(ffmpegPath))
                {
                    string videoFolder = Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory, "Game", "videos");

                    if (!Directory.Exists(videoFolder))
                        Directory.CreateDirectory(videoFolder);

                    string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                    videoFile = Path.Combine(videoFolder, $"match_{App.CurrentUserName}_{timestamp}.mp4");

                    ffmpegProcess = Process.Start(new ProcessStartInfo
                    {
                        FileName = ffmpegPath,
                        Arguments = $"-f gdigrab -framerate 30 -i desktop -vcodec libx264 -preset ultrafast \"{videoFile}\"",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardInput = true
                    });
                }

                // شغّل اللعبة
                string gamePath = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, "Game", "assaultcube_portable.bat");

                if (!File.Exists(gamePath))
                {
                    MessageBox.Show("Game not found:\n" + gamePath, "SENTRXAI",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = gamePath,
                    WorkingDirectory = Path.GetDirectoryName(gamePath),
                    UseShellExecute = true
                });

                // راقب الـ assaultcube.exe في background
                int capturedKillsBeforeSession = killsBeforeSession;
                string capturedVideoFile = videoFile;
                System.Threading.Tasks.Task.Run(async () =>
                {
                    // انتظر 3 ثواني عشان اللعبة تشتغل
                    await System.Threading.Tasks.Task.Delay(3000);

                    // دور على الـ process
                    System.Diagnostics.Process acProcess = null;
                    for (int i = 0; i < 30; i++)
                    {
                        var procs = System.Diagnostics.Process.GetProcessesByName("ac_client");
                        if (procs.Length > 0) { acProcess = procs[0]; break; }
                        await System.Threading.Tasks.Task.Delay(1000);
                    }

                    if (acProcess != null)
                    {
                        acProcess.WaitForExit();

                        // اللعبة قفلت — وقف الـ ffmpeg
                        // اللعبة قفلت — وقف الـ ffmpeg
                        if (ffmpegProcess != null && !ffmpegProcess.HasExited)
                        {
                            try
                            {
                                ffmpegProcess.StandardInput.WriteLine("q");
                                ffmpegProcess.WaitForExit(3000);
                                if (!ffmpegProcess.HasExited)
                                    ffmpegProcess.Kill();
                            }
                            catch { }
                        }

                        // قطع الفيديو عند الـ kills
                        await System.Threading.Tasks.Task.Delay(2000);
                        GenerateKillClips(capturedVideoFile, capturedKillsBeforeSession);
                    }
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Launch error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void LoadPlayerStats()
        {
            try
            {
                string username = App.CurrentUserName;
                if (string.IsNullOrEmpty(username)) return;

                PlayerNameText.Text = username;
                PlayerClassText.Text = "legit";

                // 1. جيب CSV وارفع على Firebase لو في جديد
                string eventsFile = Path.Combine(baseFolder, $"events_{username}.csv");
                if (!File.Exists(eventsFile))
                    eventsFile = Path.Combine(baseFolder, "events_unknown.csv");

                var eventsLines = SafeReadAllLines(eventsFile).Skip(1)
                    .Where(l => !string.IsNullOrWhiteSpace(l))
                    .Select(l => l.Split(','))
                    .Where(cols => cols.Length > 5 && cols[2].Trim() == "P001")
                    .ToList();

                int csvKills = eventsLines.Count(cols => cols[3].Trim().ToLower() == "kill");
                int csvDeaths = eventsLines.Count(cols => cols[3].Trim().ToLower() == "death");
                int csvHeadshots = eventsLines.Count(cols => cols[3].Trim().ToLower() == "headshot");

                if (lastUploadedKills == -1) lastUploadedKills = csvKills;

                if (csvKills != lastUploadedKills)
                {
                    lastUploadedKills = csvKills;

                    var favWeapon = eventsLines
                        .Where(cols => cols[3].Trim().ToLower() == "kill")
                        .GroupBy(cols => cols[5].Trim())
                        .OrderByDescending(g => g.Count())
                        .FirstOrDefault()?.Key ?? "-";

                    string telemetryFile = Path.Combine(baseFolder, "telemetry.csv");
                    var telemetryLines = SafeReadAllLines(telemetryFile).Skip(1)
                        .Where(l => !string.IsNullOrWhiteSpace(l))
                        .Select(l => l.Split(','))
                        .Where(cols => cols.Length > 5)
                        .ToList();

                    int shotsFired = telemetryLines.Count;
                    int shotsHit = telemetryLines.Count(cols => double.TryParse(cols[5], out double v) && v > 0);
                    double accuracyVal = shotsFired > 0 ? (double)shotsHit / shotsFired * 100 : 0;
                    string accuracy = accuracyVal.ToString("0") + "%";

                    UploadStatsToFirebase(username, username, csvKills, csvDeaths, csvHeadshots, favWeapon, accuracy);
                }

                // 2. جيب الداتا من Firebase للعرض
                string url = FirebaseUrl + "players/" + username + "/stats.json";
                using (var http = new HttpClient())
                {
                    var response = await http.GetAsync(url);
                    string json = await response.Content.ReadAsStringAsync();

                    if (json != "null" && response.IsSuccessStatusCode)
                    {
                        dynamic data = JsonConvert.DeserializeObject(json);

                        int kills = (int)(data.kills ?? 0);
                        int deaths = (int)(data.deaths ?? 0);
                        int headshots = (int)(data.headshots ?? 0);
                        string favWeapon = (string)(data.favWeapon ?? "-");
                        string accuracy = (string)(data.accuracy ?? "0%");

                        KillsText.Text = kills.ToString();
                        DeathsText.Text = deaths.ToString();
                        KdText.Text = (deaths > 0 ? (double)kills / deaths : kills).ToString("0.00");
                        HsText.Text = (kills > 0 ? (double)headshots / kills * 100 : 0).ToString("0") + "%";
                        FavWeaponText.Text = favWeapon;
                        AccuracyText.Text = accuracy;

                        double accuracyVal = double.TryParse(accuracy.Replace("%", ""), out double av) ? av : 0;
                        UpdateBars(kills, deaths, headshots, accuracyVal);
                    }
                    else
                    {
                        KillsText.Text = "0";
                        DeathsText.Text = "0";
                        KdText.Text = "0.00";
                        HsText.Text = "0%";
                        FavWeaponText.Text = "-";
                        AccuracyText.Text = "0%";
                        UpdateBars(0, 0, 0, 0);
                    }
                }

                // 3. Match History
                string playersFile = Path.Combine(baseFolder, "players.csv");
                var playerLine = SafeReadAllLines(playersFile).Skip(1).FirstOrDefault();
                if (playerLine != null)
                {
                    string playerId = playerLine.Split(',')[0].Trim().Trim('"');
                    LoadMatchHistory(playerId);
                }

                RiskScoreText.Text = "12%";
                RiskStatusText.Text = "Clean";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Stats load error: " + ex.Message);
            }
        }

        private void LoadMatchHistory(string playerId)
        {
            try
            {
                string matchesFile = Path.Combine(baseFolder, $"matches_{App.CurrentUserName}.csv");
                if (!File.Exists(matchesFile))
                    matchesFile = Path.Combine(baseFolder, "matches_unknown.csv");

                string eventsFile = Path.Combine(baseFolder, $"events_{App.CurrentUserName}.csv");
                if (!File.Exists(eventsFile))
                    eventsFile = Path.Combine(baseFolder, "events_unknown.csv");

                var allEvents = SafeReadAllLines(eventsFile).Skip(1)
                    .Where(l => !string.IsNullOrWhiteSpace(l))
                    .Select(l => l.Split(','))
                    .Where(cols => cols.Length > 5)
                    .ToList();

                var allMatches = SafeReadAllLines(matchesFile).Skip(1)
                    .Where(l => !string.IsNullOrWhiteSpace(l))
                    .Select(l => l.Split(','))
                    .Where(cols => cols.Length > 7 && cols[1].Trim() == playerId)
                    .ToList();

                var matches = allMatches
                    .Skip(Math.Max(0, allMatches.Count - 5))
                    .Reverse()
                    .Select(cols =>
                    {
                        string matchId = cols[0].Trim();
                        var weapon = allEvents
                            .Where(e => e[1].Trim() == matchId && e[3].Trim().ToLower() == "kill")
                            .GroupBy(e => e[5].Trim())
                            .OrderByDescending(g => g.Count())
                            .FirstOrDefault()?.Key ?? cols[7].Trim();
                        double dur = double.TryParse(cols[8].Trim(), out double d) ? d : 0;
                        return new MatchEntry
                        {
                            Map = cols[6].Trim(),
                            Weapon = weapon,
                            Duration = TimeSpan.FromSeconds(dur).ToString(@"mm\:ss"),
                            Date = cols.Length > 11 ? cols[11].Trim() : "-",
                            Status = "COMPLETED"
                        };
                    })
                    .ToList();

                MatchHistoryList.ItemsSource = matches;
            }
            catch { }
        }
        private void GenerateKillClips(string videoFile, int killsBeforeSession)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"GenerateKillClips called: {videoFile}");
                System.Diagnostics.Debug.WriteLine($"Video exists: {File.Exists(videoFile)}");

                if (string.IsNullOrEmpty(videoFile) || !File.Exists(videoFile)) return;

                string ffmpegPath = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, "ffmpeg", "ffmpeg.exe");

                string eventsFile = Path.Combine(baseFolder, $"events_{App.CurrentUserName}.csv");
                if (!File.Exists(eventsFile)) return;

                var kills = SafeReadAllLines(eventsFile).Skip(1)

                    .Where(l => !string.IsNullOrWhiteSpace(l))
                    .Select(l => l.Split(','))
                    .Where(cols => cols.Length > 4 && cols[3].Trim().ToLower() == "kill")
                    .Skip(killsBeforeSession)
                    .ToList();

                System.Diagnostics.Debug.WriteLine($"Kills count: {kills.Count}");

                if (kills.Count == 0) return;

                string clipsFolder = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, "Game", "clips");
                if (!Directory.Exists(clipsFolder))
                    Directory.CreateDirectory(clipsFolder);

                string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                int clipNumber = 1;

                foreach (var kill in kills)
                {
                    if (!double.TryParse(kill[4].Trim(), out double killTime)) continue;

                    double startTime = Math.Max(0, killTime - 5);
                    string matchId = kill[1].Trim();
                    string clipFile = Path.Combine(clipsFolder,
                        $"kill_{App.CurrentUserName}_{matchId}_{clipNumber:D3}.mp4");

                    Process.Start(new ProcessStartInfo
                    {
                        FileName = ffmpegPath,
                        Arguments = $"-i \"{videoFile}\" -ss {startTime} -t 10 -c copy \"{clipFile}\"",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    });

                    clipNumber++;
                }
            }
            catch { }
        }
        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            refreshTimer.Stop();
            new LoginWindow().Show();
            Close();
        }
    }
}