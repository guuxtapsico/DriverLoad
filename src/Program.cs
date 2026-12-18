using System;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

[assembly: System.Reflection.AssemblyTitle("DriverLoad")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyProduct("DriverLoad")]

namespace DriverLoad
{
    internal static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            var app = new Application();
            if (args.Length == 0)
            {
                var dash = new Dashboard();
                dash.Window.Loaded += (s, e) => dash.Scan();
                app.Run(dash.Window);
                return;
            }
            if (args.Length != 2 || args[0] != "--install" ||
                !Regex.IsMatch(args[1], @"\A[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}:[0-9]{1,10}\z") ||
                !new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)) return;
            var label = new TextBlock { Text = "Conferindo o pacote no Windows Update…", FontSize = 16, TextWrapping = TextWrapping.Wrap };
            var panel = new StackPanel { Margin = new Thickness(24), VerticalAlignment = VerticalAlignment.Center };
            panel.Children.Add(label);
            panel.Children.Add(new ProgressBar { IsIndeterminate = true, Height = 5, Margin = new Thickness(0, 16, 0, 0) });
            var window = new Window { Title = "DriverLoad • Instalação", Width = 460, Height = 160,
                WindowStartupLocation = WindowStartupLocation.CenterScreen, ResizeMode = ResizeMode.NoResize, Content = panel };
            bool busy = false;
            window.Closing += (s, e) => e.Cancel = busy;
            window.Loaded += async (s, e) =>
            {
                try
                {
                    string result = await Task.Run(() => Catalog.Install(args[1],
                        question => window.Dispatcher.Invoke(() => {
                            if (!window.IsVisible) return false;
                            busy = MessageBox.Show(window, question, "DriverLoad • Confirme o pacote", MessageBoxButton.YesNo,
                                MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
                            return busy;
                        }),
                        message => window.Dispatcher.Invoke(() => { label.Text = message; })));
                    MessageBox.Show(window, result, "DriverLoad", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(window, ex.Message + "\n" + Catalog.ErrorCode(ex), "DriverLoad • Instalação não concluída",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                finally { busy = false; window.Close(); }
            };
            app.Run(window);
        }
    }
}
