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
        private AutoDocxGenerator.Models.ImageItem? _draggedItem;
        private bool _isDragging;

        private void ListView_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                _dragStartPoint = e.GetPosition(null);
            }
            catch { }
        }

        private void ListView_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            try
            {
                if (_isDragging) return;

                if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed && _draggedItem == null)
                {
                    System.Windows.Point mousePos = e.GetPosition(null);
                    System.Windows.Vector diff = _dragStartPoint - mousePos;

                    if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                        Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
                    {
                        var item = FindAncestor<System.Windows.Controls.ListViewItem>((DependencyObject)e.OriginalSource);

                        if (item != null && item.DataContext is AutoDocxGenerator.Models.ImageItem imageItem)
                        {
                            _isDragging = true;
                            _draggedItem = imageItem;
                            if (DataContext is MainViewModel vm)
                            {
                                vm.StartLiveDrag(imageItem);
                            }

                            DragDrop.DoDragDrop(item, imageItem, DragDropEffects.Move);

                            _draggedItem = null;
                            _isDragging = false;
                        }
                    }
                }
            }
            catch
            {
                _draggedItem = null;
                _isDragging = false;
            }
        }

        private void ListView_DragOver(object sender, System.Windows.DragEventArgs e)
        {
            try
            {
                if (e.Data.GetDataPresent(typeof(AutoDocxGenerator.Models.ImageItem)))
                {
                    e.Effects = System.Windows.DragDropEffects.Move;
                    e.Handled = true;

                    // Live Real-time reordering as the mouse hovers over other cards!
                    if (_draggedItem != null && DataContext is MainViewModel vm)
                    {
                        var targetItem = FindAncestor<System.Windows.Controls.ListViewItem>((DependencyObject)e.OriginalSource);
                        if (targetItem != null && targetItem.DataContext is AutoDocxGenerator.Models.ImageItem destinationItem && destinationItem != _draggedItem)
                        {
                            int targetIndex = vm.ImageList.IndexOf(destinationItem);
                            if (targetIndex >= 0)
                            {
                                vm.LiveReorderImage(_draggedItem, targetIndex);
                            }
                        }
                    }
                }
                else if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
                {
                    e.Effects = System.Windows.DragDropEffects.Copy;
                    e.Handled = true;
                }
            }
            catch
            {
                e.Handled = true;
            }
        }

        private void ListView_Drop(object sender, System.Windows.DragEventArgs e)
        {
            try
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
                            vm.LiveReorderImage(sourceItem, targetIndex);
                        }
                        vm.CommitLiveDrag(sourceItem);
                        e.Handled = true;
                    }
                }
                else if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
                {
                    Window_Drop(sender, e);
                }
            }
            catch
            {
                e.Handled = true;
            }
            finally
            {
                _draggedItem = null;
                _isDragging = false;
            }
        }

        private void Container_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                if (DataContext is MainViewModel vm && vm.SelectedImage != null)
                {
                    var originalSource = e.OriginalSource as DependencyObject;
                    if (originalSource != null)
                    {
                        // If clicked inside an Image Item Card -> keep selection
                        var clickedListViewItem = FindAncestor<System.Windows.Controls.ListViewItem>(originalSource);
                        if (clickedListViewItem != null)
                        {
                            return;
                        }

                        // If clicked inside interactive controls (Buttons, ComboBox, Slider, TextBox) -> keep selection
                        var clickedButton = FindAncestor<System.Windows.Controls.Button>(originalSource);
                        var clickedComboBox = FindAncestor<System.Windows.Controls.ComboBox>(originalSource);
                        var clickedSlider = FindAncestor<System.Windows.Controls.Slider>(originalSource);
                        var clickedTextBox = FindAncestor<System.Windows.Controls.TextBox>(originalSource);

                        if (clickedButton != null || clickedComboBox != null || clickedSlider != null || clickedTextBox != null)
                        {
                            return;
                        }

                        // Clicked outside cards and controls -> unselect image!
                        vm.SelectedImage = null;
                    }
                }
            }
            catch { }
        }

        private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
        {
            if (current == null) return null;

            try
            {
                while (current != null)
                {
                    if (current is T ancestor)
                    {
                        return ancestor;
                    }

                    if (current is System.Windows.Media.Visual || current is System.Windows.Media.Media3D.Visual3D)
                    {
                        current = System.Windows.Media.VisualTreeHelper.GetParent(current);
                    }
                    else if (current is FrameworkContentElement fce)
                    {
                        current = fce.Parent;
                    }
                    else
                    {
                        break;
                    }
                }
            }
            catch
            {
                // Prevent crash during transient visual tree updates
            }
            return null;
        }
    }
}