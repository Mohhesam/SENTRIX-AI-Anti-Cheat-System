using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SENTRXAI_Dashboard.Services
{
    /// <summary>Runs one game session: starts the game, records it and cuts the kill clips.</summary>
    public class GameSession
    {
        private const string GameProcessName = "ac_client";

        private readonly string gameFolder;
        private readonly string ffmpegPath;
        private readonly string username;
        private readonly GameFiles files;

        public GameSession(string baseFolder, string username, GameFiles files)
        {
            gameFolder = Path.Combine(baseFolder, "Game");
            ffmpegPath = Path.Combine(baseFolder, "ffmpeg", "ffmpeg.exe");
            this.username = username;
            this.files = files;
        }

        /// <summary>Returns the telemetry of this session, or null if there was none.</summary>
        public async Task<string> PlayAsync()
        {
            string launcher = Path.Combine(gameFolder, "assaultcube_portable.bat");
            if (!File.Exists(launcher))
                throw new FileNotFoundException("Game not found:\n" + launcher);

            // The game reads this file to know whose stats it is writing.
            string dataFolder = Path.Combine(gameFolder, "data");
            Directory.CreateDirectory(dataFolder);
            File.WriteAllText(Path.Combine(dataFolder, "current_user.txt"), username);

            int killsBefore = files.ReadKills().Count;
            SessionTelemetry telemetry = SessionTelemetry.Begin(files.TelemetryPath);

            string videoPath;
            Process recorder = StartRecording(out videoPath);
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = launcher,
                    WorkingDirectory = gameFolder,
                    UseShellExecute = true
                });

                await WaitForGameToCloseAsync();
            }
            finally
            {
                await Task.Run(() => StopRecording(recorder));
            }

            if (recorder != null)
                CutKillClips(videoPath, files.ReadKills().Skip(killsBefore));

            return telemetry.ReadNewRows();
        }

        private static async Task WaitForGameToCloseAsync()
        {
            for (int second = 0; second < 30; second++)
            {
                await Task.Delay(1000);
                Process game = Process.GetProcessesByName(GameProcessName).FirstOrDefault();
                if (game == null) continue;

                await Task.Run(() => game.WaitForExit());
                return;
            }

            throw new TimeoutException("The game did not start.");
        }

        private Process StartRecording(out string videoPath)
        {
            videoPath = null;
            if (!File.Exists(ffmpegPath)) return null;

            string folder = Path.Combine(gameFolder, "videos");
            Directory.CreateDirectory(folder);
            string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
            videoPath = Path.Combine(folder, "match_" + username + "_" + stamp + ".mp4");

            return Process.Start(new ProcessStartInfo
            {
                FileName = ffmpegPath,
                Arguments = "-f gdigrab -framerate 30 -i desktop -vcodec libx264 -preset ultrafast \"" + videoPath + "\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true
            });
        }

        private static void StopRecording(Process recorder)
        {
            if (recorder == null || recorder.HasExited) return;

            // "q" lets ffmpeg finish the file properly. Killing it can break the video.
            recorder.StandardInput.WriteLine("q");
            if (!recorder.WaitForExit(10000)) recorder.Kill();
        }

        private void CutKillClips(string videoPath, IEnumerable<KillEvent> kills)
        {
            if (!File.Exists(videoPath)) return;

            string folder = Path.Combine(gameFolder, "clips");
            Directory.CreateDirectory(folder);

            int number = 1;
            foreach (KillEvent kill in kills)
            {
                string start = Math.Max(0, kill.TimeSeconds - 5).ToString("0.##", CultureInfo.InvariantCulture);
                string clip = Path.Combine(folder,
                    "kill_" + username + "_" + kill.MatchId + "_" + number.ToString("D3") + ".mp4");

                Process.Start(new ProcessStartInfo
                {
                    FileName = ffmpegPath,
                    Arguments = "-n -ss " + start + " -i \"" + videoPath + "\" -t 10 -c copy \"" + clip + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                number++;
            }
        }
    }
}
