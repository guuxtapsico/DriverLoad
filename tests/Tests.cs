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
    internal static partial class Tests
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
                var windows = Catalog.ReadOffer(new { Type = 1, IsHidden = false, IsInstalled = false,
                    Title = "Atualização cumulativa do Windows 11", BrowseOnly = false,
                    Identity = new { UpdateID = Guid.NewGuid().ToString(), RevisionNumber = 7 } });
                Check(windows.IsWindows && windows.FindDevice(data.Devices) == null, "Sistema separado dos drivers");
                Check(Catalog.ReadOffer(new { Type = 1, IsHidden = true }) == null, "Ignorar itens ocultos");
                Check(Catalog.ReadOffer(new { Type = 1, IsHidden = false, IsInstalled = true }) == null, "Ignorar pacotes instalados");
                Check(!Catalog.Filter.Contains("Type="), "Busca drivers e sistema");
                Check(new SimulatedAgent { Software = true }.Run(true, 1) == 0, "Simular instalação pelo Windows Update");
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
                var full = GameComponents.Inspect(f => true, true, 534296, "v14.52.37025.00", true);
                Check(full.Count == 4 && full.All(c => c.Action == null), "Componentes disponíveis");
                GraphicsCheck.Describe(full[0], true, false);
                Check(!full[0].NeedsAttention, "DX12 indisponível não exige pacote legado");
                GraphicsCheck.Describe(full[0], false, false);
                Check(full[0].Action == "Ver drivers", "Falha em D3D11 encaminha para os drivers");
                var absent = GameComponents.Inspect(f => false, true, 0, "", false);
                Check(absent.Single(c => c.Id == GameComponents.Windows).Action == "Windows Update", "DirectX do Windows");
                Check(absent.Count(c => c.Action == "Baixar e instalar") == 3, "Três downloads possíveis");
                Check(!absent.Single(c => c.Id == GameComponents.Legacy).NeedsAttention, "Legado opcional");
                Check(GameComponents.Inspect(f => true, true, 528040, "14.40.33810.0", true).Single(c => c.Id == GameComponents.Visual).Action == "Atualizar", "Visual C++ antigo");
                Check(GameComponents.Inspect(f => false, true, 528040, "14.99.99999.0", true).Single(c => c.Id == GameComponents.Visual).Action == "Ver suporte", "Sem downgrade");
                Check(GameComponents.Inspect(f => true, false, 528040, "", false).All(c => c.Id != GameComponents.Visual), "Sem instalador x64 em x86");
                Check(GameComponents.Inspect(f => f != "msvcp140.dll", true, 528040, "v14.52.37025.00", true).Single(c => c.Id == GameComponents.Visual).Action == "Reparar", "VC incompleto");
                Check(GameInstaller.Package("system") == null && GameInstaller.Package("https://example.org/file.exe") == null, "Lista de pacotes fechada");
                using (var content = new MemoryStream(new byte[] { 1, 2, 3 }))
                    Check(!GameInstaller.Matches(content, GameInstaller.Package("directx").Hash), "Arquivo incorreto bloqueado");
                if (args.Contains("--downloads"))
                {
                    foreach (var id in new[] { "net48", "vc64", "directx" })
                    {
                        var pkg = GameInstaller.Package(id);
                        string path = Path.Combine("bin", "check-" + Guid.NewGuid().ToString("N") + ".exe");
                        try
                        {
                            pkg.Fetch(path, msg => {});
                            using (var input = File.OpenRead(path))
                                Check(GameInstaller.Matches(input, pkg.Hash), "Download válido de " + id);
                            Console.WriteLine("Download conferido: " + id);
                        }
                        finally { if (File.Exists(path)) File.Delete(path); }
                    }
                }
                new Application();
                var dash = new Dashboard();
                dash.Report(data, catalog, true);
                var window = dash.Window;
                var rows = (StackPanel)window.FindName("Rows");
                Check(rows.Children.OfType<DockPanel>().Count() == 5, "Todos");
                Check(rows.Children.OfType<DockPanel>().SelectMany(x => x.Children.OfType<Button>()).Count(b => (b.Content as string) == "Atualizar") == 1, "Atualizar direto");
                var next = ReleaseTests();
                catalog.Offers.Add(windows);
                dash.Report(data, catalog, true);
                Check(rows.Children.OfType<DockPanel>().Count() == 6, "Windows Update em Todos");
                Render((FrameworkElement)window.Content, "demo");
                ((Button)window.FindName("Updates")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(rows.Children.OfType<DockPanel>().Count() == 2, "Windows Update e driver em Atualizações");
                dash.ShowRelease(next);
                Check(((Border)window.FindName("AppBanner")).Visibility == Visibility.Visible, "Aviso da nova versão");
                Render((FrameworkElement)window.Content, "update");
                Render((FrameworkElement)window.Content, "update-small", 780, 560);
                dash.ShowRelease(null);
                Check(((Border)window.FindName("AppBanner")).Visibility == Visibility.Collapsed, "Sem aviso se já atualizado");
                catalog.Offers.Remove(windows);
                ((Button)window.FindName("Suggestions")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(rows.Children.OfType<StackPanel>().Count() == 1, "Aba de recomendações");
                Render((FrameworkElement)window.Content, "tips");
                data.Games = GameComponents.Inspect(f => f != "d3dx11_43.dll" && f != "msvcp140.dll", true, 534296, "", false);
                GraphicsCheck.Describe(data.Games[0], true, true);
                dash.Report(data, catalog, true);
                Check(rows.Children.OfType<DockPanel>().Count() == 5, "Painel de jogos");
                Render((FrameworkElement)window.Content, "games");
                Render((FrameworkElement)window.Content, "small", 780, 600);
                rows.Children.OfType<DockPanel>().First().Children.OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(rows.Children.OfType<StackPanel>().Count() == 1, "Acesso às dicas de hardware");
                rows.Children.OfType<DockPanel>().First().Children.OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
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
                    try { var remote = AppRelease.Latest(); Console.WriteLine("GitHub: " + (remote == null ? "sem atualização" : remote.Version.ToString())); }
                    catch (Exception ex) { Console.WriteLine("GitHub: " + Dashboard.ReleaseError(ex)); }
                    var local = Inventory.Read();
                    var real = Catalog.Read();
                    dash.Report(local, real, false);
                    Console.WriteLine("Windows Update: {0} de sistema, {1} de drivers", real.Offers.Count(o => o.IsWindows), real.Offers.Count(o => !o.IsWindows));
                    Render((FrameworkElement)window.Content, "local");
                    ((Button)window.FindName("Suggestions")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Render((FrameworkElement)window.Content, "local-games");
                    foreach (var item in local.Games) Console.WriteLine(item.Name + " - " + item.Status);
                    rows.Children.OfType<DockPanel>().First().Children.OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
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
