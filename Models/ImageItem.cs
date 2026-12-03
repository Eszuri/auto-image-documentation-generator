using System;
using System.IO;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AutoDocxGenerator.Models
{
    public partial class ImageItem : ObservableObject
    {
        public static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".bmp", ".webp", ".gif"
        };

        public const string FileFilter = "File Gambar (*.jpg;*.jpeg;*.png;*.bmp;*.webp;*.gif)|*.jpg;*.jpeg;*.png;*.bmp;*.webp;*.gif|Semua File (*.*)|*.*";

        [ObservableProperty]
        private string _filePath = string.Empty;

        [ObservableProperty]
        private string _fileName = string.Empty;

        [ObservableProperty]
        private string _fileSizeText = string.Empty;

        [ObservableProperty]
        private int _originalWidth;

        [ObservableProperty]
        private int _originalHeight;

        [ObservableProperty]
        private BitmapImage? _thumbnail;

        [ObservableProperty]
        private bool _isSelected;

        public DateTime FileTime { get; private set; }

        public static ImageItem CreateFromFile(string path)
        {
            var fi = new FileInfo(path);
            var item = new ImageItem
            {
                FilePath = path,
                FileName = fi.Name,
                FileSizeText = FormatFileSize(fi.Length),
                FileTime = fi.LastWriteTime
            };

            item.LoadThumbnailAndMetadata();
            return item;
        }

        private void LoadThumbnailAndMetadata()
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(FilePath, UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                // Decode at optimal resolution for crisp UI preview even at large zoom (1-2 columns)
                bitmap.DecodePixelWidth = 450; 
                bitmap.EndInit();
                bitmap.Freeze(); // Make cross-thread accessible

                Thumbnail = bitmap;

                // Read full dimension without decoding full image data
                using var stream = File.OpenRead(FilePath);
                var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
                if (decoder.Frames.Count > 0)
                {
                    OriginalWidth = decoder.Frames[0].PixelWidth;
                    OriginalHeight = decoder.Frames[0].PixelHeight;
                }
            }
            catch (Exception)
            {
                // Fallback if decoder error
                OriginalWidth = 800;
                OriginalHeight = 600;
            }
        }

        private static string FormatFileSize(long bytes)
        {
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
            return $"{bytes / (1024.0 * 1024.0):F1} MB";
        }
    }
}
