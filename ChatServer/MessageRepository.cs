using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ChatServer
{
    // Паттерн Repository для работы с данными
    public class MessageRepository
    {
        private readonly string _logFilePath;
        private readonly object _lockObject = new object();

        public MessageRepository()
        {
            // Создаем папку для логов, если её нет
            string logDirectory = Path.Combine(Directory.GetCurrentDirectory(), "ChatLogs");
            if (!Directory.Exists(logDirectory))
            {
                Directory.CreateDirectory(logDirectory);
            }

            // Файл с текущей датой
            _logFilePath = Path.Combine(logDirectory, $"chat_{DateTime.Now:yyyy-MM-dd}.txt");
        }

        // Сохраняем одно сообщение
        public void SaveMessage(string sender, string message)
        {
            lock (_lockObject)
            {
                string logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {sender} | {message}";

                // Записываем в файл
                File.AppendAllText(_logFilePath, logEntry + Environment.NewLine);

                // Также сохраняем в оперативную память (опционально)
                Console.WriteLine($"[LOG] {logEntry}");
            }
        }

        // Сохраняем системное событие
        public void SaveSystemEvent(string eventDescription)
        {
            SaveMessage("SYSTEM", eventDescription);
        }

        // Получаем историю за сегодня
        public List<string> GetTodayHistory()
        {
            lock (_lockObject)
            {
                if (File.Exists(_logFilePath))
                {
                    return File.ReadAllLines(_logFilePath).ToList();
                }
                return new List<string>();
            }
        }

        // Получаем историю за конкретную дату
        public List<string> GetHistoryByDate(DateTime date)
        {
            string filePath = Path.Combine(
                Path.GetDirectoryName(_logFilePath),
                $"chat_{date:yyyy-MM-dd}.txt"
            );

            if (File.Exists(filePath))
            {
                return File.ReadAllLines(filePath).ToList();
            }
            return new List<string>();
        }

        // Получаем последние N сообщений
        public List<string> GetRecentMessages(int count)
        {
            lock (_lockObject)
            {
                if (File.Exists(_logFilePath))
                {
                    var allLines = File.ReadAllLines(_logFilePath);
                    return allLines.TakeLast(count).ToList();
                }
                return new List<string>();
            }
        }

        // Получаем статистику
        public Dictionary<string, int> GetUserStatistics()
        {
            var statistics = new Dictionary<string, int>();

            lock (_lockObject)
            {
                if (File.Exists(_logFilePath))
                {
                    var lines = File.ReadAllLines(_logFilePath);

                    foreach (var line in lines)
                    {
                        var parts = line.Split('|');
                        if (parts.Length >= 3)
                        {
                            string user = parts[1].Trim();
                            if (statistics.ContainsKey(user))
                            {
                                statistics[user]++;
                            }
                            else
                            {
                                statistics[user] = 1;
                            }
                        }
                    }
                }
            }

            return statistics;
        }
    }
}