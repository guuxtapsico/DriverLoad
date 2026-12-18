using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Shapes;

namespace DriverLoad
{
    internal static class Chrome
    {
        internal static void Apply(Window w, double caption, bool resize)
        {
            WindowChrome.SetWindowChrome(w, new WindowChrome {
                CaptionHeight = caption, ResizeBorderThickness = new Thickness(resize ? 6 : 0),
                GlassFrameThickness = new Thickness(0), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false
            });
        }

        internal static void MainWindow(Window w)
        {
            Apply(w, 66, true);
            WindowChrome.SetIsHitTestVisibleInChrome((UIElement)w.FindName("Actions"), true);
            var minimize = (Button)w.FindName("Minimize");
            var maximize = (Button)w.FindName("Maximize");
            var close = (Button)w.FindName("Close");
            foreach (var button in new[] { minimize, maximize, close })
                System.Windows.Automation.AutomationProperties.SetName(button, (string)button.ToolTip);
            minimize.Click += (s,e) => w.WindowState = WindowState.Minimized;
            maximize.Click += (s,e) => w.WindowState = w.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            close.Click += (s,e) => w.Close();
            w.StateChanged += (s,e) =>
            {
                bool big = w.WindowState == WindowState.Maximized;
                ((Path)w.FindName("MaxGlyph")).Data = Geometry.Parse(big ? "M1 4 H10 V13 H1 Z M4 4 V1 H13 V10 H10" : "M1 1 H12 V12 H1 Z");
                maximize.ToolTip = big ? "Restaurar" : "Maximizar";
                System.Windows.Automation.AutomationProperties.SetName(maximize, (string)maximize.ToolTip);
                double pad = big ? SystemParameters.WindowResizeBorderThickness.Top + 4 : 0;
                ((Grid)w.Content).Margin = new Thickness(26 + pad, pad, 26 + pad, pad);
            };
        }
    }
}
