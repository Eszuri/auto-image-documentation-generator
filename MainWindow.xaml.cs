using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using AutoDocxGenerator.ViewModels;
using DragDrop = System.Windows.DragDrop;
using DragDropEffects = System.Windows.DragDropEffects;

namespace AutoDocxGenerator
{
    public partial class MainWindow : Window
    {
        private ScrollViewer? _listScrollViewer;
        private readonly DispatcherTimer _autoScrollTimer;
        private double _autoScrollVelocity;
        private System.Windows.Point _lastDragOverPosition;
        private const double AutoScrollThreshold = 60.0;
        private const double MaxScrollSpeed = 22.0;

        public MainWindow()
        {
            InitializeComponent();

            _autoScrollTimer = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromMilliseconds(16)
            };
            _autoScrollTimer.Tick += AutoScrollTimer_Tick;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            if (PresentationSource.FromVisual(this) is HwndSource source)
            {
                source.AddHook(HwndHook);
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            StopAutoScroll();
            if (PresentationSource.FromVisual(this) is HwndSource source)
            {
                source.RemoveHook(HwndHook);
            }
            base.OnClosed(e);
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
        private List<AutoDocxGenerator.Models.ImageItem>? _draggedItems;
        private bool _isDragging;
        private bool _isMouseDownOnSelectedMultiItem;
        private AutoDocxGenerator.Models.ImageItem? _mouseDownItem;
        private bool _isMouseDownOnButton;
        private AutoDocxGenerator.Models.ImageItem? _dragSourceItem;

        private void ImageListView_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (_isDragging) return;

            if (DataContext is MainViewModel vm)
            {
                var selectedSet = new HashSet<AutoDocxGenerator.Models.ImageItem>(ImageListView.SelectedItems.Cast<AutoDocxGenerator.Models.ImageItem>());
                foreach (var img in vm.ImageList)
                {
                    img.IsSelected = selectedSet.Contains(img);
                }
                vm.SelectedImage = ImageListView.SelectedItem as AutoDocxGenerator.Models.ImageItem;
            }
        }

        private void ListView_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                _dragStartPoint = e.GetPosition(null);
                _isMouseDownOnSelectedMultiItem = false;
                _mouseDownItem = null;
                _isMouseDownOnButton = false;
                _dragSourceItem = null;

                // Let button clicks (e.g. magnifying glass zoom button) handle directly without triggering drag or selection overrides
                if (FindAncestor<System.Windows.Controls.Button>((DependencyObject)e.OriginalSource) != null)
                {
                    _isMouseDownOnButton = true;
                    return;
                }

                var item = FindAncestor<System.Windows.Controls.ListViewItem>((DependencyObject)e.OriginalSource);
                if (item != null && item.DataContext is AutoDocxGenerator.Models.ImageItem imageItem)
                {
                    _dragSourceItem = imageItem;

                    bool isModifierHeld = (System.Windows.Input.Keyboard.Modifiers & (System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Shift)) != 0;
                    if (DataContext is MainViewModel vm)
                    {
                        int selectedCount = Math.Max(vm.ImageList.Count(x => x.IsSelected), ImageListView.SelectedItems.Count);
                        bool isAlreadySelected = imageItem.IsSelected || ImageListView.SelectedItems.Contains(imageItem);
                        if (isAlreadySelected && selectedCount > 1 && !isModifierHeld)
                        {
                            // Defer unselecting others on MouseDown so user can drag all selected items
                            _isMouseDownOnSelectedMultiItem = true;
                            _mouseDownItem = imageItem;
                            e.Handled = true;
                        }
                    }
                }
            }
            catch { }
        }

        private void ListView_PreviewMouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                if (_isMouseDownOnSelectedMultiItem && _mouseDownItem != null && !_isDragging)
                {
                    // User clicked on an already-selected item without dragging: select only this item
                    if (DataContext is MainViewModel vm)
                    {
                        vm.SelectOnly(_mouseDownItem);
                        ImageListView.SelectedItems.Clear();
                        ImageListView.SelectedItems.Add(_mouseDownItem);
                    }
                }
            }
            catch { }
            finally
            {
                _isMouseDownOnSelectedMultiItem = false;
                _mouseDownItem = null;
                _isMouseDownOnButton = false;
                _dragSourceItem = null;
            }
        }

        private void ListView_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            try
            {
                if (e.LeftButton != System.Windows.Input.MouseButtonState.Pressed)
                {
                    _dragSourceItem = null;
                    _isMouseDownOnSelectedMultiItem = false;
                    _mouseDownItem = null;
                    _isMouseDownOnButton = false;
                    return;
                }

                if (_isDragging || _isMouseDownOnButton || _dragSourceItem == null) return;

                if (_draggedItem == null)
                {
                    System.Windows.Point mousePos = e.GetPosition(null);
                    System.Windows.Vector diff = _dragStartPoint - mousePos;

                    if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                        Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
                    {
                        var imageItem = _dragSourceItem;

                        if (imageItem != null && DataContext is MainViewModel vm)
                        {
                            _isDragging = true;
                            _draggedItem = imageItem;

                            // Collect all selected items for batch drag
                            var selectedItems = vm.ImageList.Where(x => x.IsSelected).ToList();
                            foreach (var sel in ImageListView.SelectedItems.Cast<AutoDocxGenerator.Models.ImageItem>())
                            {
                                if (!selectedItems.Contains(sel))
                                {
                                    selectedItems.Add(sel);
                                }
                            }
                            if (!selectedItems.Contains(imageItem))
                            {
                                vm.SelectOnly(imageItem);
                                selectedItems = new List<AutoDocxGenerator.Models.ImageItem> { imageItem };
                            }

                            // Ensure all selected items have IsSelected = true
                            foreach (var s in selectedItems)
                            {
                                s.IsSelected = true;
                            }

                            _draggedItems = selectedItems;
                            _isMouseDownOnSelectedMultiItem = false;
                            _mouseDownItem = null;

                            vm.StartLiveBatchDrag(_draggedItems);

                            var data = new System.Windows.DataObject();
                            data.SetData(typeof(AutoDocxGenerator.Models.ImageItem), imageItem);
                            data.SetData(typeof(List<AutoDocxGenerator.Models.ImageItem>), _draggedItems);

                            DragDrop.DoDragDrop(ImageListView, data, DragDropEffects.Move);

                            StopAutoScroll();
                            if (_draggedItems != null)
                            {
                                ImageListView.SelectedItems.Clear();
                                foreach (var di in _draggedItems)
                                {
                                    ImageListView.SelectedItems.Add(di);
                                    di.IsSelected = true;
                                }
                            }
                            _draggedItem = null;
                            _draggedItems = null;
                            _dragSourceItem = null;
                            _isDragging = false;
                        }
                    }
                }
            }
            catch
            {
                StopAutoScroll();
                _draggedItem = null;
                _draggedItems = null;
                _dragSourceItem = null;
                _isDragging = false;
            }
        }

        private void ListView_DragOver(object sender, System.Windows.DragEventArgs e)
        {
            try
            {
                if (e.Data.GetDataPresent(typeof(AutoDocxGenerator.Models.ImageItem)) ||
                    e.Data.GetDataPresent(typeof(List<AutoDocxGenerator.Models.ImageItem>)))
                {
                    e.Effects = System.Windows.DragDropEffects.Move;
                    e.Handled = true;

                    var scrollViewer = GetListScrollViewer();
                    if (scrollViewer != null && _isDragging && _draggedItem != null)
                    {
                        System.Windows.Point pos = e.GetPosition(scrollViewer);
                        _lastDragOverPosition = pos;

                        double viewHeight = scrollViewer.ActualHeight;
                        if (pos.Y < AutoScrollThreshold && pos.Y >= -20)
                        {
                            // Near or past top edge -> scroll UP
                            double proximity = Math.Clamp((AutoScrollThreshold - pos.Y) / AutoScrollThreshold, 0.2, 1.0);
                            _autoScrollVelocity = -proximity * MaxScrollSpeed;
                            if (!_autoScrollTimer.IsEnabled)
                            {
                                _autoScrollTimer.Start();
                            }
                        }
                        else if (pos.Y > viewHeight - AutoScrollThreshold && pos.Y <= viewHeight + 20)
                        {
                            // Near or past bottom edge -> scroll DOWN
                            double proximity = Math.Clamp((pos.Y - (viewHeight - AutoScrollThreshold)) / AutoScrollThreshold, 0.2, 1.0);
                            _autoScrollVelocity = proximity * MaxScrollSpeed;
                            if (!_autoScrollTimer.IsEnabled)
                            {
                                _autoScrollTimer.Start();
                            }
                        }
                        else
                        {
                            StopAutoScroll();
                        }
                    }

                    // Live Real-time batch reordering as the mouse hovers over other cards!
                    if (_draggedItem != null && _draggedItems != null && DataContext is MainViewModel vm)
                    {
                        var targetItem = FindAncestor<System.Windows.Controls.ListViewItem>((DependencyObject)e.OriginalSource);
                        if (targetItem != null && targetItem.DataContext is AutoDocxGenerator.Models.ImageItem destinationItem)
                        {
                            vm.LiveReorderBatch(_draggedItems, _draggedItem, destinationItem);
                        }
                    }
                }
                else if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
                {
                    StopAutoScroll();
                    e.Effects = System.Windows.DragDropEffects.Copy;
                    e.Handled = true;
                }
            }
            catch
            {
                e.Handled = true;
            }
        }

        private void ListView_DragLeave(object sender, System.Windows.DragEventArgs e)
        {
            StopAutoScroll();
        }

        private void ListView_Drop(object sender, System.Windows.DragEventArgs e)
        {
            StopAutoScroll();
            try
            {
                if (e.Data.GetDataPresent(typeof(List<AutoDocxGenerator.Models.ImageItem>)) ||
                    e.Data.GetDataPresent(typeof(AutoDocxGenerator.Models.ImageItem)))
                {
                    if (DataContext is MainViewModel vm && _draggedItems != null && _draggedItem != null)
                    {
                        var targetItem = FindAncestor<System.Windows.Controls.ListViewItem>((DependencyObject)e.OriginalSource);
                        if (targetItem != null && targetItem.DataContext is AutoDocxGenerator.Models.ImageItem destinationItem)
                        {
                            vm.LiveReorderBatch(_draggedItems, _draggedItem, destinationItem);
                        }
                        vm.CommitLiveBatchDrag(_draggedItems);

                        // Ensure all dragged items remain selected in ImageListView
                        ImageListView.SelectedItems.Clear();
                        foreach (var di in _draggedItems)
                        {
                            ImageListView.SelectedItems.Add(di);
                            di.IsSelected = true;
                        }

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
                StopAutoScroll();
                _draggedItem = null;
                _draggedItems = null;
                _isDragging = false;
                _isMouseDownOnSelectedMultiItem = false;
                _mouseDownItem = null;
            }
        }

        private void ListView_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
        {
            if ((System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) == System.Windows.Input.ModifierKeys.Control)
            {
                e.Handled = true;
                if (DataContext is MainViewModel vm)
                {
                    if (e.Delta > 0)
                    {
                        // Scroll UP = Zoom IN (larger cards, fewer columns)
                        vm.ZoomIn();
                    }
                    else if (e.Delta < 0)
                    {
                        // Scroll DOWN = Zoom OUT (smaller cards, more columns)
                        vm.ZoomOut();
                    }
                }
            }
        }

        private void AutoScrollTimer_Tick(object? sender, EventArgs e)
        {
            if (!_isDragging || _draggedItem == null)
            {
                StopAutoScroll();
                return;
            }

            var scrollViewer = GetListScrollViewer();
            if (scrollViewer == null) return;

            double oldOffset = scrollViewer.VerticalOffset;
            double targetOffset = Math.Clamp(oldOffset + _autoScrollVelocity, 0, scrollViewer.ScrollableHeight);

            if (Math.Abs(targetOffset - oldOffset) > 0.01)
            {
                scrollViewer.ScrollToVerticalOffset(targetOffset);
                scrollViewer.UpdateLayout();

                // Live reorder as items scroll beneath the cursor
                UpdateLiveReorderAtPosition(scrollViewer, _lastDragOverPosition);
            }
            else
            {
                StopAutoScroll();
            }
        }

        private void StopAutoScroll()
        {
            if (_autoScrollTimer != null && _autoScrollTimer.IsEnabled)
            {
                _autoScrollTimer.Stop();
            }
            _autoScrollVelocity = 0;
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_MOUSEWHEEL = 0x020A;
            if (msg == WM_MOUSEWHEEL && _isDragging && _draggedItem != null)
            {
                int delta = unchecked((short)((long)wParam >> 16));
                var scrollViewer = GetListScrollViewer();
                if (scrollViewer != null && scrollViewer.ScrollableHeight > 0)
                {
                    // Invert delta: wheel forward (delta > 0) scrolls up, wheel backward (delta < 0) scrolls down
                    double scrollAmount = -(delta / 120.0) * 80.0;
                    double newOffset = Math.Clamp(scrollViewer.VerticalOffset + scrollAmount, 0, scrollViewer.ScrollableHeight);
                    scrollViewer.ScrollToVerticalOffset(newOffset);
                    scrollViewer.UpdateLayout();

                    int screenX = unchecked((short)((long)lParam & 0xFFFF));
                    int screenY = unchecked((short)((long)lParam >> 16));
                    try
                    {
                        System.Windows.Point clientPos = scrollViewer.PointFromScreen(new System.Windows.Point(screenX, screenY));
                        _lastDragOverPosition = clientPos;
                        UpdateLiveReorderAtPosition(scrollViewer, clientPos);
                    }
                    catch { }

                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        private void UpdateLiveReorderAtPosition(ScrollViewer scrollViewer, System.Windows.Point positionInScrollViewer)
        {
            if (_draggedItem == null || _draggedItems == null || !(DataContext is MainViewModel vm)) return;

            try
            {
                var hitElement = scrollViewer.InputHitTest(positionInScrollViewer) as DependencyObject;
                var targetItem = FindAncestor<System.Windows.Controls.ListViewItem>(hitElement);
                if (targetItem != null && targetItem.DataContext is AutoDocxGenerator.Models.ImageItem destinationItem)
                {
                    vm.LiveReorderBatch(_draggedItems, _draggedItem, destinationItem);
                }
            }
            catch { }
        }

        private ScrollViewer? GetListScrollViewer()
        {
            if (_listScrollViewer != null) return _listScrollViewer;
            if (ImageListView != null)
            {
                _listScrollViewer = FindVisualChild<ScrollViewer>(ImageListView);
            }
            return _listScrollViewer;
        }

        private static T? FindVisualChild<T>(DependencyObject? parent) where T : DependencyObject
        {
            if (parent == null) return null;
            int childCount = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < childCount; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T typedChild)
                {
                    return typedChild;
                }
                var descendant = FindVisualChild<T>(child);
                if (descendant != null)
                {
                    return descendant;
                }
            }
            return null;
        }

        private void Container_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                if (DataContext is MainViewModel vm && (vm.SelectedImage != null || vm.ImageList.Any(i => i.IsSelected)))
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

                        // Clicked outside cards and controls -> unselect all images!
                        ImageListView.SelectedItems.Clear();
                        vm.DeselectAll();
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