using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;

namespace SENTRXAI_Dashboard
{
    public partial class MainWindow : Window
    {
        private Process ffmpegProcess;

        // المسار الأساسي بيبقى جنب الداشبورد تلقائياً
        private string baseFolder = AppDomain.CurrentDomain.BaseDirectory;

        public MainWindow()
        {
            InitializeComponent();
        }

        private async void LaunchGameButton_Click(object sender, RoutedEventArgs e)
        {
            StatusText.Text = "Status: Launching Game...";
            try
            {
                // المسارات بتتحسب تلقائياً من مكان الداشبورد
                string gameFolder = Path.Combine(baseFolder, "Game");
                string gamePath = Path.Combine(gameFolder, "bin_win32", "ac_client.exe");
                string dataFolder = Path.Combine(gameFolder, "data");
                string videosFolder = Path.Combine(dataFolder, "videos");
                string ffmpegPath = Path.Combine(baseFolder, "ffmpeg", "ffmpeg.exe");

                // شغل اللعبة
                ProcessStartInfo gameStart = new ProcessStartInfo
                {
                    FileName = gamePath,
                    WorkingDirectory = gameFolder
                };
                Process.Start(gameStart);

                StatusText.Text = "Status: Waiting for game to open...";
                await Task.Delay(5000);

                // عمل فولدر الفيديوهات لو مش موجود
                Directory.CreateDirectory(videosFolder);

                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string videoFileName = $"match_{timestamp}.mp4";
                string videoPath = Path.Combine(videosFolder, videoFileName);

                // كتابة video_info.txt
                File.WriteAllText(
                    Path.Combine(dataFolder, "video_info.txt"),
                    $"{videoFileName}\n{videoPath}"
                );

                // شغل FFmpeg
                ProcessStartInfo ffmpegStart = new ProcessStartInfo
                {
                    FileName = ffmpegPath,
                    Arguments = $"-y -f gdigrab -framerate 30 -i title=\"AssaultCube\" -vf scale=1920:1080 -c:v libx264 -preset ultrafast \"{videoPath}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                ffmpegProcess = Process.Start(ffmpegStart);

                StatusText.Text = "Status: Game Launched + Recording ✅";
            }
            catch (Exception ex)
            {
                StatusText.Text = "Status: Error ❌";
                MessageBox.Show(ex.Message, "Error");
            }
        }
    }
}