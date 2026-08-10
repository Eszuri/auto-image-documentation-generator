using System;
using System.IO;
using System.Linq;
using System.Windows;
using AutoDocxGenerator.ViewModels;
using DragDrop = System.Windows.DragDrop;
using DragDropEffects = System.Windows.DragDropEffects;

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

        private System.Windows.Point _dragStartPoint;

        private void ListView_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            _dragStartPoint = e.GetPosition(null);
        }

        private void ListView_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
            {
                System.Windows.Point mousePos = e.GetPosition(null);
                System.Windows.Vector diff = _dragStartPoint - mousePos;

                if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                    Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
                {
                    var item = FindAncestor<System.Windows.Controls.ListViewItem>((DependencyObject)e.OriginalSource);

                    if (item != null && item.DataContext is AutoDocxGenerator.Models.ImageItem imageItem)
                    {
                        DragDrop.DoDragDrop(item, imageItem, DragDropEffects.Move);
                    }
                }
            }
        }

        private void ListView_DragOver(object sender, System.Windows.DragEventArgs e)
        {
            if (e.Data.GetDataPresent(typeof(AutoDocxGenerator.Models.ImageItem)))
            {
                e.Effects = System.Windows.DragDropEffects.Move;
                e.Handled = true;
            }
            else if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                e.Effects = System.Windows.DragDropEffects.Copy;
                e.Handled = true;
            }
        }

        private void ListView_Drop(object sender, System.Windows.DragEventArgs e)
        {
            if (e.Data.GetDataPresent(typeof(AutoDocxGenerator.Models.ImageItem)))
            {
                var sourceItem = e.Data.GetData(typeof(AutoDocxGenerator.Models.ImageItem)) as AutoDocxGenerator.Models.ImageItem;
                if (sourceItem != null && DataContext is MainViewModel vm)
                {
                    var targetItem = FindAncestor<System.Windows.Controls.ListViewItem>((DependencyObject)e.OriginalSource);
                    if (targetItem != null && targetItem.DataContext is AutoDocxGenerator.Models.ImageItem destinationItem)
                    {
                        int targetIndex = vm.ImageList.IndexOf(destinationItem);
                        vm.ReorderImage(sourceItem, targetIndex);
                    }
                    else if (vm.ImageList.Count > 0)
                    {
                        vm.ReorderImage(sourceItem, vm.ImageList.Count - 1);
                    }
                    e.Handled = true;
                }
            }
            else if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                Window_Drop(sender, e);
            }
        }

        private static T? FindAncestor<T>(DependencyObject current) where T : DependencyObject
        {
            while (current != null)
            {
                if (current is T ancestor)
                {
                    return ancestor;
                }
                current = System.Windows.Media.VisualTreeHelper.GetParent(current);
            }
            return null;
        }
    }
}