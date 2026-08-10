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
    public partial class App : Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            if (e.Args.Length > 0)
            {
                var contextMenuService = new ContextMenuService();

                if (e.Args.Contains("--register-context-menu", StringComparer.OrdinalIgnoreCase))
                {
                    ShutdownMode = ShutdownMode.OnExplicitShutdown;
                    bool success = contextMenuService.RegisterContextMenu();
                    MessageBox.Show(success 
                        ? "Berhasil mendaftarkan menu klik-kanan 'Buat Dokumentasi DOCX'!" 
                        : "Gagal mendaftarkan menu klik-kanan.", "Status Context Menu", MessageBoxButton.OK, success ? MessageBoxImage.Information : MessageBoxImage.Error);
                    Shutdown();
                    return;
                }

                if (e.Args.Contains("--unregister-context-menu", StringComparer.OrdinalIgnoreCase))
                {
                    ShutdownMode = ShutdownMode.OnExplicitShutdown;
                    bool success = contextMenuService.UnregisterContextMenu();
                    MessageBox.Show(success 
                        ? "Berhasil menghapus menu klik-kanan dari Windows Explorer." 
                        : "Gagal menghapus menu klik-kanan.", "Status Context Menu", MessageBoxButton.OK, MessageBoxImage.Information);
                    Shutdown();
                    return;
                }

                // Background process mode for images
                ShutdownMode = ShutdownMode.OnExplicitShutdown;

                try
                {
                    var filePaths = await SingleInstanceService.TryHandleCommandLineAsync(e.Args);

                    if (filePaths == null || filePaths.Count == 0)
                    {
                        MessageBox.Show("Tidak ada file gambar valid yang dipilih untuk diproses.", "Peringatan", MessageBoxButton.OK, MessageBoxImage.Warning);
                        Shutdown();
                        return;
                    }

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
                        MessageBox.Show("Gagal membaca file gambar yang dipilih.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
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

                    await docxService.GenerateDocxAsync(
                        imageItems,
                        outputPath,
                        userSettings.ImageWidthValue,
                        userSettings.UseInches,
                        layoutMode,
                        marginMode,
                        null,
                        CancellationToken.None);

                    MessageBox.Show(
                        $"✨ Dokumen Word (.docx) berhasil dibuat di latar belakang!\n\n📂 Lokasi: {outputPath}\n🖼 Total Gambar: {imageItems.Count}",
                        "Sukses — Dokumentasi Gambar Auto Generator",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Gagal membuat dokumen Word secara otomatis:\n{ex.Message}",
                        "Error Background Process",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
                finally
                {
                    Shutdown();
                }
            }
        }
    }
}
