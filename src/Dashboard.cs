using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DriverLoad
{
    internal sealed partial class Dashboard
    {
        internal readonly Window Window;
        readonly Button[] tabs;
        readonly string[] labels = { "Todos", "Atualizações", "Sem driver", "Verificar", "Recomendações" };
        readonly Button scan;
        readonly StackPanel rows;
        Inventory inventory;
        Catalog catalog;
        int selected;
        bool searching, demo, hardwareView, choseTab;
        string installationStatus;

        T Get<T>(string name) { return (T)Window.FindName(name); }
        static Brush Paint(string hex) { return (Brush)new BrushConverter().ConvertFromString(hex); }

        internal Dashboard()
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))
                Window = (Window)XamlReader.Load(stream);
            tabs = new[] { Get<Button>("All"), Get<Button>("Updates"), Get<Button>("Missing"), Get<Button>("Review"), Get<Button>("Suggestions") };
            Chrome.MainWindow(Window);
            SetupReleaseBar();
            foreach (var tab in tabs) tab.Click += (s, e) => { choseTab = true; selected = Array.IndexOf(tabs, (Button)s); Refresh(); };
            scan = Get<Button>("Scan");
            rows = Get<StackPanel>("Rows");
            scan.Click += (s, e) => { installationStatus = null; Scan(); };
            Get<Button>("About").Click += (s, e) => Info("DriverLoad " + AppRelease.Current.ToString(3) + "\n\nVerifica vídeo, áudio, rede, Bluetooth e câmeras. Selecione uma linha para ver os detalhes.\n\nO Windows Update pode oferecer drivers opcionais ou diferentes dos disponíveis no site do fabricante. Uma oferta não prova que o driver instalado está desatualizado.\n\nO painel compara a taxa configurada da RAM com a indicada pelo modelo ou firmware. As sugestões não modificam a BIOS.\n\nEm Recomendações, confira os componentes de jogos. O DriverLoad baixa os pacotes escolhidos da Microsoft e verifica os arquivos antes de instalar.\n\nO inventário fica neste PC. O aplicativo consulta o Windows Update e verifica novas versões no GitHub. Clique na versão no topo para consultar novamente.");
            Get<Button>("Manager").Click += (s, e) => Open(System.IO.Path.Combine(Environment.SystemDirectory, "mmc.exe"),
                "\"" + System.IO.Path.Combine(Environment.SystemDirectory, "devmgmt.msc") + "\"");
            Get<Button>("Settings").Click += (s, e) => Open("ms-settings:windowsupdate", "");
        }

        void Info(string message)
        {
            Dialog(message, false);
        }

        bool Dialog(string message, bool install)
        {
            var dialog = MakeDialog(message, install);
            dialog.Owner = Window;
            return dialog.ShowDialog() == true;
        }

        void Open(string file, string args)
        {
            try { Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true }); }
            catch (Exception ex) { Info("Não foi possível abrir essa ferramenta. " + ex.Message); }
        }

        internal async void Scan(bool returnToGames = false)
        {
            if (searching) return;
            demo = false;
            searching = true;
            scan.IsEnabled = false;
            choseTab = returnToGames;
            selected = returnToGames ? 4 : 0;
            hardwareView = false;
            inventory = null;
            catalog = null;
            Header("Lendo o sistema…", null);
            Refresh();
            try
            {
                inventory = await Task.Run(() => Inventory.Read());
                Header("Consultando o Windows Update…", null);
                Refresh();
                var request = Task.Run(() => Catalog.Read());
                if (await Task.WhenAny(request, Task.Delay(TimeSpan.FromMinutes(2))) == request)
                    catalog = await request;
                else catalog = new Catalog { Warning = "O Windows Update demorou para responder. Tente outra vez." };
                searching = false;
                if (!choseTab && catalog.Offers.Count > 0) selected = 1;
                Report(inventory, catalog, false);
            }
            catch (Exception ex)
            {
                searching = false;
                Header("Análise interrompida", "Não foi possível concluir a leitura do sistema (" + Catalog.ErrorCode(ex) + "). Tente novamente.");
                Refresh();
            }
            finally { scan.IsEnabled = true; }
        }

        internal void Report(Inventory data, Catalog found, bool sample)
        {
            demo = sample;
            inventory = data;
            catalog = found;
            string warning = found.Warning ?? "";
            if (!data.VersionsRead) warning += " Leitura de versões incompleta.";
            Header(warning.Length > 0 ? "Análise parcial" : demo ? "Demonstração" : "Verificado às " + DateTime.Now.ToString("HH:mm"), warning.Trim());
            Refresh();
        }

        void Header(string state, string warning)
        {
            bool warn = !String.IsNullOrEmpty(warning);
            Get<TextBlock>("Heading").Text = state;
            Get<TextBlock>("ScanLabel").Text = searching ? "Analisando…" : "Analisar de novo";
            Get<Ellipse>("Dot").Fill = Paint(warn ? "#FFCC7B" : searching ? "#9DBAFF" : "#70F3CF");
            string notice = String.Join("  ", new[] { installationStatus, warning }.Where(t => !String.IsNullOrWhiteSpace(t)));
            Get<Border>("Notice").Visibility = notice.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            Get<Border>("Notice").Background = Paint(warn ? "#FFF1D6" : "#DDF6EA");
            Get<TextBlock>("NoticeText").Foreground = Paint(warn ? "#834613" : "#086949");
            Get<TextBlock>("NoticeText").Text = notice;
            var inv = inventory ?? new Inventory();
            Get<TextBlock>("SystemLabel").Text = inv.OS;
            string fallback = inventory == null && searching ? "Lendo…" : "Não identificado";
            var cards = inv.Devices.Where(d => d.Category == Inventory.Video).OrderBy(d => d.BasicDisplay).ToList();
            var gpu = cards.FirstOrDefault();
            Field("Gpu", gpu == null ? fallback : gpu.Name);
            Get<TextBlock>("Gpu").ToolTip = String.Join("\n", cards.Select(d => d.Name));
            Field("GpuSub", cards.Count > 1 ? "+ " + (cards.Count - 1) + " adaptador(es)" :
                gpu == null ? "" : gpu.Missing ? "Sem driver" : String.IsNullOrEmpty(gpu.Version) ? "Versão indisponível" : "Driver " + gpu.Version);
            Field("Cpu", inv.Cpu.Length == 0 ? fallback : inv.Cpu);
            Field("CpuSub", inv.Cores == 0 ? "" : inv.Cores + " núcleos  •  " + inv.Threads + " threads");
            Field("Ram", inventory == null ? fallback : inv.RamSize);
            Field("RamSub", inventory == null ? "" : inv.RamSummary);
            Get<TextBlock>("RamSub").ToolTip = inv.MemoryNote;
            Get<TextBlock>("RamSub").Foreground = Paint(inv.Suggestions().Any(t => t.Target > 0) ? "#FFCF83" : "#BFCEEB");
        }

        void Field(string name, string value)
        {
            var field = Get<TextBlock>(name);
            field.Text = value;
            field.ToolTip = value;
        }

        void Refresh()
        {
            rows.Children.Clear();
            Get<ScrollViewer>("Scroller").ScrollToTop();
            var devices = inventory == null ? new List<Device>() : inventory.Devices;
            var offers = catalog == null ? new List<Offer>() : catalog.Offers;
            var matches = offers.ToDictionary(o => o, o => o.FindDevice(devices));
            var tips = inventory == null ? new List<Recommendation>() : inventory.Suggestions();
            int pending = inventory == null ? 0 : inventory.Games.Count(c => c.NeedsAttention);
            var displayed = new HashSet<Device>(matches.Values.Where(d => d != null));
            var counts = new[] { devices.Count + offers.Count - displayed.Count, offers.Count,
                devices.Count(d => d.Missing), devices.Count(d => d.Review), tips.Count + pending };
            for (int i = 0; i < tabs.Length; i++)
            {
                bool unknown = inventory == null || (i == 1 && catalog == null);
                bool active = i == selected;
                string count = unknown ? "–" : i == 1 && catalog.Warning != null && counts[i] == 0 ? "?" : counts[i].ToString();
                var content = new StackPanel { Orientation = Orientation.Horizontal };
                if (i == 4)
                {
                    var bulb = Text("\uEA80", active ? "#FFFFFF" : "#425479", 15, false);
                    bulb.FontFamily = new FontFamily("Segoe MDL2 Assets");
                    bulb.Margin = new Thickness(0,0,7,0);
                    content.Children.Add(bulb);
                }
                content.Children.Add(Text(labels[i], active ? "#FFFFFF" : "#3E516F", 14, true));
                var number = Text(count, active ? "#FFFFFF" : i == 4 && counts[i] > 0 ? "#8B4A07" : "#4E607A", 12, true);
                number.HorizontalAlignment = HorizontalAlignment.Center;
                content.Children.Add(new Border { Background = Paint(active ? "#40FFFFFF" : i == 4 && counts[i] > 0 ? "#FFE3AE" : "#CCFFFFFF"),
                    Child = number, MinWidth = 21, Height = 21, Margin = new Thickness(9,0,0,0),
                    Padding = new Thickness(5,0,5,1), CornerRadius = new CornerRadius(11) });
                tabs[i].Content = content;
                tabs[i].Background = Paint(active ? "#275BEC" : "Transparent");
                System.Windows.Automation.AutomationProperties.SetName(tabs[i], labels[i] + " " + count);
            }
            if (selected == 4)
            {
                if (inventory != null && inventory.Games.Count > 0) AddGameSection(tips);
                else foreach (var tip in tips) AddTip(tip);
            }
            else if (selected == 1)
            {
                foreach (var o in offers.OrderByDescending(o => o.IsWindows).ThenBy(o => o.Optional)) AddRow(matches[o], o);
            }
            else
            {
                if (selected == 0)
                    foreach (var o in offers.Where(o => o.IsWindows).OrderBy(o => o.Optional)) AddRow(null, o);
                foreach (var d in devices.OrderByDescending(x => x.Missing).ThenByDescending(x => x.Review)
                    .ThenByDescending(x => matches.ContainsValue(x)).ThenBy(x => x.Category == Inventory.Video ? "" : x.Category).ThenBy(x => x.Name))
                {
                    if ((selected == 2 && !d.Missing) || (selected == 3 && !d.Review)) continue;
                    if (selected == 0 && displayed.Contains(d))
                    {
                        foreach (var o in offers.Where(o => matches[o] == d)) AddRow(d, o);
                    }
                    else AddRow(d, offers.FirstOrDefault(o => matches[o] == d));
                }
                if (selected == 0)
                    foreach (var o in offers.Where(o => !o.IsWindows && matches[o] == null)) AddRow(null, o);
            }
            Get<TextBlock>("Empty").Text = rows.Children.Count > 0 ? "" : inventory == null ?
                (searching ? "Lendo o inventário do Windows…" : "Inventário indisponível.") :
                selected == 0 ? "Nenhum dispositivo das categorias analisadas." :
                selected == 1 ? (catalog == null ? "Aguardando o Windows Update…" : catalog.Warning ?? "Nenhuma oferta do Windows Update.") :
                selected == 4 ? "Nenhuma recomendação no momento.\n" + inventory.MemoryNote :
                selected == 2 ? "Nenhum dispositivo identificado com o código 28." : "Nenhum outro problema detectado.";
        }

        static TextBlock Text(string value, string hex, double size, bool strong)
        {
            return new TextBlock { Text = value, FontSize = size, Foreground = Paint(hex), VerticalAlignment = VerticalAlignment.Center,
                FontWeight = strong ? FontWeights.SemiBold : FontWeights.Normal, TextTrimming = TextTrimming.CharacterEllipsis };
        }

        static string Glyph(string cat)
        {
            switch (cat)
            {
                case "Windows Update": return "\uE895";
                case Inventory.Video: return "\uE7F4";
                case Inventory.Audio: return "\uE767";
                case Inventory.Network: return "\uE839";
                case Inventory.Radio: return "\uE702";
                default: return "\uE722";
            }
        }

        void AddRow(Device d, Offer o)
        {
            string cat = d == null ? o.Category : d.Category;
            string title = d == null || selected == 1 ? o.Title : d.Name;
            bool warn = d != null && (d.Missing || d.Review);
            string status = o != null && selected == 1 ? (o.Optional ? "Opcional" : "Disponível") :
                warn ? (d.Missing ? "Sem driver" : "Verificar") : o != null ? "Disponível" : "Instalado";
            string version = d == null ? "Pacote do Windows Update" : d.Missing ? "Código 28" :
                String.IsNullOrEmpty(d.Version) ? "Versão indisponível" : "Versão " + d.Version;
            if (o != null && o.IsWindows) version = o.Optional ? "Atualização opcional" : "Atualização do sistema";
            var grid = new Grid { MinHeight = 56 };
            foreach (var w in new[] { 54, -1, 138, 24 })
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = w == -1 ? new GridLength(1, GridUnitType.Star) : new GridLength(w) });
            var glyph = Text(Glyph(cat), "#2958D6", 20, false);
            glyph.FontFamily = new FontFamily("Segoe MDL2 Assets");
            glyph.HorizontalAlignment = HorizontalAlignment.Center;
            grid.Children.Add(new Border { Background = Paint("#EDF2FF"), Width = 39, Height = 39,
                HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(11), Child = glyph });
            var body = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var heading = Text(title, "#17263E", 15, true);
            heading.TextWrapping = TextWrapping.Wrap;
            heading.MaxHeight = 41;
            body.Children.Add(heading);
            body.Children.Add(Text(cat + "   •   " + version, "#596A81", 13, false));
            Grid.SetColumn(body, 1);
            grid.Children.Add(body);
            var arrow = Text("\uE76C", "#71809B", 12, false);
            arrow.FontFamily = glyph.FontFamily;
            arrow.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(arrow, 3);
            grid.Children.Add(arrow);
            var row = new DockPanel();
            if (o != null)
            {
                var update = new Button { Content = "Atualizar", Padding = new Thickness(19,8,19,8),
                    VerticalAlignment = VerticalAlignment.Center, Background = Paint("#275BEC"), Foreground = Brushes.White,
                    ToolTip = "Baixar e instalar " + o.Title + ". Pode ser necessário reiniciar.", Margin = new Thickness(12,0,6,0) };
                System.Windows.Automation.AutomationProperties.SetName(update, "Atualizar " + title);
                update.Click += (s,e) => Install(o);
                DockPanel.SetDock(update, Dock.Right);
                row.Children.Add(update);
                if (!warn || selected == 1) status = o.Optional ? "Opcional" : "Disponível";
            }
            var chip = new Border { CornerRadius = new CornerRadius(13), HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center, Padding = new Thickness(11, 4, 11, 5),
                Background = Paint(warn && selected != 1 ? "#FFF0D6" : o != null ? "#E6EDFF" : "#DFF7EE"),
                Child = Text(status, warn && selected != 1 ? "#884500" : o != null ? "#204CBF" : "#086949", 12, true) };
            Grid.SetColumn(chip, 2);
            grid.Children.Add(chip);
            var line = new Button { Content = grid, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(8,4,8,4), ToolTip = title + " • Ver detalhes" };
            line.Click += (s, e) => Details(d, o);
            if (rows.Children.Count > 0) rows.Children.Add(new Border { Height = 1, Background = Paint("#E9EDF4") });
            row.Children.Add(line);
            rows.Children.Add(row);
        }

        void Details(Device d, Offer o)
        {
            if (o != null && o.IsWindows)
            {
                if (Dialog(o.Title + "\n\nWindows Update" + (o.Optional ? " • opcional" : "") +
                    "\n\nO Windows pode solicitar uma reinicialização após instalar esta atualização.", true)) Install(o);
                return;
            }
            string info = d == null ? "O pacote não foi associado a um único dispositivo local.\n" :
                d.Name + "\n" + d.Category + "\n" + (d.Missing ? "Código 28" : "Versão: " + (d.Version ?? "indisponível")) +
                (String.IsNullOrEmpty(d.Provider) ? "" : "\nFornecedor: " + d.Provider) +
                (d.Date == null ? "" : "\nData do driver: " + d.Date) + "\n\n" + d.Advice;
            if (o == null) { Info(info); return; }
            info += "\n\nWindows Update" + (o.Optional ? " • opcional" : "") + "\n" + o.Title + "\n" + o.Model + " • " + o.Date;
            if (Dialog(info + "\n\nA instalação pode interromper a tela, o som ou a rede por alguns instantes.", true)) Install(o);
        }

        void Install(Offer o)
        {
            if (demo) { Info("Demonstração sem instalação."); return; }
            if (!Window.IsEnabled || searching || catalog == null || !catalog.Offers.Contains(o)) return;
            RunPackage("--install " + o.Key, o.Title, false, o.IsWindows);
        }

        async void RunPackage(string args, string title, bool game, bool windows = false)
        {
            if (!Window.IsEnabled || demo || applyingRelease) return;
            try
            {
                var start = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, args)
                    { UseShellExecute = true, Verb = "runas", WorkingDirectory = Environment.SystemDirectory };
                using (var child = Process.Start(start))
                {
                    Window.IsEnabled = false;
                    await Task.Run(() => child.WaitForExit());
                    Window.IsEnabled = true;
                    installationStatus = null;
                    if (child.ExitCode == 0 || child.ExitCode == 3010)
                        installationStatus = (windows ? "Atualização instalada" : game ? "Componente instalado" : "Driver instalado") +
                            (child.ExitCode == 3010 ? ". Reinicie o computador para concluir." : " • " + title);
                    else if (child.ExitCode != 1223 && child.ExitCode != 1)
                        Info("Instalação interrompida\nO processo de atualização foi encerrado.");
                }
                Scan(game);
            }
            catch (System.ComponentModel.Win32Exception ex) { if (ex.NativeErrorCode != 1223) Info(ex.Message); }
            finally { Window.IsEnabled = true; }
        }
    }

}
