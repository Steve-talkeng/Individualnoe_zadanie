using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace ChatServer
{
    class Program
    {
        static List<TcpClient> clients = new List<TcpClient>();
        static readonly object lockObject = new object();
        static TcpListener server;
        static MessageRepository messageRepository = new MessageRepository();

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            Console.WriteLine("╔══════════════════════════════════════════╗");
            Console.WriteLine("║     СЕРВЕР ЧАТА С ИСТОРИЕЙ             ║");
            Console.WriteLine("╚══════════════════════════════════════════╝");
            Console.WriteLine();

            // Показываем путь к логам
            Console.WriteLine($"📁 Логи сохраняются в: ChatLogs\\");
            Console.WriteLine();

            // Запускаем сервер
            StartServer();
        }

        static void StartServer()
        {
            try
            {
                // Используем порт 8889
                int port = 8889;

                server = new TcpListener(IPAddress.Any, port);
                server.Start();

                Console.WriteLine($"✅ Сервер запущен: {DateTime.Now:HH:mm:ss}");
                Console.WriteLine($"📡 Порт: {port}");
                Console.WriteLine($"📍 IP: {GetLocalIPAddress()}");
                Console.WriteLine($"👥 Ожидание подключений...");
                Console.WriteLine();
                Console.WriteLine("══════════════════════════════════════════");
                Console.WriteLine("  Команды сервера:");
                Console.WriteLine("  /list    - показать всех клиентов");
                Console.WriteLine("  /history - последние 20 сообщений");
                Console.WriteLine("  /stats   - статистика по пользователям");
                Console.WriteLine("  /stop    - остановить сервер");
                Console.WriteLine("══════════════════════════════════════════");
                Console.WriteLine();

                // Запускаем поток для команд сервера
                Thread commandThread = new Thread(ServerCommands);
                commandThread.Start();

                // Бесконечно принимаем клиентов
                while (true)
                {
                    TcpClient client = server.AcceptTcpClient();

                    // Добавляем клиента в список
                    lock (lockObject)
                    {
                        clients.Add(client);
                    }

                    Console.WriteLine($"🔗 Новое подключение: {client.Client.RemoteEndPoint}");
                    Console.WriteLine($"👥 Всего клиентов: {clients.Count}");

                    // Сохраняем в лог
                    messageRepository.SaveSystemEvent($"Подключение: {client.Client.RemoteEndPoint}");

                    // Запускаем поток для обработки клиента
                    Thread clientThread = new Thread(() => HandleClient(client));
                    clientThread.Start();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка сервера: {ex.Message}");
                messageRepository.SaveSystemEvent($"Ошибка сервера: {ex.Message}");
            }
            finally
            {
                server?.Stop();
                Console.WriteLine("Сервер остановлен. Нажмите любую клавишу...");
                Console.ReadKey();
            }
        }

        static void HandleClient(TcpClient client)
        {
            NetworkStream stream = client.GetStream();
            byte[] buffer = new byte[1024];
            string clientName = "Клиент";
            string clientEndpoint = client.Client.RemoteEndPoint.ToString();

            try
            {
                // Получаем имя клиента
                int bytesRead = stream.Read(buffer, 0, buffer.Length);
                clientName = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                // Сохраняем подключение
                messageRepository.SaveSystemEvent($"Пользователь '{clientName}' подключился");

                // Рассылаем всем о новом пользователе
                BroadcastMessage($"📢 {clientName} присоединился к чату!", "Система");
                Console.WriteLine($"👋 [{clientEndpoint}] {clientName} в чате");

                // Основной цикл приема сообщений
                while (true)
                {
                    bytesRead = stream.Read(buffer, 0, buffer.Length);
                    if (bytesRead == 0) break; // Клиент отключился

                    string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                    // Проверяем команды клиента
                    if (message.StartsWith("/"))
                    {
                        if (message.ToLower() == "/quit")
                        {
                            break;
                        }
                    }
                    else
                    {
                        string fullMessage = $"[{DateTime.Now:HH:mm:ss}] {clientName}: {message}";
                        Console.WriteLine(fullMessage);

                        // Сохраняем сообщение
                        messageRepository.SaveMessage(clientName, message);

                        // Отправляем всем
                        BroadcastMessage(message, clientName);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ Ошибка с клиентом {clientName}: {ex.Message}");
                messageRepository.SaveSystemEvent($"Ошибка с клиентом {clientName}: {ex.Message}");
            }
            finally
            {
                // Удаляем клиента
                lock (lockObject)
                {
                    clients.Remove(client);
                }

                Console.WriteLine($"👋 {clientName} покинул чат");
                Console.WriteLine($"👥 Осталось клиентов: {clients.Count}");

                // Сохраняем отключение
                messageRepository.SaveSystemEvent($"Пользователь '{clientName}' отключился");

                // Уведомляем других
                BroadcastMessage($"📢 {clientName} покинул чат", "Система");

                try
                {
                    stream?.Close();
                    client?.Close();
                }
                catch { }
            }
        }

        static void BroadcastMessage(string message, string sender)
        {
            string formattedMessage = $"[{DateTime.Now:HH:mm:ss}] {sender}: {message}";
            byte[] data = Encoding.UTF8.GetBytes(formattedMessage);

            lock (lockObject)
            {
                // Копируем список, чтобы избежать изменений во время итерации
                var clientsCopy = new List<TcpClient>(clients);

                foreach (var client in clientsCopy)
                {
                    try
                    {
                        if (client.Connected)
                        {
                            NetworkStream stream = client.GetStream();
                            stream.Write(data, 0, data.Length);
                        }
                    }
                    catch
                    {
                        // Клиент недоступен
                    }
                }
            }
        }

        static void ServerCommands()
        {
            while (true)
            {
                string command = Console.ReadLine();

                if (command == "/list")
                {
                    lock (lockObject)
                    {
                        Console.WriteLine($"\n=== Список клиентов ({clients.Count}) ===");
                        for (int i = 0; i < clients.Count; i++)
                        {
                            Console.WriteLine($"  {i + 1}. {clients[i].Client.RemoteEndPoint}");
                        }
                        Console.WriteLine("===================================\n");
                    }
                }
                else if (command == "/history")
                {
                    Console.WriteLine("\n=== Последние 20 сообщений ===");
                    var recentMessages = messageRepository.GetRecentMessages(20);
                    foreach (var msg in recentMessages)
                    {
                        Console.WriteLine($"  {msg}");
                    }
                    Console.WriteLine("================================\n");
                }
                else if (command == "/stats")
                {
                    Console.WriteLine("\n=== Статистика чата ===");
                    var stats = messageRepository.GetUserStatistics();
                    foreach (var stat in stats.OrderByDescending(s => s.Value))
                    {
                        Console.WriteLine($"  {stat.Key}: {stat.Value} сообщений");
                    }
                    Console.WriteLine("========================\n");
                }
                else if (command == "/stop")
                {
                    Console.WriteLine("Остановка сервера...");
                    messageRepository.SaveSystemEvent("Сервер остановлен");

                    // Закрываем всех клиентов
                    lock (lockObject)
                    {
                        foreach (var client in clients)
                        {
                            try
                            {
                                client.Close();
                            }
                            catch { }
                        }
                        clients.Clear();
                    }

                    server?.Stop();
                    Environment.Exit(0);
                }
                else if (!string.IsNullOrWhiteSpace(command))
                {
                    BroadcastMessage(command, "Сервер");
                    messageRepository.SaveMessage("Сервер", command);
                }
            }
        }

        // Получает локальный IP адрес
        static string GetLocalIPAddress()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    return ip.ToString();
                }
            }
            return "127.0.0.1";
        }
    }
}