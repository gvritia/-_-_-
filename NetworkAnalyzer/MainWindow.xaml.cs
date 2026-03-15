using System;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;

namespace NetworkAnalyzer
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        // Загрузка списка интерфейсов при запуске
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // ФРАГМЕНТ ИЗ ФАЙЛА (страница 7)
            NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();
            InterfacesListBox.ItemsSource = interfaces;
        }

        // Обработчик выбора интерфейса — используем фрагменты страниц 7, 8, 9
        private void InterfacesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // ФРАГМЕНТ ИЗ ФАЙЛА (страница 17)
            var selected = InterfacesListBox.SelectedItem as NetworkInterface;
            if (selected == null) return;

            string details = $"Название: {selected.Name}\n" +
                             $"Описание: {selected.Description}\n" +
                             $"Состояние: {selected.OperationalStatus}\n" +
                             $"Скорость: {selected.Speed} бит/с\n" +
                             $"Тип интерфейса: {selected.NetworkInterfaceType}\n";

            // MAC-адрес (фрагмент страницы 9)
            PhysicalAddress macAddr = selected.GetPhysicalAddress();
            string mac = string.Join(":", macAddr.GetAddressBytes()
                .Select(b => b.ToString("X2")));
            details += $"MAC-адрес: {mac}\n";

            // IP-адрес и маска подсети (фрагмент страницы 8)
            var ipProps = selected.GetIPProperties();
            foreach (UnicastIPAddressInformation addr in ipProps.UnicastAddresses)
            {
                if (addr.Address.AddressFamily == AddressFamily.InterNetwork) // только IPv4
                {
                    string ip = addr.Address.ToString();
                    string mask = addr.IPv4Mask.ToString();
                    details += $"IP-адрес: {ip}\nМаска подсети: {mask}\n";
                    break;
                }
            }

            InterfaceDetailsText.Text = details;
        }

        // Анализ URL — используем фрагменты страниц 11, 13, 15
        private void AnalyzeUrl_Click(object sender, RoutedEventArgs e)
        {
            string url = UrlTextBox.Text.Trim();
            if (string.IsNullOrEmpty(url))
            {
                ResultsText.Text = "Введите URL!";
                return;
            }

            try
            {
                // ФРАГМЕНТ ИЗ ФАЙЛА (страница 11) — парсинг Uri
                Uri uri = new Uri(url);

                string result = $"Схема (протокол): {uri.Scheme}\n" +
                                $"Хост: {uri.Host}\n" +
                                $"Порт: {uri.Port}\n" +
                                $"Путь: {uri.AbsolutePath}\n" +
                                $"Параметры запроса: {uri.Query}\n" +
                                $"Фрагмент: {uri.Fragment}\n\n";

                // Ping (фрагмент страницы 13)
                try
                {
                    Ping ping = new Ping();
                    PingReply reply = ping.Send(uri.Host);
                    bool isAvailable = reply.Status == IPStatus.Success;
                    result += $"Ping: {(isAvailable ? "✅ Доступен" : "❌ Недоступен")}\n";
                }
                catch { result += "Ping: ошибка (возможно, сервер блокирует ICMP)\n"; }

                // DNS (фрагмент страницы 13)
                try
                {
                    IPHostEntry entry = Dns.GetHostEntry(uri.Host);
                    result += "DNS IP-адреса:\n";
                    foreach (var addr in entry.AddressList)
                        result += $" • {addr}\n";
                }
                catch { result += "DNS: не удалось получить\n"; }

                // Определение типа адреса (фрагмент страницы 15)
                if (IPAddress.TryParse(uri.Host, out IPAddress ip))
                {
                    bool isLoopback = IPAddress.IsLoopback(ip);
                    bool isLocal = ip.ToString().StartsWith("192.168.") ||
                                   ip.ToString().StartsWith("10.");
                    string type = isLoopback ? "Loopback (сам компьютер)" :
                                  isLocal ? "Локальный (домашняя/офисная сеть)" :
                                  "Публичный";
                    result += $"\nТип адреса: {type}";
                }
                else
                {
                    result += "\nТип адреса: публичный (доменное имя)";
                }

                ResultsText.Text = result;

                // Сохранение истории
                HistoryListBox.Items.Add($"{DateTime.Now:HH:mm:ss} — {url}");
            }
            catch (UriFormatException ex)
            {
                ResultsText.Text = "Ошибка формата URL: " + ex.Message;
            }
            catch (Exception ex)
            {
                ResultsText.Text = "Ошибка: " + ex.Message;
            }
        }
    }
}