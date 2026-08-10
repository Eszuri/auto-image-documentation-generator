using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace AutoDocxGenerator.Services
{
    public interface IContextMenuService
    {
        bool IsRegistered();
        bool RegisterContextMenu();
        bool UnregisterContextMenu();
    }

    public class ContextMenuService : IContextMenuService
    {
        private static readonly string[] SupportedExtensions = { ".png", ".jpg", ".jpeg", ".bmp", ".webp", ".gif" };
        private const string KeyName = "DokumentasiGambarAutoGenerator";
        private const string MenuTitle = "📄 Buat Dokumentasi DOCX";

        public bool IsRegistered()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey($@"Software\Classes\SystemFileAssociations\.png\shell\{KeyName}");
                return key != null;
            }
            catch
            {
                return false;
            }
        }

        public bool RegisterContextMenu()
        {
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule?.FileName 
                    ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AutoDocxGenerator.exe");

                string commandString = $"\"{exePath}\" --silent \"%1\"";

                foreach (var ext in SupportedExtensions)
                {
                    string subKeyPath = $@"Software\Classes\SystemFileAssociations\{ext}\shell\{KeyName}";
                    using var shellKey = Registry.CurrentUser.CreateSubKey(subKeyPath);
                    if (shellKey != null)
                    {
                        shellKey.SetValue("", MenuTitle);
                        shellKey.SetValue("Icon", $"\"{exePath}\"");
                        shellKey.SetValue("MultiSelectModel", "Player");

                        using var commandKey = shellKey.CreateSubKey("command");
                        commandKey?.SetValue("", commandString);
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to register context menu: {ex.Message}");
                return false;
            }
        }

        public bool UnregisterContextMenu()
        {
            try
            {
                foreach (var ext in SupportedExtensions)
                {
                    string subKeyPath = $@"Software\Classes\SystemFileAssociations\{ext}\shell\{KeyName}";
                    try
                    {
                        Registry.CurrentUser.DeleteSubKeyTree(subKeyPath, false);
                    }
                    catch
                    {
                        // Ignore if key doesn't exist
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to unregister context menu: {ex.Message}");
                return false;
            }
        }
    }
}
