using NetworkService.Helpers;
using NetworkService.Model;
using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;

namespace NetworkService.ViewModel
{
    public class MeasurementDataPoint : BindableBase
    {
        private double _value;
        public double Value { get => _value; set { _value = value; OnPropertyChanged(); } }

        private bool _isValid;
        public bool IsValid { get => _isValid; set { _isValid = value; OnPropertyChanged(); } }

        private double _height;
        public double Height { get => _height; set { _height = value; OnPropertyChanged(); } }

        private int _sequence;
        public int Sequence { get => _sequence; set { _sequence = value; OnPropertyChanged(); } }
    }

    public class MeasurementGraphViewModel : BindableBase
    {
        public ObservableCollection<ReactorTemperatureEntity> Entities { get; }
        public ObservableCollection<MeasurementDataPoint> Points { get; } = new ObservableCollection<MeasurementDataPoint>();

        private ReactorTemperatureEntity _selectedEntity;
        public ReactorTemperatureEntity SelectedEntity
        {
            get => _selectedEntity;
            set
            {
                if (_selectedEntity != value)
                {
                    _selectedEntity = value;
                    OnPropertyChanged();
                    LoadLastFiveMeasurements();
                }
            }
        }

        private const double MinDisplayValue = 0;    // baseline
        private const double MaxDisplayValue = 450;  // top scale
        private const double ChartMaxHeight = 207;   // pixels used for scaling so bars align with Y axis labels

        private readonly string _logPath;
        private FileSystemWatcher _watcher;
        private DateTime _lastHandled = DateTime.MinValue;

        public MeasurementGraphViewModel(ObservableCollection<ReactorTemperatureEntity> entities)
        {
            Entities = entities;
            SelectedEntity = Entities.FirstOrDefault();
            _logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Log.txt");
            InitializeWatcher();
        }

        private void InitializeWatcher()
        {
            try
            {
                var dir = Path.GetDirectoryName(_logPath);
                var file = Path.GetFileName(_logPath);
                if (string.IsNullOrEmpty(dir) || string.IsNullOrEmpty(file)) return;
                _watcher = new FileSystemWatcher(dir, file)
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size
                };
                _watcher.Changed += Watcher_Changed;
                _watcher.Created += Watcher_Changed;
                _watcher.EnableRaisingEvents = true;
            }
            catch { }
        }

        private void Watcher_Changed(object sender, FileSystemEventArgs e)
        {
            // prebrzi uzastopni eventi
            var now = DateTime.UtcNow;
            if ((now - _lastHandled).TotalMilliseconds < 100) return;
            _lastHandled = now;

            // Dispatch to UI thread
            Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
            {
                // Osvezi samo ako je izabrani entitet
                LoadLastFiveMeasurements();
            }));
        }

        private void LoadLastFiveMeasurements()
        {
            Points.Clear();
            if (SelectedEntity == null) return;
            if (!File.Exists(_logPath)) return;
            try
            {
                var lines = File.ReadAllLines(_logPath);
                int wantedId = SelectedEntity.Id;
                var recent = lines.Reverse()
                    .Where(l => l.Contains("EntityId=" + wantedId.ToString(CultureInfo.InvariantCulture) + " "))
                    .Select(ParseLine)
                    .Where(dp => dp != null)
                    .Take(5)
                    .ToList();
                int seq = 1;
                foreach (var dp in recent.AsEnumerable().Reverse())
                {
                    dp.Sequence = seq++;
                    Points.Add(dp);
                }
            }
            catch { }
        }

        private MeasurementDataPoint ParseLine(string line)
        {
            try
            {
                var parts = line.Split('|');
                if (parts.Length < 3) return null;
                var entityPart = parts[1].Trim();
                var valuePart = parts[2].Trim();
                if (!entityPart.StartsWith("EntityId=") || !valuePart.StartsWith("Value=")) return null;
                int entityId = int.Parse(entityPart.Substring("EntityId=".Length), CultureInfo.InvariantCulture);
                if (entityId != SelectedEntity.Id) return null;
                double value = double.Parse(valuePart.Substring("Value=".Length), CultureInfo.InvariantCulture);
                bool isValid = value >= 250 && value <= 350;
                double norm = (value - MinDisplayValue) / (MaxDisplayValue - MinDisplayValue);
                if (norm < 0) norm = 0; if (norm > 1) norm = 1;
                double height = norm * ChartMaxHeight;
                return new MeasurementDataPoint { Value = value, IsValid = isValid, Height = height };
            }
            catch { return null; }
        }
    }
}
