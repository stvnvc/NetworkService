using NetworkService.Helpers;
using NetworkService.Model;
using System.Collections.ObjectModel;

namespace NetworkService.ViewModel
{
    public class HomeViewModel : BindableBase
    {
        private readonly ObservableCollection<ReactorTemperatureEntity> _entities;

        public HomeViewModel(ObservableCollection<ReactorTemperatureEntity> entities)
        {
            _entities = entities;
        }

        public ObservableCollection<ReactorTemperatureEntity> Entities => _entities;
    }
}
