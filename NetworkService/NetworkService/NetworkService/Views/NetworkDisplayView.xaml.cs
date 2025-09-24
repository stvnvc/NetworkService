using NetworkService.Model;
using NetworkService.ViewModel;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace NetworkService.Views
{
    public partial class NetworkDisplayView : UserControl
    {
        private Point _dragStart;
        private ReactorTemperatureEntity _dragEntity; // from tree
        private PlacedEntity _dragPlaced;             // from slot
        private bool _isDragging;

        private readonly Dictionary<int, Canvas> _slotCanvases = new Dictionary<int, Canvas>();
        private readonly Dictionary<Canvas, Border> _canvasBorders = new Dictionary<Canvas, Border>();
        private readonly HashSet<ReactorTemperatureEntity> _subscribedEntities = new HashSet<ReactorTemperatureEntity>();

        private NetworkDisplayViewModel VM => DataContext as NetworkDisplayViewModel;

        public NetworkDisplayView()
        {
            InitializeComponent();
            Loaded += NetworkDisplayView_Loaded;
            Unloaded += NetworkDisplayView_Unloaded;
        }

        private void NetworkDisplayView_Unloaded(object sender, RoutedEventArgs e)
        {
            foreach (var ent in _subscribedEntities.ToList())
            {
                ent.PropertyChanged -= Entity_PropertyChanged;
            }
            _subscribedEntities.Clear();
            CompositionTarget.Rendering -= CompositionTarget_Rendering;
        }

        private void NetworkDisplayView_Loaded(object sender, RoutedEventArgs e)
        {
            BuildSlots();
            BuildTree();
            CompositionTarget.Rendering += CompositionTarget_Rendering;
            RefreshAllSlots();
        }

        private void BuildSlots()
        {
            SlotsGrid.Children.Clear();
            _slotCanvases.Clear();
            _canvasBorders.Clear();
            for (int i = 0; i < 12; i++)
            {
                var border = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(35, 40, 48)),
                    BorderBrush = Brushes.DimGray,
                    BorderThickness = new Thickness(2),
                    CornerRadius = new CornerRadius(4),
                    Margin = new Thickness(4)
                };
                var canvas = new Canvas
                {
                    AllowDrop = true,
                    Tag = i,
                    MinHeight = 140,
                    ClipToBounds = true,
                    Background = Brushes.Transparent // ensure full area is hittable for drag/drop
                };
                border.Child = canvas;
                SlotsGrid.Children.Add(border);

                canvas.Drop += Slot_Drop;
                canvas.DragOver += Slot_DragOver;
                canvas.DragLeave += Slot_DragLeave;
                canvas.DragEnter += Slot_DragEnter;
                canvas.MouseLeftButtonDown += Slot_MouseLeftButtonDown;

                _slotCanvases[i] = canvas;
                _canvasBorders[canvas] = border;
            }
        }

        private void CompositionTarget_Rendering(object sender, EventArgs e)
        {
            if (VM == null) return;
            LinesCanvas.Children.Clear();
            foreach (var line in VM.ConnectionLines)
            {
                LinesCanvas.Children.Add(new Line
                {
                    Stroke = Brushes.LightBlue,
                    StrokeThickness = 2,
                    X1 = line.X1,
                    Y1 = line.Y1,
                    X2 = line.X2,
                    Y2 = line.Y2
                });
            }
        }

        #region TreeView (Available entities)
        private void BuildTree()
        {
            EntitiesTree.Items.Clear();
            if (VM == null) return;
            var groups = VM.AvailableEntities.GroupBy(e => e.Type).OrderBy(g => g.Key);
            foreach (var g in groups)
            {
                var header = new TreeViewItem { Header = g.Key.ToString(), IsExpanded = true };
                foreach (var e in g)
                {
                    var child = new TreeViewItem { Header = $"{e.Name} (ID {e.Id})", Tag = e };
                    child.PreviewMouseLeftButtonDown += TreeItem_PreviewMouseLeftButtonDown;
                    header.Items.Add(child);
                }
                EntitiesTree.Items.Add(header);
            }
        }

        private void TreeItem_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is TreeViewItem tvi && tvi.Tag is ReactorTemperatureEntity ent)
            {
                _dragEntity = ent;
                _dragPlaced = null;
                _dragStart = e.GetPosition(null);
            }
        }

        private void EntitiesTree_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent("PlacedEntity"))
            {
                e.Effects = DragDropEffects.Move;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        private void EntitiesTree_Drop(object sender, DragEventArgs e)
        {
            if (VM == null) return;
            if (e.Data.GetDataPresent("PlacedEntity"))
            {
                var placed = (PlacedEntity)e.Data.GetData("PlacedEntity");
                VM.RemoveEntityFromSlot(placed.SlotIndex);
                UnsubscribeEntity(placed.Entity);
                RefreshAllSlots();
                BuildTree();
            }
        }
        #endregion

        #region Slot visuals & refresh
        private void RefreshAllSlots()
        {
            if (VM == null) return;
            foreach (var kvp in _slotCanvases)
            {
                var placed = VM.PlacedEntities.FirstOrDefault(p => p.SlotIndex == kvp.Key);
                UpdateSlotCanvas(kvp.Value, placed);
            }
        }

        private void UpdateSlotCanvas(Canvas canvas, PlacedEntity placed)
        {
            canvas.Children.Clear();
            if (placed == null)
            {
                var g = new Grid();
                var tb = new TextBlock
                {
                    Text = "Drop here",
                    Foreground = Brushes.Gray,
                    FontStyle = FontStyles.Italic,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                g.Children.Add(tb);
                canvas.Children.Add(g);
                return;
            }

            SubscribeEntity(placed.Entity);

            var border = new Border
            {
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(6),
                Background = VM.IsValueOutOfRange(placed.Entity.LastValue) ? Brushes.IndianRed : Brushes.SeaGreen,
                BorderBrush = Brushes.LightGray,
                HorizontalAlignment = HorizontalAlignment.Stretch
            };

            var stack = new StackPanel { Orientation = Orientation.Vertical, MinWidth = 0 };
            stack.Children.Add(new TextBlock { Text = placed.Entity.Name, Foreground = Brushes.White, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
            stack.Children.Add(new TextBlock { Text = $"ID: {placed.Entity.Id}", Foreground = Brushes.White });
            stack.Children.Add(new TextBlock { Name = "ValueText", Text = $"Value: {placed.Entity.LastValue:F1}", Foreground = Brushes.White });

            var img = new Image
            {
                Width = 64,
                Height = 64,
                Margin = new Thickness(0, 6, 0, 0),
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            img.Source = GetImageForType(placed.Entity.Type);
            stack.Children.Add(img);

            border.Child = stack;
            canvas.Children.Add(border);
            // Fit inside canvas: remove fixed left offset and size to canvas width
            border.Width = Math.Max(0, canvas.ActualWidth - 8);
            Canvas.SetLeft(border, 4);
            Canvas.SetTop(border, 4);

            placed.X = canvas.TranslatePoint(new Point(0, 0), LinesCanvas).X;
            placed.Y = canvas.TranslatePoint(new Point(0, 0), LinesCanvas).Y;
            VM.UpdateLinesForEntity(placed.Entity.Id);

            border.MouseLeftButtonDown += (s, e) =>
            {
                _dragPlaced = placed;
                _dragEntity = null;
                _dragStart = e.GetPosition(null);
            };
            border.MouseMove += (s, e) => TryStartDragPlaced(border, e);
        }
        #endregion

        #region Entity change subscription
        private void SubscribeEntity(ReactorTemperatureEntity entity)
        {
            if (entity == null || _subscribedEntities.Contains(entity)) return;
            entity.PropertyChanged += Entity_PropertyChanged;
            _subscribedEntities.Add(entity);
        }
        private void UnsubscribeEntity(ReactorTemperatureEntity entity)
        {
            if (entity == null) return;
            if (_subscribedEntities.Remove(entity))
            {
                entity.PropertyChanged -= Entity_PropertyChanged;
            }
        }
        private void Entity_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ReactorTemperatureEntity.LastValue) && sender is ReactorTemperatureEntity ent)
            {
                Dispatcher.Invoke(() =>
                {
                    // Find slot and update just that slot
                    var placed = VM?.PlacedEntities.FirstOrDefault(p => p.Entity == ent);
                    if (placed != null && _slotCanvases.TryGetValue(placed.SlotIndex, out var canvas))
                    {
                        UpdateSlotCanvas(canvas, placed);
                    }
                });
            }
        }
        #endregion

        #region Drag logic
        protected override void OnPreviewMouseMove(MouseEventArgs e)
        {
            base.OnPreviewMouseMove(e);
            TryStartDragTree(e);
        }

        private void TryStartDragTree(MouseEventArgs e)
        {
            if (_dragEntity == null || _isDragging) return;
            if (e.LeftButton != MouseButtonState.Pressed) return;
            var pos = e.GetPosition(null);
            if (Math.Abs(pos.X - _dragStart.X) > SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(pos.Y - _dragStart.Y) > SystemParameters.MinimumVerticalDragDistance)
            {
                _isDragging = true;
                DragDrop.DoDragDrop(EntitiesTree, new DataObject(typeof(ReactorTemperatureEntity), _dragEntity), DragDropEffects.Move);
                _isDragging = false;
                _dragEntity = null;
            }
        }

        private void TryStartDragPlaced(Border source, MouseEventArgs e)
        {
            if (_dragPlaced == null || _isDragging) return;
            if (e.LeftButton != MouseButtonState.Pressed) return;
            var pos = e.GetPosition(null);
            if (Math.Abs(pos.X - _dragStart.X) > SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(pos.Y - _dragStart.Y) > SystemParameters.MinimumVerticalDragDistance)
            {
                _isDragging = true;
                DragDrop.DoDragDrop(source, new DataObject("PlacedEntity", _dragPlaced), DragDropEffects.Move);
                _isDragging = false;
                _dragPlaced = null;
            }
        }
        #endregion

        #region Slot events
        private void Slot_DragEnter(object sender, DragEventArgs e)
        {
            if (sender is Canvas c && _canvasBorders.TryGetValue(c, out var border))
                border.BorderBrush = Brushes.DeepSkyBlue;
        }

        private void Slot_DragLeave(object sender, DragEventArgs e)
        {
            if (sender is Canvas c && _canvasBorders.TryGetValue(c, out var border))
                border.BorderBrush = Brushes.DimGray;
        }

        private void Slot_DragOver(object sender, DragEventArgs e)
        {
            if (VM == null)
            {
                e.Effects = DragDropEffects.None;
                return;
            }
            var canvas = (Canvas)sender;
            int slot = (int)canvas.Tag;
            var occupied = VM.PlacedEntities.FirstOrDefault(p => p.SlotIndex == slot);

            bool draggingEntity = e.Data.GetDataPresent(typeof(ReactorTemperatureEntity));
            bool draggingPlaced = e.Data.GetDataPresent("PlacedEntity");

            if (!draggingEntity && !draggingPlaced)
            {
                e.Effects = DragDropEffects.None;
            }
            else
            {
                ReactorTemperatureEntity incoming = null;
                if (draggingEntity) incoming = (ReactorTemperatureEntity)e.Data.GetData(typeof(ReactorTemperatureEntity));
                else if (draggingPlaced) incoming = ((PlacedEntity)e.Data.GetData("PlacedEntity")).Entity;

                if (occupied != null && occupied.Entity != incoming)
                {
                    e.Effects = DragDropEffects.None;
                    if (_canvasBorders.TryGetValue(canvas, out var border)) border.BorderBrush = Brushes.IndianRed;
                }
                else
                {
                    e.Effects = DragDropEffects.Move;
                    if (_canvasBorders.TryGetValue(canvas, out var border)) border.BorderBrush = Brushes.DeepSkyBlue;
                }
            }
            e.Handled = true;
        }

        private void Slot_Drop(object sender, DragEventArgs e)
        {
            if (VM == null) return;
            var canvas = (Canvas)sender;
            int slot = (int)canvas.Tag;
            if (_canvasBorders.TryGetValue(canvas, out var border)) border.BorderBrush = Brushes.DimGray;

            if (e.Data.GetDataPresent(typeof(ReactorTemperatureEntity)))
            {
                var entity = (ReactorTemperatureEntity)e.Data.GetData(typeof(ReactorTemperatureEntity));
                VM.PlaceEntity(entity, slot, 0, 0);
            }
            else if (e.Data.GetDataPresent("PlacedEntity"))
            {
                var placed = (PlacedEntity)e.Data.GetData("PlacedEntity");
                VM.PlaceEntity(placed.Entity, slot, 0, 0);
            }
            RefreshAllSlots();
            BuildTree();
        }

        private void Slot_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Right)
            {
                int slot = (int)((Canvas)sender).Tag;
                var placed = VM?.PlacedEntities.FirstOrDefault(p => p.SlotIndex == slot);
                if (placed != null)
                {
                    UnsubscribeEntity(placed.Entity);
                }
                VM?.RemoveEntityFromSlot(slot);
                RefreshAllSlots();
                BuildTree();
            }
        }
        #endregion

        private ImageSource GetImageForType(EntityType type)
        {
            string fileName = type == EntityType.TermoSprega ? "TermoSprega.jpg" : "RTD.jpg";
            try
            {
                var uri = new Uri($"pack://application:,,,/Resources/{fileName}", UriKind.Absolute);
                return new BitmapImage(uri);
            }
            catch
            {
                return null;
            }
        }
    }
}
