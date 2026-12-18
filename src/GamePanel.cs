using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DriverLoad
{
    internal sealed partial class Dashboard
    {
        void AddGameSection(List<Recommendation> tips)
        {
            var header = new DockPanel { Height = 54, Margin = new Thickness(8,0,8,0) };
            int pending = inventory.Games.Count(c => c.NeedsAttention);
            var other = new Button {
                Content = (hardwareView ? "FiveM e ReShade" + (pending > 0 ? "  •  " + pending : "") :
                    "Hardware" + (tips.Count == 0 ? "" : "  •  " + tips.Count)) + "   →",
                Foreground = Paint("#2354CD"), Background = Paint("#E8F0FF"), FontSize = 13,
                Padding = new Thickness(14,7,14,7), VerticalAlignment = VerticalAlignment.Center
            };
            other.Click += (s,e) => { hardwareView = !hardwareView; Refresh(); };
            DockPanel.SetDock(other, Dock.Right);
            header.Children.Add(other);
            header.Children.Add(Text(hardwareView ? "Recomendações de hardware" : "FiveM e ReShade", "#142746", 19, true));
            rows.Children.Add(header);
            if (hardwareView)
            {
                if (tips.Count == 0)
                {
                    var note = Text("Nenhum ajuste sugerido.\n" + inventory.MemoryNote, "#425674", 14, false);
                    note.Margin = new Thickness(10,20,10,10);
                    note.TextWrapping = TextWrapping.Wrap;
                    rows.Children.Add(note);
                }
                foreach (var tip in tips) AddTip(tip);
                return;
            }
            foreach (var item in inventory.Games.OrderByDescending(c => c.NeedsAttention))
            {
                rows.Children.Add(new Border { Height = 1, Background = Paint("#E6ECF4") });
                var row = new DockPanel { Margin = new Thickness(8,0,8,0), MinHeight = 67 };
                var icon = Text(item.Id == GameComponents.Legacy ? "\uE7B8" :
                    item.Id == GameComponents.Windows ? "\uE7F4" : item.Id == GameComponents.Visual ? "\uE943" : "\uE74C",
                    "#275BEC", 19, false);
                icon.FontFamily = new FontFamily("Segoe MDL2 Assets");
                icon.HorizontalAlignment = HorizontalAlignment.Center;
                row.Children.Add(new Border { Child = icon, Background = Paint("#EEF3FF"), Width = 38, Height = 38,
                    CornerRadius = new CornerRadius(10), Margin = new Thickness(0,0,14,0) });
                if (item.Action != null)
                {
                    var install = new Button {
                        Background = Paint("#275BEC"), Foreground = Brushes.White, Content = item.Action,
                        Padding = new Thickness(15,9,15,9), Margin = new Thickness(14,0,0,0),
                        FontSize = 13, VerticalAlignment = VerticalAlignment.Center, IsEnabled = !searching,
                        ToolTip = searching ? "Aguarde a análise terminar." : item.Hint
                    };
                    ToolTipService.SetShowOnDisabled(install, true);
                    System.Windows.Automation.AutomationProperties.SetName(install, item.Action + " " + item.Name);
                    install.Click += (s,e) => GameAction(item);
                    DockPanel.SetDock(install, Dock.Right);
                    row.Children.Add(install);
                }
                bool ready = item.Action == null;
                var chip = new Border {
                    Child = Text(item.Status, ready ? "#086949" : item.NeedsAttention ? "#864611" : "#2453BB", 12, true),
                    Padding = new Thickness(11,4,11,5), VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(8,0,0,0), CornerRadius = new CornerRadius(15),
                    Background = Paint(ready ? "#DFF7EE" : item.NeedsAttention ? "#FFF0D6" : "#E7EEFF")
                };
                DockPanel.SetDock(chip, Dock.Right);
                row.Children.Add(chip);
                var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                words.Children.Add(Text(item.Name, "#17263E", 15, true));
                var detail = Text(item.Detail, "#536781", 13, false);
                detail.TextWrapping = TextWrapping.Wrap;
                detail.Margin = new Thickness(0,2,0,0);
                words.Children.Add(detail);
                var more = new Button { Padding = new Thickness(5,6,4,6), Content = words,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch, ToolTip = item.Hint };
                more.Click += (s,e) => Info(item.Name + "\n\n" + item.Hint);
                row.Children.Add(more);
                rows.Children.Add(row);
            }
        }

        void GameAction(GameComponent item)
        {
            if (demo) { Info("Demonstração sem instalação."); return; }
            if (searching || inventory == null || !inventory.Games.Contains(item) || item.Action == null) return;
            if (item.Action == "Ver drivers") { selected = 0; Refresh(); return; }
            if (item.Id == GameComponents.Windows) { Open("ms-settings:windowsupdate", ""); return; }
            if (item.Action == "Ver suporte")
            {
                Open("https://learn.microsoft.com/pt-br/cpp/windows/latest-supported-vc-redist/", "");
                return;
            }
            if (GameInstaller.Package(item.Id) != null) RunPackage("--component " + item.Id, item.Name, true);
        }
    }
}
