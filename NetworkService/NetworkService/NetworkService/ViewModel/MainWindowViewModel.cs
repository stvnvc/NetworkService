using NetworkService.Commands;
using NetworkService.Helpers;
using NetworkService.Model;
using NetworkService.Services;
using System;
using System.Collections.ObjectModel;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Windows;

namespace NetworkService.ViewModel
{
    public class MainWindowViewModel : BindableBase
    {
        public ObservableCollection<ReactorTemperatureEntity> Entities { get; set; }

        public MainWindowViewModel()
        {
            Entities = new ObservableCollection<ReactorTemperatureEntity>();
            LoadInitialEntities();
            // Logujemo pocetne vrednosti svih entiteta
            foreach (var e in Entities)
            {
                LoggingService.LogMeasurement(e.Id, e.LastValue);
            }
            createListener();
            NavCommand = new MyICommand<string>(OnNav);
            UndoCommand = new MyICommand<object>(_ => OnUndo()); //uvek omoguceno
            CurrentViewModel = new HomeViewModel(Entities);
        }

        private void OnUndo()
        {
            if (UndoService.Instance.CanUndo)
            {
                UndoService.Instance.Undo();
            }
        }

        public MyICommand<object> UndoCommand { get; }

        private void LoadInitialEntities()
        {
            Entities.Add(new ReactorTemperatureEntity { Id = 0, Name = "Reaktor A-1", Type = EntityType.RTD, LastValue = 300 });
            Entities.Add(new ReactorTemperatureEntity { Id = 1, Name = "Reaktor A-2", Type = EntityType.TermoSprega, LastValue = 315 });
            Entities.Add(new ReactorTemperatureEntity { Id = 2, Name = "Reaktor B-1", Type = EntityType.RTD, LastValue = 288 });
        }

        private void createListener()
        {
            var tcp = new TcpListener(IPAddress.Any, 25675);
            tcp.Start();

            var listeningThread = new Thread(() =>
            {
                while (true)
                {
                    var tcpClient = tcp.AcceptTcpClient();
                    ThreadPool.QueueUserWorkItem(param =>
                    {
                        NetworkStream stream = tcpClient.GetStream();
                        string incomming;
                        byte[] bytes = new byte[1024];
                        int i = stream.Read(bytes, 0, bytes.Length);
                        incomming = System.Text.Encoding.ASCII.GetString(bytes, 0, i);

                        if (incomming.Equals("Need object count"))
                        {
                            Byte[] data = System.Text.Encoding.ASCII.GetBytes(Entities.Count.ToString());
                            stream.Write(data, 0, data.Length);
                        }
                        else
                        {
                            try
                            {
                                string[] parts = incomming.Split('_', ':');
                                if (parts.Length == 3 && parts[0] == "Entitet")
                                {
                                    int index = int.Parse(parts[1]) - 1;
                                    double value = double.Parse(parts[2]);
                                    Application.Current.Dispatcher.Invoke(() =>
                                    {
                                        if (index >= 0 && index < Entities.Count)
                                        {
                                            Entities[index].LastValue = value;
                                            LoggingService.LogMeasurement(Entities[index].Id, value);
                                        }
                                    });
                                }
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine("Error processing message: " + ex.Message);
                            }
                        }
                    }, null);
                }
            });

            listeningThread.IsBackground = true;
            listeningThread.Start();
        }

        private BindableBase _currentViewModel;
        public BindableBase CurrentViewModel
        {
            get => _currentViewModel;
            set { _currentViewModel = value; OnPropertyChanged(); }
        }

        public MyICommand<string> NavCommand { get; private set; }

        private void OnNav(string destination)
        {
            if (destination == "Undo")
            {
                OnUndo();
                return;
            }

            var previousVm = CurrentViewModel; // prethodni dogadjaji za undo
            BindableBase nextVm = null;
            switch (destination)
            {
                case "Home":
                    nextVm = new HomeViewModel(Entities);
                    break;
                case "NetworkEntities":
                    nextVm = new NetworkEntitiesViewModel(Entities);
                    break;
                case "NetworkDisplay":
                    nextVm = new NetworkDisplayViewModel(Entities);
                    break;
                case "MeasurementGraph":
                    nextVm = new MeasurementGraphViewModel(Entities);
                    break;
                default:
                    return;
            }

            CurrentViewModel = nextVm;
            // undo za navigaciju
            UndoService.Instance.RegisterUndo(() =>
            {
                CurrentViewModel = previousVm;
            });
        }
    }
}
