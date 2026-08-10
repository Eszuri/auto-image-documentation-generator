using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AutoDocxGenerator.Services
{
    public class TrayNotificationService : IDisposable
    {
        private readonly NotifyIcon _notifyIcon;
        private string? _lastOutputPath;

        public TrayNotificationService()
        {
            _notifyIcon = new NotifyIcon
            {
                Text = "Dokumentasi Gambar Auto Generator",
                Visible = true
            };

            LoadIcon();

            _notifyIcon.BalloonTipClicked += OnBalloonTipClicked;
        }

        private void LoadIcon()
        {
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule?.FileName 
                    ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AutoDocxGenerator.exe");

                string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app_icon.ico");

                if (File.Exists(icoPath))
                {
                    _notifyIcon.Icon = new Icon(icoPath);
                }
                else if (File.Exists(exePath))
                {
                    _notifyIcon.Icon = Icon.ExtractAssociatedIcon(exePath) ?? SystemIcons.Application;
                }
                else
                {
                    _notifyIcon.Icon = SystemIcons.Application;
                }
            }
            catch
            {
                _notifyIcon.Icon = SystemIcons.Application;
            }
        }

        public void ShowStartNotification(int totalImages)
        {
            _notifyIcon.Text = $"Dokumentasi Gambar (0% - {totalImages} file)";
            _notifyIcon.ShowBalloonTip(
                3000,
                "📄 Memproses Dokumentasi DOCX",
                $"Sedang mengolah {totalImages} gambar di latar belakang...",
                ToolTipIcon.Info);
        }

        public void UpdateProgress(int percentage)
        {
            _notifyIcon.Text = $"Dokumentasi Gambar ({percentage}%)";
        }

        public async Task ShowCompletionNotificationAsync(string outputPath, int totalImages)
        {
            _lastOutputPath = outputPath;
            _notifyIcon.Text = "Dokumentasi DOCX Selesai ✨";
            
            _notifyIcon.ShowBalloonTip(
                5000,
                "✨ Dokumen Word Berhasil Dibuat!",
                $"Telah menyimpan {totalImages} gambar ke:\n{Path.GetFileName(outputPath)}\n\nKlik di sini untuk membuka folder.",
                ToolTipIcon.Info);

            // Give user time to see balloon or click notification before exiting background process
            await Task.Delay(4500);
        }

        public async Task ShowErrorNotificationAsync(string errorMessage)
        {
            _notifyIcon.ShowBalloonTip(
                5000,
                "❌ Gagal Membuat Dokumen Word",
                errorMessage,
                ToolTipIcon.Error);

            await Task.Delay(3500);
        }

        private void OnBalloonTipClicked(object? sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(_lastOutputPath) && File.Exists(_lastOutputPath))
            {
                try
                {
                    Process.Start("explorer.exe", $"/select,\"{_lastOutputPath}\"");
                }
                catch
                {
                    // Ignore explorer open errors
                }
            }
        }

        public void Dispose()
        {
            _notifyIcon.BalloonTipClicked -= OnBalloonTipClicked;
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
        }
    }
}
