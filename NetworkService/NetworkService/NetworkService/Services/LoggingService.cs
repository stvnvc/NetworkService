using System;
using System.Globalization;
using System.IO;

namespace NetworkService.Services
{
    public static class LoggingService
    {
        private static readonly object _sync = new object();
        private static readonly string _logFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Log.txt");

        //Dodaje log u log.txt
        public static void LogMeasurement(int entityId, double value)
        {
            try
            {
                var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
                var line = string.Format(CultureInfo.InvariantCulture, "{0} | EntityId={1} | Value={2}", timestamp, entityId, value);

                lock (_sync)
                {
                    File.AppendAllText(_logFilePath, line + Environment.NewLine);
                }
            }
            catch
            {
                // Ignorišemo greške pri logovanju da ne bismo ometali glavni tok aplikacije
            }
        }
    }
}
