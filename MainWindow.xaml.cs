using System;
using System.IO;
using System.Linq;
using System.Windows;
using AutoDocxGenerator.ViewModels;

namespace AutoDocxGenerator
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_DragOver(object sender, System.Windows.DragEventArgs e)
        {
            if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                e.Effects = System.Windows.DragDropEffects.Copy;
            }
            else
            {
                e.Effects = System.Windows.DragDropEffects.None;
            }
            e.Handled = true;
        }

        private void Window_Drop(object sender, System.Windows.DragEventArgs e)
        {
            if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                var paths = e.Data.GetData(System.Windows.DataFormats.FileDrop) as string[];
                if (paths != null && paths.Length > 0 && DataContext is MainViewModel vm)
                {
                    var extensions = new[] { ".jpg", ".jpeg", ".png", ".bmp", ".webp", ".gif" };
                    var imageFiles = paths
                        .SelectMany(p => Directory.Exists(p)
                            ? Directory.EnumerateFiles(p, "*.*", SearchOption.TopDirectoryOnly)
                            : new[] { p })
                        .Where(f => File.Exists(f) && extensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                        .ToList();

                    if (imageFiles.Count > 0)
                    {
                        vm.AddImageFiles(imageFiles);
                    }
                }
            }
        }

        protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (DataContext is MainViewModel vm)
            {
                if (vm.IsShortcutsHelpOpen && e.Key == System.Windows.Input.Key.Escape)
                {
                    vm.CloseShortcutsHelp();
                    e.Handled = true;
                    return;
                }

                if (vm.IsPreviewModalOpen)
                {
                    if (e.Key == System.Windows.Input.Key.Escape)
                    {
                        vm.ClosePreviewModal();
                        e.Handled = true;
                    }
                    else if (e.Key == System.Windows.Input.Key.Left)
                    {
                        vm.PreviousPreviewImage();
                        e.Handled = true;
                    }
                    else if (e.Key == System.Windows.Input.Key.Right)
                    {
                        vm.NextPreviewImage();
                        e.Handled = true;
                    }
                }
            }
        }
    }
}