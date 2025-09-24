using NetworkService.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NetworkService.Model
{
    public class ReactorTemperatureEntity : BindableBase
    {
        private int _id;
        private string _name;
        private EntityType _type;
        private double _lastValue;

        public int Id
        {
            get => _id;
            set
            {
                _id = value;
                OnPropertyChanged();
            }
        }

        public string Name
        {
            get => _name;
            set
            {
                _name = value;
                OnPropertyChanged();
            }
        }

        public EntityType Type
        {
            get => _type;
            set
            {
                _type = value;
                OnPropertyChanged();
            }
        }

        public double LastValue
        {
            get => _lastValue;
            set
            {
                _lastValue = value;
                OnPropertyChanged();
            }
        }
    }
}
