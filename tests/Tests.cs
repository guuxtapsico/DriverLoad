using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DriverLoad
{
    internal static class Tests
    {
        static int checks;
        static void Check(bool value, string description)
        {
            if (!value) throw new Exception(description);
            checks++;
        }

        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                Check(Inventory.Classify("Display", @"PCI\A", new string[0], 0) == Inventory.Video, "Vídeo");
                Check(Inventory.Classify("MEDIA", @"USB\B", new string[0], 0) == Inventory.Audio, "Som USB");
                Check(Inventory.Classify(null, @"PCI\A", new[] { @"PCI\CC_020000" }, 28) == Inventory.Network, "PCI sem classe");
                Check(Inventory.Classify(null, @"PCI\B", new[] { @"PCI\CC_0100" }, 28) == null, "Excluir armazenamento");
                Check(Inventory.Classify("Net", @"SWD\WAN", new string[0], 0) == null, "Excluir miniporta");
                Check(Inventory.Classify("Firmware", @"PCI\C", new[] { @"PCI\CC_030000" }, 28) == null, "Excluir firmware");
                Check(Inventory.Classify(null, @"USB\D", new[] { @"USB\Class_0e" }, 28) == Inventory.Camera, "Câmera sem classe");
                Check(Inventory.Classify("Bluetooth", @"USB\E", new string[0], 0) == Inventory.Radio, "Bluetooth");
                Check(new Device { Code = 22 }.Review && !new Device { Code = 22 }.Missing, "Desativado");
                Check(new Device { BasicDisplay = true }.Review, "Vídeo básico");
                var data = new Inventory { OS = "Windows 11 Home", Cpu = "AMD Ryzen 5 5600", Threads = 12, Cores = 6, Board = "Placa B550" };
                var memory = new Module { Type = 26, Bytes = 8589934592L, Speed = 2666, Configured = 2666, Part = "CMK16GX4M2B3200C16" };
                data.Ram.Add(memory);
                data.Ram.Add(memory);
                Check(data.RamSize == "16 GB DDR4" && data.RamRate == 2666, "Capacidade e taxa");
                Check(data.Suggestions().Single().Target == 3200, "Modelo com perfil superior");
                Check(new Module { Part = "AX4U32008G16A-BBK20" }.ModelRate == 3200, "XPG");
                Check(new Module { Part = "KF560C36BBEK2-32" }.ModelRate == 6000, "Kingston DDR5");
                memory.Configured = 3200;
                Check(data.Suggestions().Count == 0, "Taxa correta");
                memory.Configured = 3199;
                Check(data.Suggestions().Count == 0, "Tolerância de arredondamento");
                memory.Configured = 0;
                Check(data.Suggestions().Count == 0, "Taxa ausente");
                memory.Configured = 2666;
                data.Ram.Add(new Module { Type = 26, Speed = 2666, Configured = 2666 });
                Check(data.Suggestions().Count == 0, "Limite do módulo mais lento");
                data.Ram.RemoveAt(2);
                var gpu = new Device { Category = Inventory.Video, Name = "NVIDIA GeForce RTX 4060", Version = "32.0.15.7628", Ids = new[] { @"PCI\DEMO" } };
                data.Devices.Add(gpu);
                data.Devices.Add(new Device { Category = Inventory.Network, Name = "Controlador de rede", Code = 28 });
                data.Devices.Add(new Device { Category = Inventory.Audio, Name = "Realtek High Definition Audio", Version = "6.0.9710.1" });
                data.Devices.Add(new Device { Category = Inventory.Radio, Name = "Intel Wireless Bluetooth", Version = "23.90.0.8" });
                data.Devices.Add(new Device { Category = Inventory.Camera, Name = "USB HD Camera", Version = "10.0.26100.1" });
                var catalog = new Catalog();
                var offer = Catalog.ReadOffer(new { Type = 2, IsHidden = false, IsInstalled = false,
                    DriverClass = "Display", Title = "NVIDIA • Display", DriverModel = gpu.Name, DriverHardwareID = @"pci\demo",
                    BrowseOnly = true, DriverVerDate = new DateTime(2025, 9, 1), Identity = new { UpdateID = Guid.Empty.ToString(), RevisionNumber = 4 } });
                Check(offer.Optional && offer.Key.EndsWith(":4"), "Metadados");
                Check(Catalog.ReadOffer(new { Type = 1 }) == null, "Excluir software");
                Check(Catalog.ReadOffer(new { Type = 2, IsHidden = false, IsInstalled = false, DriverClass = "System" }) == null, "Excluir sistema");
                Check(offer.FindDevice(data.Devices) == gpu, "ID completo");
                Check(offer.FindDevice(new[] { gpu, gpu }) == null, "Sem associação ambígua");
                Check(offer.FindDevice(new[] { new Device { Category = Inventory.Video, Ids = new[] { @"PCI\DEMO_2" } } }) == null, "Ignorar prefixos");
                catalog.Offers.Add(offer);

                var agent = new SimulatedAgent { DriverClass = "Display" };
                Check(agent.Blocked(2), "Ignorar revisão diferente");
                Check(agent.Run(false, 1) == 1223 && !agent.IsDownloaded, "Recusa de licença");
                agent.DownloadError = true;
                Check(agent.Blocked(1), "Falha no download impede instalação");
                agent.DownloadError = false;
                Check(agent.Run(false, 1) == 0 && agent.IsInstalled, "Atualizar sem nova confirmação");
                Check(agent.Blocked(1), "Não reinstalar");
                Check(new SimulatedAgent { DriverClass = "Firmware" }.Blocked(1), "Bloquear firmware");
                Check(new SimulatedAgent { DriverClass = "MEDIA", RebootRequired = true }.Run(true, 1) == 3010, "Reinício pendente");
                new Application();
                var dash = new Dashboard();
                dash.Report(data, catalog, true);
                var window = dash.Window;
                var rows = (StackPanel)window.FindName("Rows");
                Check(rows.Children.OfType<DockPanel>().Count() == 5, "Todos");
                Check(rows.Children.OfType<DockPanel>().SelectMany(x => x.Children.OfType<Button>()).Count(b => (b.Content as string) == "Atualizar") == 1, "Atualizar direto");
                Render((FrameworkElement)window.Content, "demo");
                ((Button)window.FindName("Suggestions")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(rows.Children.OfType<StackPanel>().Count() == 1, "Aba de recomendações");
                Render((FrameworkElement)window.Content, "tips");
                var details = dash.MakeDialog("NVIDIA GeForce RTX 4060\nVídeo\nVersão: 32.0.15.7628\nFornecedor: NVIDIA\nData do driver: 10/06/2025\n\nO Windows reconheceu o dispositivo e não informou erros.", false);
                Render((FrameworkElement)details.Content, "details", 490, 366);
                foreach (string tab in new[] { "Updates", "Missing", "Review", "All" })
                {
                    ((Button)window.FindName(tab)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Check(rows.Children.OfType<DockPanel>().Count() == (tab == "All" ? 5 : tab == "Review" ? 0 : 1), tab);
                }
                dash.Report(data, new Catalog { Warning = "Offline" }, true);
                Check(((TextBlock)window.FindName("Heading")).Text == "Análise parcial", "Falha de consulta");
                Console.WriteLine("{0} testes passaram.", checks);
                if (args.Contains("--inspect"))
                {
                    var local = Inventory.Read();
                    var real = Catalog.Read();
                    dash.Report(local, real, false);
                    Render((FrameworkElement)window.Content, "local");
                    ((Button)window.FindName("Suggestions")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Render((FrameworkElement)window.Content, "local-tips");
                    Console.WriteLine("RAM {0} | {1} | Referência {2} | Recomendações {3}", local.RamSize, local.RamSummary, local.RamReference, local.Suggestions().Count);
                    Console.WriteLine("Dispositivos: {0}; sem driver: {1}; verificar: {2}; com versão: {3}; ofertas: {4}; aviso: {5}",
                        local.Devices.Count, local.Devices.Count(x => x.Missing), local.Devices.Count(x => x.Review),
                        local.Devices.Count(x => !String.IsNullOrEmpty(x.Version)), real.Offers.Count, real.Warning ?? "nenhum");
                }
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }

        static void Render(FrameworkElement view, string name, int width = 980, int height = 730)
        {
            var root = new Border { Background = new SolidColorBrush(Color.FromRgb(244, 246, 250)) };
            var parent = (Window)view.Parent;
            root.Background = parent.Background;
            root.Resources = parent.Resources;
            root.SetValue(TextElement.FontFamilyProperty, parent.FontFamily);
            root.SetValue(TextElement.FontSizeProperty, parent.FontSize);
            root.SetValue(TextElement.ForegroundProperty, parent.Foreground);
            root.UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(root, TextFormattingMode.Display);
            parent.Content = null;
            root.Child = view;
            var size = new Size(width, height);
            root.Measure(size);
            root.Arrange(new Rect(size));
            root.UpdateLayout();
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(root);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var file = File.Create("bin/" + name + ".png")) encoder.Save(file);
            root.Child = null;
            parent.Content = view;
        }
    }
}
