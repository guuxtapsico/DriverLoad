using System;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace DriverLoad
{
    internal sealed partial class Dashboard
    {
        AppRelease available;
        bool checkingRelease, applyingRelease;
        readonly DispatcherTimer releaseClock = new DispatcherTimer { Interval = TimeSpan.FromHours(1) };

        void SetupReleaseBar()
        {
            var button = Get<Button>("CheckApp");
            Get<TextBlock>("CurrentVersion").Text = "v" + AppRelease.Current.ToString(3);
            System.Windows.Automation.AutomationProperties.SetName(button, "Verificar atualização de aplicativo");
            button.Click += (s, e) => CheckRelease(true);
            Get<Button>("UpdateApp").Click += (s, e) => ApplyRelease();
            Window.Closing += (s, e) => { if (applyingRelease) e.Cancel = true; };
            Window.Closed += (s, e) => releaseClock.Stop();
        }

        internal void StartReleaseChecks()
        {
            releaseClock.Tick += (s, e) => CheckRelease(false);
            releaseClock.Start();
            CheckRelease(false);
        }

        internal void ShowRelease(AppRelease release)
        {
            available = release;
            Get<Border>("AppBanner").Visibility = release == null ? Visibility.Collapsed : Visibility.Visible;
            if (release == null) return;
            Get<TextBlock>("AppHeading").Text = "Atualização de aplicativo disponível";
            Get<TextBlock>("AppDetail").Text = "DriverLoad " + release.Version.ToString(3) +
                "  •  O aplicativo vai reiniciar após a atualização.";
            Get<Button>("UpdateApp").Content = "Atualizar agora";
        }

        internal static string ReleaseError(Exception ex)
        {
            var web = ex as WebException;
            var response = web == null ? null : web.Response as HttpWebResponse;
            if (response != null)
            {
                int status = (int)response.StatusCode;
                response.Dispose();
                if (status == 404) return "Nenhuma publicação acessível em guuxtapsico/DriverLoad. Tente novamente mais tarde.";
                if (status == 403 || status == 429) return "O GitHub limitou a consulta. Tente mais tarde.";
            }
            if (ex is UnauthorizedAccessException)
                return "Sem permissão para atualizar nesta pasta. Use uma pasta em que você possa gravar arquivos.";
            if (ex is InvalidDataException || ex is InvalidOperationException) return ex.Message;
            if (ex is IOException) return "Não foi possível trocar o arquivo. Verifique o espaço livre e feche outras cópias do DriverLoad.";
            return "Não foi possível verificar a atualização no GitHub. Confira a conexão e tente novamente.";
        }

        async void CheckRelease(bool manual)
        {
            if (checkingRelease || applyingRelease || !Window.IsEnabled || demo) return;
            checkingRelease = true;
            var button = Get<Button>("CheckApp");
            button.IsEnabled = false;
            Get<Button>("UpdateApp").IsEnabled = false;
            string message = null;
            try
            {
                var release = await Task.Run(() => AppRelease.Latest());
                ShowRelease(release);
                button.ToolTip = "Verificar atualização de aplicativo";
                if (release == null) message = "Você já está usando a versão mais recente do DriverLoad.";
            }
            catch (Exception ex)
            {
                message = ReleaseError(ex);
                button.ToolTip = "Verificar atualização de aplicativo\n" + message;
            }
            finally
            {
                checkingRelease = false;
                button.IsEnabled = true;
                Get<Button>("UpdateApp").IsEnabled = true;
            }
            if (manual && message != null && Window.IsVisible) Info("Atualização de aplicativo\n\n" + message);
        }

        async void ApplyRelease()
        {
            if (demo || applyingRelease || checkingRelease || available == null || !Window.IsEnabled) return;
            applyingRelease = true;
            Window.IsEnabled = false;
            var label = Get<TextBlock>("AppDetail");
            var action = Get<Button>("UpdateApp");
            action.Content = "Atualizando…";
            label.Text = "Conferindo a versão publicada no GitHub…";
            var release = available;
            try
            {
                var progress = new Progress<int>(n => {
                    if (applyingRelease) label.Text = n > 100 ? "Reabrindo o DriverLoad…" : "Baixando o aplicativo… " + n + "%";
                });
                await Task.Run(() => release.Install(((IProgress<int>)progress).Report));
                applyingRelease = false;
                Window.Close();
            }
            catch (Exception ex)
            {
                applyingRelease = false;
                Window.IsEnabled = true;
                ShowRelease(release);
                action.Content = "Tentar de novo";
                Info("Atualização não concluída\n\n" + ReleaseError(ex));
            }
        }
    }
}
