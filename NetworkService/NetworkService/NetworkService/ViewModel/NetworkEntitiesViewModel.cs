using NetworkService.Commands;
using NetworkService.Helpers;
using NetworkService.Model;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using NetworkService.Services;

namespace NetworkService.ViewModel
{
    public class NetworkEntitiesViewModel : ValidationBase
    {
        public ObservableCollection<ReactorTemperatureEntity> Entities { get; }

        private ICollectionView _entitiesView;
        public ICollectionView EntitiesView
        {
            get => _entitiesView;
            private set { _entitiesView = value; OnPropertyChanged(); }
        }

        // Filteri
        public Array Types { get; } = Enum.GetValues(typeof(EntityType));

        private EntityType? _selectedType;
        public EntityType? SelectedType
        {
            get => _selectedType;
            set { _selectedType = value; OnPropertyChanged(); ApplyFilter(); }
        }

        private string _idFilterText;
        public string IdFilterText
        {
            get => _idFilterText;
            set { _idFilterText = value; OnPropertyChanged(); ApplyFilter(); }
        }

        // tokeni: "lt", "gt", "eq"
        private string _idOperator = "eq";
        public string IdOperator
        {
            get => _idOperator;
            set
            {
                if (_idOperator == value) return;
                _idOperator = value;
                OnPropertyChanged();
                // notify boolean wrappers 
                OnPropertyChanged(nameof(IsOpLt));
                OnPropertyChanged(nameof(IsOpGt));
                OnPropertyChanged(nameof(IsOpEq));
                ApplyFilter();
            }
        }

        public bool IsOpLt
        {
            get => IdOperator == "lt";
            set { if (value) IdOperator = "lt"; }
        }
        public bool IsOpGt
        {
            get => IdOperator == "gt";
            set { if (value) IdOperator = "gt"; }
        }
        public bool IsOpEq
        {
            get => IdOperator == "eq";
            set { if (value) IdOperator = "eq"; }
        }

        // Form polja
        private int _formId;
        public int FormId
        {
            get => _formId;
            set { _formId = value; OnPropertyChanged(); ValidateFormId(); }
        }

        private string _formName;
        public string FormName
        {
            get => _formName;
            set { _formName = value; OnPropertyChanged(); ValidateFormName(); }
        }

        private EntityType? _formType;
        public EntityType? FormType
        {
            get => _formType;
            set { _formType = value; OnPropertyChanged(); ValidateFormType(); }
        }

        private ReactorTemperatureEntity _selectedEntity;
        public ReactorTemperatureEntity SelectedEntity
        {
            get => _selectedEntity;
            set { _selectedEntity = value; OnPropertyChanged(); LoadFormFromSelected(); CommandManager.InvalidateRequerySuggested(); }
        }

        // Komande
        public MyICommand<object> AddOrUpdateCommand { get; }
        public MyICommand<object> DeleteCommand { get; }
        public MyICommand<object> ClearFilterCommand { get; }
        public MyICommand<object> ClearFormCommand { get; }

        public NetworkEntitiesViewModel(ObservableCollection<ReactorTemperatureEntity> entities)
        {
            Entities = entities;
            EntitiesView = CollectionViewSource.GetDefaultView(Entities);
            EntitiesView.Filter = FilterPredicate;

            AddOrUpdateCommand = new MyICommand<object>(_ => OnAddOrUpdate(), _ => CanAddOrUpdate());
            DeleteCommand = new MyICommand<object>(_ => OnDelete(), _ => CanDelete());
            ClearFilterCommand = new MyICommand<object>(_ => OnClearFilter());
            ClearFormCommand = new MyICommand<object>(_ => OnClearForm());
        }

        private void LoadFormFromSelected()
        {
            if (SelectedEntity == null)
                return;

            FormId = SelectedEntity.Id;
            FormName = SelectedEntity.Name;
            FormType = SelectedEntity.Type;
        }

        // Logika za filtriranje
        private void ApplyFilter()
        {
            if (EntitiesView != null) EntitiesView.Refresh();
        }

        private bool FilterPredicate(object obj)
        {
            var e = obj as ReactorTemperatureEntity;
            if (e == null) return false;

            // Type filter
            if (SelectedType.HasValue && e.Type != SelectedType.Value)
                return false;

            // ID filter
            int idFilter;
            if (!string.IsNullOrWhiteSpace(IdFilterText) && int.TryParse(IdFilterText, out idFilter))
            {
                switch (IdOperator)
                {
                    case "lt":
                        if (!(e.Id < idFilter)) return false;
                        break;
                    case "gt":
                        if (!(e.Id > idFilter)) return false;
                        break;
                    default: // eq
                        if (e.Id != idFilter) return false;
                        break;
                }
            }

            return true;
        }

        private void OnClearFilter()
        {
            SelectedType = null;
            IdFilterText = string.Empty;
            IdOperator = "eq";
            ApplyFilter();
        }

        // Form validacija
        private void ValidateFormId()
        {
            ClearErrors(nameof(FormId));
            if (FormId < 0)
            {
                AddError(nameof(FormId), "ID must be zero or a positive number.");
            }
            else if (Entities.Any(x => x.Id == FormId && (SelectedEntity == null || x != SelectedEntity)))
            {
                AddError(nameof(FormId), "ID must be unique.");
            }
        }

        private void ValidateFormName()
        {
            ClearErrors(nameof(FormName));
            if (string.IsNullOrWhiteSpace(FormName))
            {
                AddError(nameof(FormName), "Name is required.");
            }
            else if (FormName.Length < 2)
            {
                AddError(nameof(FormName), "Name must be at least 2 characters.");
            }
        }

        private void ValidateFormType()
        {
            ClearErrors(nameof(FormType));
            if (!FormType.HasValue)
            {
                AddError(nameof(FormType), "Type is required.");
            }
        }

        private bool CanAddOrUpdate()
        {
            // Validatcija
            ValidateFormId();
            ValidateFormName();
            ValidateFormType();
            return !HasErrors;
        }

        private void OnAddOrUpdate()
        {
            if (SelectedEntity == null)
            {
                var e = new ReactorTemperatureEntity
                {
                    Id = FormId,
                    Name = FormName,
                    Type = FormType ?? EntityType.RTD,
                    LastValue = 0
                };
                Entities.Add(e);

                // Registruj undo
                UndoService.Instance.RegisterUndo(() =>
                {
                    Entities.Remove(e);
                });

                ShowToast("Entity added successfully.");
            }
            else
            {
                // Prethodna stanja za undo
                var oldId = SelectedEntity.Id;
                var oldName = SelectedEntity.Name;
                var oldType = SelectedEntity.Type;

                SelectedEntity.Id = FormId;
                SelectedEntity.Name = FormName;
                SelectedEntity.Type = FormType ?? SelectedEntity.Type;

                UndoService.Instance.RegisterUndo(() =>
                {
                    SelectedEntity.Id = oldId;
                    SelectedEntity.Name = oldName;
                    SelectedEntity.Type = oldType;
                });

                ShowToast("Entity updated successfully.");
            }

            OnClearForm();
        }

        private bool CanDelete()
        {
            return SelectedEntity != null;
        }

        private void OnDelete()
        {
            if (SelectedEntity == null) return;

            var toDelete = SelectedEntity;
            var result = MessageBox.Show("Are you sure you want to delete the selected entity?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                Entities.Remove(toDelete);
                SelectedEntity = null;

                // Ponovno dodavanje za undo
                UndoService.Instance.RegisterUndo(() =>
                {
                    if (!Entities.Any(x => x.Id == toDelete.Id))
                        Entities.Add(toDelete);
                });

                ShowToast("Entity deleted successfully.");
            }
        }

        private void OnClearForm()
        {
            SelectedEntity = null;
            FormId = 0;
            FormName = string.Empty;
            FormType = null;
        }

        private void ShowToast(string message)
        {
            // Notifikacija u donjem desnom uglu
            Task.Delay(10).ContinueWith(_ =>
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    var toast = new System.Windows.Controls.Border
                    {
                        Background = System.Windows.Media.Brushes.Black,
                        Opacity = 0.8,
                        CornerRadius = new System.Windows.CornerRadius(6),
                        Padding = new Thickness(12),
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Margin = new Thickness(0,0,12,12),
                        Child = new System.Windows.Controls.TextBlock { Text = message, Foreground = System.Windows.Media.Brushes.White }
                    };

                    var window = Application.Current.MainWindow as Window;
                    var root = window.Content as System.Windows.Controls.Grid;
                    if (root == null)
                    {
                        root = new System.Windows.Controls.Grid();
                        var existing = window.Content as UIElement;
                        window.Content = root;
                        if (existing != null) root.Children.Add(existing);
                    }

                    System.Windows.Controls.Grid.SetRowSpan(toast, int.MaxValue);
                    root.Children.Add(toast);

                    var timer = new System.Timers.Timer(1500);
                    timer.Elapsed += (s, e) =>
                    {
                        timer.Stop();
                        Application.Current.Dispatcher.Invoke(() => root.Children.Remove(toast));
                        timer.Dispose();
                    };
                    timer.Start();
                });
            });
        }
    }
}
