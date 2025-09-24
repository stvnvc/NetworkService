using System;
using System.Collections.ObjectModel;
using System.Linq;
using NetworkService.Helpers;
using NetworkService.Model;
using NetworkService.Commands;
using System.Windows;
using System.Collections.Generic;

namespace NetworkService.ViewModel
{
    public class NetworkDisplayViewModel : BindableBase
    {
        private const double MinValid = 250;
        private const double MaxValid = 350;

        private readonly ObservableCollection<ReactorTemperatureEntity> _allEntities;

        public ObservableCollection<ReactorTemperatureEntity> AvailableEntities { get; } = new ObservableCollection<ReactorTemperatureEntity>();
        public ObservableCollection<PlacedEntity> PlacedEntities { get; } = new ObservableCollection<PlacedEntity>();

        public ObservableCollection<ConnectionLine> ConnectionLines { get; } = new ObservableCollection<ConnectionLine>();

        public MyICommand<object> ClearAllCommand { get; }

        public NetworkDisplayViewModel(ObservableCollection<ReactorTemperatureEntity> entities)
        {
            _allEntities = entities;
            foreach (var e in entities)
            {
                AvailableEntities.Add(e);
            }

            ClearAllCommand = new MyICommand<object>(_ => ClearAll());
        }

        public void PlaceEntity(ReactorTemperatureEntity entity, int slotIndex, double x, double y)
        {
            if (entity == null) return;
            // Ne stavljaj entitet ako je slot zauzet drugim entitetom
            if (PlacedEntities.Any(p => p.SlotIndex == slotIndex) && !PlacedEntities.Any(p => p.SlotIndex == slotIndex && p.Entity == entity))
            {
                return; // zauzet slot
            }

            var existingPlacement = PlacedEntities.FirstOrDefault(p => p.Entity == entity);
            if (existingPlacement == null)
            {
                AvailableEntities.Remove(entity);
                PlacedEntities.Add(new PlacedEntity { Entity = entity, SlotIndex = slotIndex, X = x, Y = y });
            }
            else
            {
                existingPlacement.SlotIndex = slotIndex;
                existingPlacement.X = x;
                existingPlacement.Y = y;
            }
            UpdateLinesForEntity(entity.Id);
            RebuildAutoConnections();
        }

        public void RemoveEntityFromSlot(int slotIndex)
        {
            var placed = PlacedEntities.FirstOrDefault(p => p.SlotIndex == slotIndex);
            if (placed != null)
            {
                RemovePlacedEntity(placed);
            }
        }

        public void RemoveEntity(ReactorTemperatureEntity entity)
        {
            if (entity == null) return;
            var placed = PlacedEntities.FirstOrDefault(p => p.Entity == entity);
            if (placed != null)
            {
                RemovePlacedEntity(placed);
            }
        }

        private void RemovePlacedEntity(PlacedEntity placed)
        {
            // Sklanjamo sve linije koje ukljucuju ovaj entitet
            for (int i = ConnectionLines.Count - 1; i >= 0; i--)
            {
                if (ConnectionLines[i].Involves(placed.Entity.Id)) ConnectionLines.RemoveAt(i);
            }
            PlacedEntities.Remove(placed);
            if (!AvailableEntities.Contains(placed.Entity))
            {
                AvailableEntities.Add(placed.Entity);
            }
            RebuildAutoConnections();
        }

        // Automatsko povezivanje linija
        private void RebuildAutoConnections()
        {
            ConnectionLines.Clear();
            for (int i = 0; i < PlacedEntities.Count; i++)
            {
                for (int j = i + 1; j < PlacedEntities.Count; j++)
                {
                    var a = PlacedEntities[i];
                    var b = PlacedEntities[j];
                    ConnectionLines.Add(new ConnectionLine(a.Entity.Id, b.Entity.Id, a, b));
                }
            }
        }

        public void TryConnect(int firstEntityId, int secondEntityId)
        {
            if (firstEntityId == secondEntityId) return;
            if (ConnectionLines.Any(l => l.Connects(firstEntityId, secondEntityId))) return;
            var a = PlacedEntities.FirstOrDefault(p => p.Entity.Id == firstEntityId);
            var b = PlacedEntities.FirstOrDefault(p => p.Entity.Id == secondEntityId);
            if (a == null || b == null) return;
            ConnectionLines.Add(new ConnectionLine(a.Entity.Id, b.Entity.Id, a, b));
        }

        public void UpdateLinesForEntity(int entityId)
        {
            foreach (var line in ConnectionLines.Where(l => l.Involves(entityId)))
            {
                line.Refresh();
            }
        }

        public bool IsValueOutOfRange(double value) => value < MinValid || value > MaxValid;

        private void ClearAll()
        {
            foreach (var p in PlacedEntities.ToList())
            {
                if (!AvailableEntities.Contains(p.Entity))
                    AvailableEntities.Add(p.Entity);
            }
            PlacedEntities.Clear();
            ConnectionLines.Clear();
        }
    }

    public class PlacedEntity : BindableBase
    {
        private double _x;
        private double _y;
        private int _slotIndex;
        public ReactorTemperatureEntity Entity { get; set; }
        public int SlotIndex { get => _slotIndex; set { _slotIndex = value; OnPropertyChanged(); } }
        public double X { get => _x; set { _x = value; OnPropertyChanged(); } }
        public double Y { get => _y; set { _y = value; OnPropertyChanged(); } }
    }

    public class ConnectionLine : BindableBase
    {
        public int A { get; }
        public int B { get; }
        private PlacedEntity _pa;
        private PlacedEntity _pb;

        private double _x1; public double X1 { get => _x1; set { _x1 = value; OnPropertyChanged(); } }
        private double _y1; public double Y1 { get => _y1; set { _y1 = value; OnPropertyChanged(); } }
        private double _x2; public double X2 { get => _x2; set { _x2 = value; OnPropertyChanged(); } }
        private double _y2; public double Y2 { get => _y2; set { _y2 = value; OnPropertyChanged(); } }

        public ConnectionLine(int a, int b, PlacedEntity pa, PlacedEntity pb)
        {
            A = a; B = b; _pa = pa; _pb = pb;
            Refresh();
            // Apdejtujemo poziciju linije kad se pomeri bilo koji od entiteta
            _pa.PropertyChanged += (_, __) => Refresh();
            _pb.PropertyChanged += (_, __) => Refresh();
            _pa.Entity.PropertyChanged += (_, __) => Refresh();
            _pb.Entity.PropertyChanged += (_, __) => Refresh();
        }

        public bool Connects(int first, int second) => (A == first && B == second) || (A == second && B == first);
        public bool Involves(int id) => A == id || B == id;
        public void Refresh()
        {
            X1 = _pa.X + 40; // procena
            Y1 = _pa.Y + 40;
            X2 = _pb.X + 40;
            Y2 = _pb.Y + 40;
        }
    }
}
