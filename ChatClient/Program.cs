using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace ChatClient
{
    class Program
    {
        static TcpClient client;
        static NetworkStream stream;
        static string userName;
        static bool isRunning = true;
        static string serverIP = "127.0.0.1";
        static int serverPort = 8889;

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "Клиент чата";

            ShowWelcomeScreen();

            // Получаем настройки подключения
            GetConnectionSettings();

            // Получаем имя пользователя
            GetUserName();

            // Подключаемся к серверу
            ConnectToServer();
        }

        static void ShowWelcomeScreen()
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("╔══════════════════════════════════════════╗");
            Console.WriteLine("║        КЛИЕНТ ЧАТА (C# Console)        ║");
            Console.WriteLine("╚══════════════════════════════════════════╝");
            Console.ResetColor();
            Console.WriteLine();
        }

        static void GetConnectionSettings()
        {
            Console.WriteLine("══════════════════════════════════════════");
            Console.WriteLine("  НАСТРОЙКА ПОДКЛЮЧЕНИЯ");
            Console.WriteLine("══════════════════════════════════════════");

            Console.Write($"IP сервера [{serverIP}]: ");
            string inputIP = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(inputIP))
                serverIP = inputIP;

            Console.Write($"Порт сервера [{serverPort}]: ");
            string inputPort = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(inputPort) && int.TryParse(inputPort, out int port))
                serverPort = port;

            Console.WriteLine();
        }

        static void GetUserName()
        {
            Console.Write("Введите ваше имя: ");
            userName = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(userName))
                userName = $"Гость_{new Random().Next(1000, 9999)}";

            Console.WriteLine();
        }

        static void ConnectToServer()
        {
            int attempt = 1;
            const int maxAttempts = 3;

            while (attempt <= maxAttempts && isRunning)
            {
                try
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"Попытка подключения {attempt}/{maxAttempts}...");
                    Console.ResetColor();
                    Console.WriteLine($"Сервер: {serverIP}:{serverPort}");
                    Console.WriteLine();

                    // Создаем и подключаем клиента
                    client = new TcpClient();

                    // Устанавливаем таймаут подключения (5 секунд)
                    IAsyncResult result = client.BeginConnect(serverIP, serverPort, null, null);
                    bool success = result.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(5));

                    if (!success)
                    {
                        throw new SocketException(10060); // Таймаут
                    }

                    client.EndConnect(result);
                    stream = client.GetStream();

                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine("╔══════════════════════════════════════════╗");
                    Console.WriteLine("║        ✅ ПОДКЛЮЧЕНИЕ УСПЕШНО!        ║");
                    Console.WriteLine("╚══════════════════════════════════════════╝");
                    Console.ResetColor();

                    Console.WriteLine($"👤 Ваше имя: {userName}");
                    Console.WriteLine($"📍 Сервер: {serverIP}:{serverPort}");
                    Console.WriteLine();
                    Console.WriteLine("══════════════════════════════════════════");
                    Console.WriteLine("  КОМАНДЫ ЧАТА:");
                    Console.WriteLine("  /exit   - выход из чата");
                    Console.WriteLine("  /users  - список пользователей");
                    Console.WriteLine("  /clear  - очистить экран");
                    Console.WriteLine("══════════════════════════════════════════");
                    Console.WriteLine();

                    // Отправляем имя серверу
                    byte[] nameData = Encoding.UTF8.GetBytes(userName);
                    stream.Write(nameData, 0, nameData.Length);

                    // Запускаем поток для приема сообщений
                    Thread receiveThread = new Thread(ReceiveMessages);
                    receiveThread.IsBackground = true;
                    receiveThread.Start();

                    // Основной цикл отправки сообщений
                    SendMessages();

                    return; // Успешное подключение, выходим
                }
                catch (SocketException sockEx)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"❌ Ошибка сети: {GetSocketErrorText(sockEx.SocketErrorCode)}");
                    Console.ResetColor();
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"❌ Ошибка: {ex.Message}");
                    Console.ResetColor();
                }

                if (attempt < maxAttempts)
                {
                    Console.WriteLine();
                    Console.WriteLine($"Повторная попытка через 3 секунды...");
                    Thread.Sleep(3000);
                    Console.Clear();
                    ShowWelcomeScreen();
                    Console.WriteLine($"Предыдущая ошибка подключения. Попытка {attempt + 1}/{maxAttempts}");
                    Console.WriteLine();
                }

                attempt++;
            }

            // Если не удалось подключиться после всех попыток
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\n╔══════════════════════════════════════════╗");
            Console.WriteLine("║  НЕ УДАЛОСЬ ПОДКЛЮЧИТЬСЯ К СЕРВЕРУ!  ║");
            Console.WriteLine("╚══════════════════════════════════════════╝");
            Console.ResetColor();

            Console.WriteLine("\nВозможные причины:");
            Console.WriteLine("1. Сервер не запущен");
            Console.WriteLine("2. Неправильный IP или порт");
            Console.WriteLine("3. Брандмауэр блокирует подключение");
            Console.WriteLine("4. Сервер работает на другом порту");

            Console.WriteLine("\nРешение:");
            Console.WriteLine("1. Запустите ChatServer.exe перед клиентом");
            Console.WriteLine("2. Убедитесь, что порт 8889 свободен");
            Console.WriteLine("3. Проверьте IP адрес сервера");

            Console.WriteLine("\nНажмите любую клавишу для выхода...");
            Console.ReadKey();
        }

        static string GetSocketErrorText(SocketError error)
        {
            return error switch
            {
                SocketError.ConnectionRefused => "Сервер отверг подключение. Убедитесь, что сервер запущен.",
                SocketError.TimedOut => "Таймаут подключения. Сервер не отвечает.",
                SocketError.HostNotFound => "Хост не найден. Проверьте IP адрес.",
                SocketError.NetworkUnreachable => "Сеть недоступна.",
                SocketError.ConnectionAborted => "Подключение прервано.",
                SocketError.ConnectionReset => "Соединение разорвано сервером.",
                _ => $"Код ошибки: {(int)error}"
            };
        }

        static void ReceiveMessages()
        {
            byte[] buffer = new byte[4096];

            try
            {
                while (isRunning)
                {
                    int bytesRead = stream.Read(buffer, 0, buffer.Length);
                    if (bytesRead == 0)
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine("\n⚠️ Сервер разорвал соединение");
                        Console.ResetColor();
                        break;
                    }

                    string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                    // Определяем цвет сообщения
                    if (message.Contains("Система:") || message.Contains("📢"))
                    {
                        Console.ForegroundColor = ConsoleColor.Yellow;
                    }
                    else if (message.Contains(userName + ":"))
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                    }
                    else
                    {
                        Console.ForegroundColor = ConsoleColor.Cyan;
                    }

                    Console.WriteLine(message);
                    Console.ResetColor();
                }
            }
            catch (Exception)
            {
                if (isRunning)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("\n❌ Соединение с сервером потеряно");
                    Console.ResetColor();
                }
            }
            finally
            {
                isRunning = false;
            }
        }

        static void SendMessages()
        {
            try
            {
                while (isRunning)
                {
                    // Вывод приглашения для ввода
                    Console.ForegroundColor = ConsoleColor.White;
                    Console.Write($"{userName}> ");
                    Console.ResetColor();

                    string message = Console.ReadLine();

                    if (string.IsNullOrWhiteSpace(message))
                        continue;

                    if (message.ToLower() == "/exit" || message.ToLower() == "/quit")
                    {
                        Console.WriteLine("Выход из чата...");
                        byte[] exitCommand = Encoding.UTF8.GetBytes("/quit");
                        stream.Write(exitCommand, 0, exitCommand.Length);
                        break;
                    }
                    else if (message.ToLower() == "/clear")
                    {
                        Console.Clear();
                        ShowWelcomeScreen();
                        Console.WriteLine("Экран очищен. Продолжайте общение.");
                        Console.WriteLine();
                        continue;
                    }
                    else if (message.ToLower() == "/users")
                    {
                        Console.WriteLine("Запрос списка пользователей...");
                        byte[] usersCommand = Encoding.UTF8.GetBytes("/users");
                        stream.Write(usersCommand, 0, usersCommand.Length);
                        continue;
                    }
                    else if (message.ToLower() == "/help")
                    {
                        ShowHelp();
                        continue;
                    }

                    // Отправляем сообщение
                    byte[] data = Encoding.UTF8.GetBytes(message);
                    stream.Write(data, 0, data.Length);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка отправки: {ex.Message}");
            }
            finally
            {
                isRunning = false;
                try
                {
                    stream?.Close();
                    client?.Close();
                }
                catch { }

                Console.WriteLine("Нажмите любую клавишу для выхода...");
                Console.ReadKey();
            }
        }

        static void ShowHelp()
        {
            Console.WriteLine("\n══════════════════════════════════════════");
            Console.WriteLine("  СПРАВКА ПО КОМАНДАМ");
            Console.WriteLine("══════════════════════════════════════════");
            Console.WriteLine("  /exit, /quit - выход из чата");
            Console.WriteLine("  /users       - список пользователей");
            Console.WriteLine("  /clear       - очистить экран");
            Console.WriteLine("  /help        - эта справка");
            Console.WriteLine("══════════════════════════════════════════\n");
        }
    }
}