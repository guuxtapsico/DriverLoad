using System;
using System.Collections.Generic;

namespace DriverLoad
{
    // Implementa somente a superfície do agente que o instalador utiliza. Nunca inicializa COM.
    internal sealed class SimulatedAgent
    {
        public bool Online { get; set; }
        public bool EulaAccepted { get; set; }
        public string EulaText { get { return "Licença de teste"; } }
        public bool AllowSourcePrompts { get; set; }
        public bool RebootRequired { get; set; }
        public bool IsDownloaded { get; set; }
        public bool IsHidden { get; set; }
        public bool IsInstalled { get; set; }
        public bool IsBusy { get; set; }
        public bool RebootRequiredBeforeInstallation { get; set; }
        public bool BrowseOnly { get; set; }
        public object Updates { get; set; }
        public string Title { get { return "Driver de teste"; } }
        public string DriverModel { get { return "Modelo"; } }
        public string DriverClass { get; set; }
        public string DriverHardwareID { get { return "ID"; } }
        public DateTime DriverVerDate { get { return DateTime.Today; } }
        public bool Software { get; set; }
        public int Type { get { return Software ? 1 : 2; } }
        public object Identity { get { return new { UpdateID = Guid.Empty.ToString(), RevisionNumber = 1 }; } }
        public int Count { get { return 1; } }
        public SimulatedAgent Item(int index) { return this; }
        public SimulatedAgent CreateUpdateSearcher() { return this; }
        public SimulatedAgent CreateUpdateInstaller() { return this; }
        public SimulatedAgent CreateUpdateDownloader() { return this; }
        public object Search(string filter)
        {
            if (!Online || filter != Catalog.Filter) throw new Exception("Filtro");
            return new { ResultCode = 2, Updates = this };
        }
        public void AcceptEula() { EulaAccepted = true; }
        public bool DownloadError { get; set; }
        public SimulatedAgent Download()
        {
            if (!EulaAccepted || ((List<object>)Updates).Count != 1) throw new Exception("Download indevido");
            IsDownloaded = !DownloadError;
            return this;
        }
        public object GetUpdateResult(int index) { return new { ResultCode = DownloadError ? 4 : 2, HResult = -1 }; }
        public SimulatedAgent Install()
        {
            if (!IsDownloaded || !EulaAccepted || ((List<object>)Updates)[0] != this) throw new Exception("Pacote incorreto");
            IsInstalled = true;
            return this;
        }
        public int Run(bool consent, int revision)
        {
            return Catalog.InstallFrom(this, () => new List<object>(), Guid.Empty + ":" + revision, t => consent, t => {});
        }
        public bool Blocked(int revision)
        {
            bool initial = IsInstalled;
            try { Run(true, revision); return false; }
            catch (InvalidOperationException) { return initial == IsInstalled; }
        }
    }
}
