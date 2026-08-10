using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using AutoDocxGenerator.Models;
using AutoDocxGenerator.Services;

namespace AutoDocxGenerator
{
    public partial class App : System.Windows.Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            DispatcherUnhandledException += (s, args) =>
            {
                // Prevent app force close / crash on transient WPF UI exceptions
                args.Handled = true;
            };

            if (e.Args.Length > 0)
            {
                // Silent Background Mode with System Tray Icon ONLY (No window shown)
                ShutdownMode = ShutdownMode.OnExplicitShutdown;
                var contextMenuService = new ContextMenuService();

                if (e.Args.Contains("--register-context-menu", StringComparer.OrdinalIgnoreCase))
                {
                    bool success = contextMenuService.RegisterContextMenu();
                    using var tray = new TrayNotificationService();
                    if (success)
                    {
                        await tray.ShowCompletionNotificationAsync(string.Empty, 0);
                    }
                    else
                    {
                        await tray.ShowErrorNotificationAsync("Gagal mendaftarkan menu klik-kanan.");
                    }
                    Shutdown();
                    return;
                }

                if (e.Args.Contains("--unregister-context-menu", StringComparer.OrdinalIgnoreCase))
                {
                    bool success = contextMenuService.UnregisterContextMenu();
                    using var tray = new TrayNotificationService();
                    await tray.ShowCompletionNotificationAsync(string.Empty, 0);
                    Shutdown();
                    return;
                }

                using var trayService = new TrayNotificationService();

                try
                {
                    var filePaths = await SingleInstanceService.TryHandleCommandLineAsync(e.Args);

                    if (filePaths == null || filePaths.Count == 0)
                    {
                        await trayService.ShowErrorNotificationAsync("Tidak ada file gambar valid yang dipilih.");
                        Shutdown();
                        return;
                    }

                    trayService.ShowStartNotification(filePaths.Count);

                    // Load default app settings
                    var settingsService = new SettingsService();
                    var userSettings = settingsService.LoadSettings();

                    // Convert file paths to ImageItems
                    var imageItems = new List<ImageItem>();
                    foreach (var path in filePaths)
                    {
                        try
                        {
                            imageItems.Add(ImageItem.CreateFromFile(path));
                        }
                        catch
                        {
                            // Skip invalid files
                        }
                    }

                    if (imageItems.Count == 0)
                    {
                        await trayService.ShowErrorNotificationAsync("Gagal membaca file gambar yang dipilih.");
                        Shutdown();
                        return;
                    }

                    // Save location is the SAME DIRECTORY as the source image file(s)
                    string firstImageDir = Path.GetDirectoryName(filePaths[0]) ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                    string outputFilename = $"Dokumentasi_Gambar_{DateTime.Now:yyyyMMdd_HHmmss}.docx";
                    string outputPath = Path.Combine(firstImageDir, outputFilename);

                    var docxService = new DocxGeneratorService();
                    var layoutMode = (LayoutMode)Math.Clamp(userSettings.SelectedLayoutIndex, 0, 2);
                    var marginMode = (MarginMode)Math.Clamp(userSettings.SelectedMarginIndex, 0, 4);
                    var dimensionMode = (DimensionMode)Math.Clamp(userSettings.SelectedDimensionModeIndex, 0, 1);

                    var progressHandler = new Progress<int>(v => trayService.UpdateProgress(v));

                    await docxService.GenerateDocxAsync(
                        imageItems,
                        outputPath,
                        userSettings.ImageDimensionValue,
                        dimensionMode,
                        userSettings.UseInches,
                        layoutMode,
                        marginMode,
                        progressHandler,
                        CancellationToken.None);

                    await trayService.ShowCompletionNotificationAsync(outputPath, imageItems.Count);
                }
                catch (Exception ex)
                {
                    await trayService.ShowErrorNotificationAsync($"Terjadi kesalahan: {ex.Message}");
                }
                finally
                {
                    Shutdown();
                }
            }
            else
            {
                // Normal execution (GUI Window Mode)
                ShutdownMode = ShutdownMode.OnMainWindowClose;
                MainWindow = new MainWindow();
                MainWindow.Show();
            }
        }
    }
}
