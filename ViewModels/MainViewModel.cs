using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using AutoDocxGenerator.Models;
using AutoDocxGenerator.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using MessageBox = System.Windows.MessageBox;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;
using OpenFolderDialog = Microsoft.Win32.OpenFolderDialog;

namespace AutoDocxGenerator.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly IDocxGeneratorService _docxService;
        private readonly ISettingsService _settingsService;
        private readonly IContextMenuService _contextMenuService;
        private CancellationTokenSource? _cts;
        private bool _isInitializing = true;

        public ObservableCollection<ImageItem> ImageList { get; } = new();

        [ObservableProperty]
        private ImageItem? _selectedImage;

        [ObservableProperty]
        private int _selectedDimensionModeIndex = 0; // 0 = BasedOnWidth, 1 = BasedOnHeight

        [ObservableProperty]
        private string _dimensionLabelText = "📏 Lebar Gambar (Width):";

        [ObservableProperty]
        private double _imageDimensionValue = 15.0;

        public double ImageWidthValue { get => ImageDimensionValue; set => ImageDimensionValue = value; }

        [ObservableProperty]
        private int _selectedUnitIndex = 0; // 0 = cm, 1 = inch (")

        [ObservableProperty]
        private double _sliderMinimum = 0.5;

        [ObservableProperty]
        private double _sliderMaximum = 20.0;

        [ObservableProperty]
        private double _sliderTickFrequency = 0.5;

        [ObservableProperty]
        private string _imageDimensionDisplayText = "15.0 cm";

        public string ImageWidthDisplayText { get => ImageDimensionDisplayText; set => ImageDimensionDisplayText = value; }

        [ObservableProperty]
        private int _selectedLayoutIndex = 0; // 0 = Left-to-right wrap, 1 = 1/row centered, 2 = 1/page break

        [ObservableProperty]
        private int _selectedMarginIndex = 0; // 0 = Standard (2.54 cm), 1 = Narrow (1.27 cm)

        [ObservableProperty]
        private string _outputPath = string.Empty;

        [ObservableProperty]
        private bool _isProcessing;

        [ObservableProperty]
        private int _progressValue;

        [ObservableProperty]
        private string _statusText = "Siap memasukkan file gambar.";

        [ObservableProperty]
        private bool _isContextMenuRegistered;

        [ObservableProperty]
        private string _contextMenuButtonText = "📌 Aktifkan Context Menu Windows Explorer";

        [ObservableProperty]
        private bool _isPreviewModalOpen;

        [ObservableProperty]
        private ImageItem? _previewModalImage;

        [ObservableProperty]
        private System.Windows.Media.Imaging.BitmapImage? _fullImageSource;

        [ObservableProperty]
        private string _previewModalTitle = string.Empty;

        [ObservableProperty]
        private string _previewModalInfo = string.Empty;

        [ObservableProperty]
        private bool _isShortcutsHelpOpen;

        [ObservableProperty]
        private bool _canUndo;

        [ObservableProperty]
        private bool _canRedo;

        [ObservableProperty]
        private int _previewColumns = 4;

        [ObservableProperty]
        private double _gridCardHeight = 190;

        [ObservableProperty]
        private string _previewColumnsDisplayText = "🔍 4 gambar / baris (Ctrl + Scroll)";

        private readonly Stack<List<ImageItem>> _undoStack = new();
        private readonly Stack<List<ImageItem>> _redoStack = new();

        public MainViewModel(IDocxGeneratorService docxService, ISettingsService settingsService, IContextMenuService contextMenuService)
        {
            _docxService = docxService;
            _settingsService = settingsService;
            _contextMenuService = contextMenuService;

            IsContextMenuRegistered = _contextMenuService.IsRegistered();
            UpdateContextMenuButtonText();

            LoadUserSettings();
        }

        public MainViewModel() : this(new DocxGeneratorService(), new SettingsService(), new ContextMenuService())
        {
        }

        private void LoadUserSettings()
        {
            try
            {
                var settings = _settingsService.LoadSettings();
                SelectedDimensionModeIndex = Math.Clamp(settings.SelectedDimensionModeIndex, 0, 1);
                UpdateDimensionLabelText();

                SelectedUnitIndex = settings.UseInches ? 1 : 0;
                ImageDimensionValue = settings.ImageDimensionValue > 0 ? settings.ImageDimensionValue : (SelectedUnitIndex == 1 ? 5.91 : 15.0);
                
                UpdateSliderLimitsAndText();

                SelectedLayoutIndex = Math.Clamp(settings.SelectedLayoutIndex, 0, 2);
                SelectedMarginIndex = Math.Clamp(settings.SelectedMarginIndex, 0, 4);

                PreviewColumns = settings.PreviewColumns >= 1 && settings.PreviewColumns <= 6 ? settings.PreviewColumns : 4;
                PreviewColumnsDisplayText = $"🔍 {PreviewColumns} gambar / baris (Ctrl + Scroll)";
                UpdateCardHeight(PreviewColumns);

                if (!string.IsNullOrWhiteSpace(settings.OutputPath))
                {
                    OutputPath = settings.OutputPath;
                }
                else
                {
                    OutputPath = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                        "Dokumentasi_Gambar.docx");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to load user settings: {ex.Message}");
            }
            finally
            {
                _isInitializing = false;
            }
        }

        private void PersistSettings()
        {
            if (_isInitializing) return;

            try
            {
                var settings = new UserSettings
                {
                    ImageDimensionValue = ImageDimensionValue,
                    SelectedDimensionModeIndex = SelectedDimensionModeIndex,
                    UseInches = SelectedUnitIndex == 1,
                    SelectedLayoutIndex = SelectedLayoutIndex,
                    SelectedMarginIndex = SelectedMarginIndex,
                    OutputPath = OutputPath,
                    PreviewColumns = PreviewColumns
                };

                _settingsService.SaveSettings(settings);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to save settings: {ex.Message}");
            }
        }

        partial void OnSelectedDimensionModeIndexChanged(int value)
        {
            UpdateDimensionLabelText();
            PersistSettings();
        }

        private void UpdateDimensionLabelText()
        {
            DimensionLabelText = SelectedDimensionModeIndex == 1 
                ? "📐 Tinggi Gambar:" 
                : "📏 Lebar Gambar:";
        }

        partial void OnSelectedUnitIndexChanged(int oldValue, int newValue)
        {
            if (_isInitializing || oldValue == newValue) return;

            if (newValue == 1) // Switched to Inch
            {
                ImageDimensionValue = Math.Round(ImageDimensionValue / 2.54, 2);
            }
            else // Switched to Cm
            {
                ImageDimensionValue = Math.Round(ImageDimensionValue * 2.54, 1);
            }

            UpdateSliderLimitsAndText();
            PersistSettings();
        }

        partial void OnImageDimensionValueChanged(double value)
        {
            UpdateDisplayText();
            PersistSettings();
        }

        partial void OnSelectedLayoutIndexChanged(int value) => PersistSettings();
        partial void OnSelectedMarginIndexChanged(int value) => PersistSettings();
        partial void OnOutputPathChanged(string value) => PersistSettings();

        partial void OnPreviewColumnsChanged(int value)
        {
            PreviewColumnsDisplayText = $"🔍 {value} gambar / baris (Ctrl + Scroll)";
            UpdateCardHeight(value);
            PersistSettings();
        }

        private void UpdateCardHeight(int cols)
        {
            GridCardHeight = cols switch
            {
                1 => 420.0,
                2 => 300.0,
                3 => 240.0,
                4 => 190.0,
                5 => 165.0,
                6 => 145.0,
                _ => 190.0
            };
        }

        [RelayCommand]
        public void ZoomIn()
        {
            // Zoom In = larger cards = fewer columns (minimum 1)
            if (PreviewColumns > 1)
            {
                PreviewColumns--;
            }
        }

        [RelayCommand]
        public void ZoomOut()
        {
            // Zoom Out = smaller cards = more columns (maximum 6)
            if (PreviewColumns < 6)
            {
                PreviewColumns++;
            }
        }

        [RelayCommand]
        public void SetPreviewColumns(object? param)
        {
            if (param is int i)
            {
                PreviewColumns = Math.Clamp(i, 1, 6);
            }
            else if (param != null && int.TryParse(param.ToString(), out int parsed))
            {
                PreviewColumns = Math.Clamp(parsed, 1, 6);
            }
        }

        private void UpdateSliderLimitsAndText()
        {
            if (SelectedUnitIndex == 1) // Inch
            {
                SliderMinimum = 0.2;
                SliderMaximum = 8.0;
                SliderTickFrequency = 0.1;
            }
            else // Cm
            {
                SliderMinimum = 0.5;
                SliderMaximum = 20.0;
                SliderTickFrequency = 0.5;
            }

            UpdateDisplayText();
        }

        private void UpdateDisplayText()
        {
            if (SelectedUnitIndex == 1)
            {
                ImageDimensionDisplayText = $"{ImageDimensionValue:F2}\"";
            }
            else
            {
                ImageDimensionDisplayText = $"{ImageDimensionValue:F1} cm";
            }
        }

        [RelayCommand]
        private void DecreaseWidth()
        {
            double step = SelectedUnitIndex == 1 ? 0.1 : 0.5;
            double newValue = ImageDimensionValue - step;
            if (SelectedUnitIndex == 1)
            {
                newValue = Math.Round(newValue, 2);
            }
            else
            {
                newValue = Math.Round(newValue, 1);
            }

            ImageDimensionValue = Math.Max(SliderMinimum, newValue);
        }

        [RelayCommand]
        private void IncreaseWidth()
        {
            double step = SelectedUnitIndex == 1 ? 0.1 : 0.5;
            double newValue = ImageDimensionValue + step;
            if (SelectedUnitIndex == 1)
            {
                newValue = Math.Round(newValue, 2);
            }
            else
            {
                newValue = Math.Round(newValue, 1);
            }

            ImageDimensionValue = Math.Min(SliderMaximum, newValue);
        }

        [RelayCommand]
        private void AddFiles()
        {
            var dialog = new OpenFileDialog
            {
                Title = "Pilih File Gambar",
                Filter = "File Gambar (*.jpg;*.jpeg;*.png;*.bmp;*.webp;*.gif)|*.jpg;*.jpeg;*.png;*.bmp;*.webp;*.gif|Semua File (*.*)|*.*",
                Multiselect = true
            };

            if (dialog.ShowDialog() == true)
            {
                AddImageFiles(dialog.FileNames);
            }
        }

        [RelayCommand]
        private void AddFolder()
        {
            var dialog = new OpenFolderDialog
            {
                Title = "Pilih Folder Berisi Gambar"
            };

            if (dialog.ShowDialog() == true)
            {
                var extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    ".jpg", ".jpeg", ".png", ".bmp", ".webp", ".gif"
                };

                var files = Directory.EnumerateFiles(dialog.FolderName, "*.*", SearchOption.TopDirectoryOnly)
                    .Where(f => extensions.Contains(Path.GetExtension(f)))
                    .OrderBy(f => f)
                    .ToArray();

                AddImageFiles(files);
            }
        }

        public void AddImageFiles(IEnumerable<string> filePaths)
        {
            SaveStateForUndo();
            int addedCount = 0;
            string? firstFolder = null;

            foreach (var path in filePaths)
            {
                if (firstFolder == null && File.Exists(path))
                {
                    firstFolder = Path.GetDirectoryName(path);
                }

                if (File.Exists(path) && !ImageList.Any(i => i.FilePath.Equals(path, StringComparison.OrdinalIgnoreCase)))
                {
                    try
                    {
                        var item = ImageItem.CreateFromFile(path);
                        ImageList.Add(item);
                        addedCount++;
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Gagal membaca file: {path}. Error: {ex.Message}");
                    }
                }
            }

            if (!string.IsNullOrEmpty(firstFolder))
            {
                OutputPath = Path.Combine(firstFolder, "Dokumentasi_Gambar.docx");
            }

            StatusText = $"Berhasil menambahkan {addedCount} gambar. Total: {ImageList.Count} gambar.";
        }

        private void UpdateContextMenuButtonText()
        {
            ContextMenuButtonText = IsContextMenuRegistered 
                ? "❌ Nonaktifkan Menu Klik-Kanan Windows" 
                : "📌 Aktifkan Menu Klik-Kanan Windows";
        }

        [RelayCommand]
        private void ToggleContextMenu()
        {
            if (IsContextMenuRegistered)
            {
                if (_contextMenuService.UnregisterContextMenu())
                {
                    IsContextMenuRegistered = false;
                    UpdateContextMenuButtonText();
                    StatusText = "Menu klik-kanan Windows Explorer berhasil dihapus.";
                    MessageBox.Show("Menu klik-kanan 'Buat Dokumentasi DOCX' telah dihapus dari Windows Explorer.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Gagal menghapus menu klik-kanan.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                if (_contextMenuService.RegisterContextMenu())
                {
                    IsContextMenuRegistered = true;
                    UpdateContextMenuButtonText();
                    StatusText = "Menu klik-kanan Windows Explorer berhasil didaftarkan!";
                    MessageBox.Show("Menu klik-kanan 'Buat Dokumentasi DOCX' berhasil didaftarkan di Windows Explorer!", "Sukses", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Gagal mendaftarkan menu klik-kanan di Windows Explorer.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        [RelayCommand]
        private void RemoveSelected()
        {
            var selected = ImageList.Where(i => i.IsSelected).ToList();
            if (selected.Count == 0 && SelectedImage != null)
            {
                selected.Add(SelectedImage);
            }
            if (selected.Count == 0) return;

            SaveStateForUndo();
            int firstIndex = ImageList.IndexOf(selected[0]);

            foreach (var item in selected)
            {
                ImageList.Remove(item);
            }

            if (ImageList.Count > 0)
            {
                int newIndex = Math.Clamp(firstIndex, 0, ImageList.Count - 1);
                SelectedImage = ImageList[newIndex];
                SelectedImage.IsSelected = true;
            }
            else
            {
                SelectedImage = null;
            }

            StatusText = selected.Count > 1
                ? $"{selected.Count} gambar dihapus. Total: {ImageList.Count} gambar."
                : $"Gambar dihapus. Total: {ImageList.Count} gambar.";
        }

        [RelayCommand]
        private void ClearAll()
        {
            if (ImageList.Count > 0)
            {
                SaveStateForUndo();
                ImageList.Clear();
                SelectedImage = null;
                StatusText = "Daftar gambar dikosongkan.";
            }
        }

        [RelayCommand]
        private void MoveUp()
        {
            var selected = ImageList.Where(i => i.IsSelected).ToList();
            if (selected.Count == 0 && SelectedImage != null)
            {
                selected.Add(SelectedImage);
            }
            if (selected.Count == 0) return;

            // Check if first selected item is already at index 0
            if (ImageList.IndexOf(selected[0]) == 0) return;

            SaveStateForUndo();

            foreach (var item in selected)
            {
                int idx = ImageList.IndexOf(item);
                if (idx > 0)
                {
                    ImageList.Move(idx, idx - 1);
                }
            }

            StatusText = selected.Count > 1 
                ? $"{selected.Count} gambar dipindahkan naik." 
                : $"Gambar '{selected[0].FileName}' dipindahkan naik.";
        }

        [RelayCommand]
        private void MoveDown()
        {
            var selected = ImageList.Where(i => i.IsSelected).ToList();
            if (selected.Count == 0 && SelectedImage != null)
            {
                selected.Add(SelectedImage);
            }
            if (selected.Count == 0) return;

            // Check if last selected item is already at the bottom
            if (ImageList.IndexOf(selected[^1]) == ImageList.Count - 1) return;

            SaveStateForUndo();

            for (int i = selected.Count - 1; i >= 0; i--)
            {
                var item = selected[i];
                int idx = ImageList.IndexOf(item);
                if (idx >= 0 && idx < ImageList.Count - 1)
                {
                    ImageList.Move(idx, idx + 1);
                }
            }

            StatusText = selected.Count > 1 
                ? $"{selected.Count} gambar dipindahkan turun." 
                : $"Gambar '{selected[0].FileName}' dipindahkan turun.";
        }

        public void SelectOnly(ImageItem item)
        {
            foreach (var img in ImageList)
            {
                img.IsSelected = (img == item);
            }
            SelectedImage = item;
        }

        public void DeselectAll()
        {
            foreach (var img in ImageList)
            {
                img.IsSelected = false;
            }
            SelectedImage = null;
        }

        private List<ImageItem>? _dragInitialState;

        public void StartLiveBatchDrag(List<ImageItem> items)
        {
            try
            {
                if (items == null || items.Count == 0) return;
                _dragInitialState = new List<ImageItem>(ImageList);
            }
            catch { }
        }

        public void LiveReorderBatch(List<ImageItem> draggedItems, ImageItem anchorItem, ImageItem destinationItem)
        {
            if (draggedItems == null || draggedItems.Count == 0 || anchorItem == null || destinationItem == null) return;
            if (draggedItems.Contains(destinationItem)) return;

            try
            {
                int anchorIndex = ImageList.IndexOf(anchorItem);
                int destIndex = ImageList.IndexOf(destinationItem);
                if (anchorIndex < 0 || destIndex < 0) return;

                bool isMovingDown = destIndex > anchorIndex;

                var orderedDragged = ImageList.Where(x => draggedItems.Contains(x)).ToList();
                var remaining = ImageList.Where(x => !draggedItems.Contains(x)).ToList();

                int destIndexInRemaining = remaining.IndexOf(destinationItem);
                if (destIndexInRemaining < 0) return;

                int insertIndex = isMovingDown ? destIndexInRemaining + 1 : destIndexInRemaining;
                remaining.InsertRange(insertIndex, orderedDragged);

                for (int i = 0; i < remaining.Count; i++)
                {
                    var item = remaining[i];
                    int currentIndex = ImageList.IndexOf(item);
                    if (currentIndex != i)
                    {
                        ImageList.Move(currentIndex, i);
                    }
                }

                // Preserve selection highlight on all dragged items
                foreach (var item in draggedItems)
                {
                    item.IsSelected = true;
                }
            }
            catch
            {
                // Gracefully handle transient collection index shifts during rapid drag
            }
        }

        public void CommitLiveBatchDrag(List<ImageItem> draggedItems)
        {
            try
            {
                if (_dragInitialState != null)
                {
                    _undoStack.Push(_dragInitialState);
                    _redoStack.Clear();
                    UpdateUndoRedoState();
                    _dragInitialState = null;
                }

                if (draggedItems != null && draggedItems.Count > 0)
                {
                    foreach (var item in draggedItems)
                    {
                        item.IsSelected = true;
                    }

                    StatusText = draggedItems.Count > 1
                        ? $"Urutan {draggedItems.Count} gambar berhasil dipindahkan."
                        : $"Urutan gambar '{draggedItems[0].FileName}' berhasil dipindahkan.";
                }
            }
            catch { }
        }

        public void StartLiveDrag(ImageItem sourceItem)
        {
            StartLiveBatchDrag(new List<ImageItem> { sourceItem });
        }

        public void LiveReorderImage(ImageItem sourceItem, int targetIndex)
        {
            if (targetIndex >= 0 && targetIndex < ImageList.Count)
            {
                LiveReorderBatch(new List<ImageItem> { sourceItem }, sourceItem, ImageList[targetIndex]);
            }
        }

        public void CommitLiveDrag(ImageItem sourceItem)
        {
            CommitLiveBatchDrag(new List<ImageItem> { sourceItem });
        }

        [RelayCommand]
        private void BrowseOutputPath()
        {
            var dialog = new SaveFileDialog
            {
                Title = "Simpan File Dokumen Word",
                Filter = "Dokumen Word (*.docx)|*.docx",
                FileName = Path.GetFileName(OutputPath)
            };

            if (dialog.ShowDialog() == true)
            {
                OutputPath = dialog.FileName;
            }
        }

        [RelayCommand]
        private async Task GenerateDocxAsync()
        {
            if (ImageList.Count == 0)
            {
                MessageBox.Show("Silakan tambahkan setidaknya 1 file gambar terlebih dahulu.", "Peringatan", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(OutputPath))
            {
                MessageBox.Show("Silakan pilih lokasi penyimpanan file .docx.", "Peringatan", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            IsProcessing = true;
            ProgressValue = 0;
            StatusText = "Memproses pembuatan file .docx...";
            _cts = new CancellationTokenSource();

            var progress = new Progress<int>(v => ProgressValue = v);

            try
            {
                var layout = (LayoutMode)SelectedLayoutIndex;
                var margin = (MarginMode)SelectedMarginIndex;
                var dimensionMode = (DimensionMode)SelectedDimensionModeIndex;
                bool isInch = SelectedUnitIndex == 1;

                await _docxService.GenerateDocxAsync(
                    ImageList.ToList(),
                    OutputPath,
                    ImageDimensionValue,
                    dimensionMode,
                    isInch,
                    layout,
                    margin,
                    progress,
                    _cts.Token);

                ProgressValue = 100;
                StatusText = $"Selesai! Berhasil menyimpan file .docx di: {OutputPath}";

                var result = MessageBox.Show(
                    $"File .docx berhasil dibuat!\nLokasi: {OutputPath}\n\nApakah Anda ingin membuka folder tujuan?",
                    "Sukses",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);

                if (result == MessageBoxResult.Yes)
                {
                    string folder = Path.GetDirectoryName(OutputPath) ?? string.Empty;
                    if (Directory.Exists(folder))
                    {
                        Process.Start("explorer.exe", $"/select,\"{OutputPath}\"");
                    }
                }
            }
            catch (OperationCanceledException)
            {
                StatusText = "Proses dibatalkan oleh pengguna.";
            }
            catch (Exception ex)
            {
                StatusText = $"Terjadi kesalahan: {ex.Message}";
                MessageBox.Show($"Gagal membuat dokumen Word:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsProcessing = false;
                _cts?.Dispose();
                _cts = null;
            }
        }

        [RelayCommand]
        private void CancelProcess()
        {
            _cts?.Cancel();
        }

        [RelayCommand]
        public void OpenPreviewModal(ImageItem? item)
        {
            var target = item ?? SelectedImage;
            if (target == null) return;

            PreviewModalImage = target;
            SelectedImage = target;

            try
            {
                var bitmap = new System.Windows.Media.Imaging.BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(target.FilePath, UriKind.Absolute);
                bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();

                FullImageSource = bitmap;
            }
            catch
            {
                FullImageSource = target.Thumbnail;
            }

            int index = ImageList.IndexOf(target) + 1;
            PreviewModalTitle = target.FileName;
            PreviewModalInfo = $"Gambar {index} dari {ImageList.Count} • {target.OriginalWidth}×{target.OriginalHeight} • {target.FileSizeText}";

            IsPreviewModalOpen = true;
        }

        [RelayCommand]
        public void ClosePreviewModal()
        {
            IsPreviewModalOpen = false;
            FullImageSource = null;
            PreviewModalImage = null;
        }

        [RelayCommand]
        public void PreviousPreviewImage()
        {
            if (PreviewModalImage == null || ImageList.Count == 0) return;
            int idx = ImageList.IndexOf(PreviewModalImage);
            if (idx > 0)
            {
                OpenPreviewModal(ImageList[idx - 1]);
            }
            else if (ImageList.Count > 0)
            {
                OpenPreviewModal(ImageList[ImageList.Count - 1]);
            }
        }

        [RelayCommand]
        public void NextPreviewImage()
        {
            if (PreviewModalImage == null || ImageList.Count == 0) return;
            int idx = ImageList.IndexOf(PreviewModalImage);
            if (idx >= 0 && idx < ImageList.Count - 1)
            {
                OpenPreviewModal(ImageList[idx + 1]);
            }
            else if (ImageList.Count > 0)
            {
                OpenPreviewModal(ImageList[0]);
            }
        }

        [RelayCommand]
        public void ToggleShortcutsHelp()
        {
            IsShortcutsHelpOpen = !IsShortcutsHelpOpen;
        }

        [RelayCommand]
        public void CloseShortcutsHelp()
        {
            IsShortcutsHelpOpen = false;
        }

        private void SaveStateForUndo()
        {
            _undoStack.Push(new List<ImageItem>(ImageList));
            _redoStack.Clear();
            UpdateUndoRedoState();
        }

        private void UpdateUndoRedoState()
        {
            CanUndo = _undoStack.Count > 0;
            CanRedo = _redoStack.Count > 0;
        }

        [RelayCommand]
        public void Undo()
        {
            if (_undoStack.Count == 0) return;

            _redoStack.Push(new List<ImageItem>(ImageList));
            var previous = _undoStack.Pop();

            ImageList.Clear();
            foreach (var item in previous)
            {
                ImageList.Add(item);
            }

            UpdateUndoRedoState();
            StatusText = "Batal tindakan (Undo) berhasil.";
        }

        [RelayCommand]
        public void Redo()
        {
            if (_redoStack.Count == 0) return;

            _undoStack.Push(new List<ImageItem>(ImageList));
            var next = _redoStack.Pop();

            ImageList.Clear();
            foreach (var item in next)
            {
                ImageList.Add(item);
            }

            UpdateUndoRedoState();
            StatusText = "Ulangi tindakan (Redo) berhasil.";
        }
    }
}
