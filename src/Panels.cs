using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Shapes;

namespace DriverLoad
{
    internal sealed partial class Dashboard
    {
        internal Window MakeDialog(string message, bool install)
        {
            string[] parts = message.Split(new[] { '\n' }, 2);
            var panel = new StackPanel { Margin = new Thickness(24,16,24,22) };
            var dialog = new Window { Title = "DriverLoad", Width = 490,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false,
                ResizeMode = ResizeMode.NoResize, SizeToContent = SizeToContent.Height, Content = panel,
                Background = Brushes.White, FontFamily = Window.FontFamily, FontSize = 14 };
            Chrome.Apply(dialog, 54, false);
            var style = (Style)Window.FindResource(typeof(Button));
            var top = new DockPanel();
            var x = new Button { Style = style, Width = 32, Height = 32, Padding = new Thickness(0), ToolTip = "Fechar",
                Content = new Path { Data = Geometry.Parse("M1 1 L13 13 M1 13 L13 1"), Stroke = Paint("#405776"), StrokeThickness = 1.6 } };
            WindowChrome.SetIsHitTestVisibleInChrome(x, true);
            System.Windows.Automation.AutomationProperties.SetName(x, "Fechar");
            x.Click += (s,e) => dialog.Close();
            DockPanel.SetDock(x, Dock.Right);
            top.Children.Add(x);
            var brand = new StackPanel { Orientation = Orientation.Horizontal };
            brand.Children.Add(new Border { Background = Paint("#275BEC"), Width = 27, Height = 27, CornerRadius = new CornerRadius(8),
                Child = new Path { Data = Geometry.Parse("M13.5 5 V16 M9 12 L13.5 16.5 18 12 M7 17 V20 H20 V17"), Stroke = Brushes.White, StrokeThickness = 2 } });
            brand.Children.Add(Text("  Driver", "#152540", 17, true));
            brand.Children.Add(Text("Load", "#275BEC", 17, true));
            top.Children.Add(brand);
            panel.Children.Add(top);
            panel.Children.Add(new Border { Height = 1, Background = Paint("#E3EAF5"), Margin = new Thickness(0,14,0,16) });
            var title = Text(parts[0], "#17263E", 21, true);
            title.TextWrapping = TextWrapping.Wrap;
            panel.Children.Add(title);
            var body = new StackPanel();
            string[] blocks = (parts.Length > 1 ? parts[1].Trim() : "").Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string block in blocks)
            {
                string[] fields = block.Split('\n');
                if (fields.Length >= 2 && fields.Skip(1).All(f => f.Contains(": ")))
                {
                    var specs = new StackPanel();
                    foreach (string field in fields)
                    {
                        string[] pair = field.Split(new[] { ": " }, 2, StringSplitOptions.None);
                        var row = new DockPanel { Margin = new Thickness(0,4,0,4) };
                        row.Children.Add(Text(pair.Length > 1 ? pair[0] : "Categoria", "#5F708A", 14, false));
                        var value = Text(pair.Last(), "#1A3158", 14, true);
                        value.TextAlignment = TextAlignment.Right;
                        value.TextWrapping = TextWrapping.Wrap;
                        row.Children.Add(value);
                        specs.Children.Add(row);
                    }
                    body.Children.Add(new Border { Background = Paint("#F2F6FC"), Padding = new Thickness(15,10,15,10),
                        CornerRadius = new CornerRadius(11), Child = specs, Margin = new Thickness(0,0,0,13) });
                }
                else
                {
                    var copy = Text(block, "#415574", 14, false);
                    copy.TextWrapping = TextWrapping.Wrap;
                    copy.LineHeight = 21;
                    copy.Margin = new Thickness(0,0,0,12);
                    body.Children.Add(copy);
                }
            }
            panel.Children.Add(new ScrollViewer { Content = body, MaxHeight = Math.Min(345, SystemParameters.WorkArea.Height * 0.5),
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0,14,0,8) });
            var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            actions.Children.Add(new Button { Style = style, Content = install ? "Cancelar" : "Fechar", IsCancel = true,
                Padding = new Thickness(20,9,20,9), Background = Paint("#E9EFFA") });
            if (install)
            {
                var next = new Button { Style = style, Content = "Atualizar", Background = Paint("#275BEC"),
                    Foreground = Brushes.White, Margin = new Thickness(10,0,0,0), Padding = new Thickness(18,9,18,9) };
                next.Click += (s,e) => dialog.DialogResult = true;
                actions.Children.Add(next);
            }
            panel.Children.Add(actions);
            return dialog;
        }

        void AddTip(Recommendation tip)
        {
            var box = new StackPanel { Margin = new Thickness(12,16,12,14) };
            var heading = new StackPanel { Orientation = Orientation.Horizontal };
            var bulb = Text("\uEA80", "#97510A", 19, false);
            bulb.FontFamily = new FontFamily("Segoe MDL2 Assets");
            bulb.HorizontalAlignment = HorizontalAlignment.Center;
            heading.Children.Add(new Border { Width = 35, Height = 35, CornerRadius = new CornerRadius(10), Background = Paint("#FFF0D7"), Child = bulb });
            heading.Children.Add(Text("   " + tip.Title, "#17263E", 19, true));
            box.Children.Add(heading);
            if (tip.Target > 0)
            {
                var graph = new StackPanel { Margin = new Thickness(0,15,0,12) };
                foreach (bool current in new[] { true, false })
                {
                    int rate = current ? tip.Current : tip.Target;
                    var line = new DockPanel { Margin = new Thickness(0,5,0,5) };
                    var label = Text(current ? "Configurada" : "Referência", "#415574", 14, true);
                    label.Width = 114;
                    line.Children.Add(label);
                    var num = Text(rate + " MT/s", "#17263E", 15, true);
                    num.Width = 112;
                    num.TextAlignment = TextAlignment.Right;
                    DockPanel.SetDock(num, Dock.Right);
                    line.Children.Add(num);
                    var bar = new Grid { Height = 10, VerticalAlignment = VerticalAlignment.Center };
                    bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(rate, GridUnitType.Star) });
                    bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(tip.Target - rate, GridUnitType.Star) });
                    var track = new Border { Background = Paint("#E7ECF6"), CornerRadius = new CornerRadius(5) };
                    Grid.SetColumnSpan(track, 2);
                    bar.Children.Add(track);
                    bar.Children.Add(new Border { Background = Paint(current ? "#3768EF" : "#16A58A"), CornerRadius = new CornerRadius(5) });
                    line.Children.Add(bar);
                    graph.Children.Add(line);
                }
                box.Children.Add(graph);
                string part = String.Join("  •  ", inventory.Ram.Select(m => m.Part).Where(p => !String.IsNullOrWhiteSpace(p)).Distinct());
                var model = Text(String.Join("  •  ", new[] { inventory.Board, part }.Where(t => t.Length > 0)), "#556B88", 13, false);
                model.TextWrapping = TextWrapping.Wrap;
                box.Children.Add(model);
            }
            var text = Text(tip.Detail, "#314A6B", 15, false);
            text.TextWrapping = TextWrapping.Wrap;
            text.LineHeight = 22;
            text.Margin = new Thickness(0,14,0,0);
            box.Children.Add(text);
            if (rows.Children.Count > 0) rows.Children.Add(new Border { Height = 1, Background = Paint("#DFE4ED") });
            rows.Children.Add(box);
        }
    }
}
