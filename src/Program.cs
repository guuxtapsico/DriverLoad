using System;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

[assembly: System.Reflection.AssemblyTitle("DriverLoad")]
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
                dash.Window.Loaded += (s, e) => { dash.Scan(); dash.StartReleaseChecks(); };
                dash.Window.ContentRendered += (s, e) => AppRelease.SignalReady();
                app.Run(dash.Window);
                return;
            }
            if (args.Length != 2 || !new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)) return;
            GameInstaller package = args[0] == "--component" ? GameInstaller.Package(args[1]) : null;
            if (package == null && (args[0] != "--install" || !Regex.IsMatch(args[1], @"\A[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}:[0-9]{1,10}\z"))) return;
            var label = new TextBlock { Text = package == null ? "Conferindo o pacote no Windows Update…" : "Verificando os componentes…", FontSize = 16, TextWrapping = TextWrapping.Wrap };
            var panel = new StackPanel { Margin = new Thickness(24), VerticalAlignment = VerticalAlignment.Center };
            panel.Children.Add(label);
            panel.Children.Add(new ProgressBar { IsIndeterminate = true, Height = 5, Margin = new Thickness(0, 16, 0, 0) });
            var window = new Window { Title = "DriverLoad • Instalação", Width = 460, Height = 160,
                WindowStartupLocation = WindowStartupLocation.CenterScreen, ResizeMode = ResizeMode.NoResize, Content = panel };
            Chrome.Apply(window, 32, false);
            bool busy = true;
            Environment.ExitCode = 1;
            window.Closing += (s, e) => e.Cancel = busy;
            window.Loaded += async (s, e) =>
            {
                try
                {
                    Action<string> progress = message => window.Dispatcher.Invoke(() => { label.Text = message; });
                    Environment.ExitCode = await Task.Run(() => package == null ?
                        Catalog.Install(args[1], terms => window.Dispatcher.Invoke(() => License(window, terms)), progress) :
                        package.Install(progress));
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

        static bool License(Window owner, string terms)
        {
            var content = new DockPanel { Margin = new Thickness(20) };
            var dialog = new Window { Owner = owner, Title = "Licença da atualização", Width = 600, Height = 480,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = content };
            var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            DockPanel.SetDock(actions, Dock.Bottom);
            actions.Children.Add(new Button { Content = "Cancelar", IsCancel = true, Padding = new Thickness(12,6,12,6) });
            var accept = new Button { Content = "Aceitar e instalar", Margin = new Thickness(12,0,0,0), Padding = new Thickness(12,6,12,6) };
            accept.Click += (s,e) => dialog.DialogResult = true;
            actions.Children.Add(accept);
            content.Children.Add(actions);
            content.Children.Add(new TextBox { Text = terms, IsReadOnly = true, TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0,0,0,14) });
            return dialog.ShowDialog() == true;
        }
    }
}
