using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed class BO3MapasES
{
    const string Name = "BO3MapasES";
    const string Workshop = @"C:\Program Files (x86)\Steam\steamapps\workshop\content\311210";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Name, "registro.txt");
    readonly Action<string> log;
    HashSet<string> previous = new HashSet<string>();
    internal readonly List<Map> Maps = new List<Map>();
    internal string Issue;

    internal sealed class Map
    {
        internal string Name, Id;
        internal bool FF, Pak;
    }

    internal BO3MapasES(Action<string> log) { this.log = log; }

    static bool IsLink(FileSystemInfo item)
    {
        return (item.Attributes & FileAttributes.ReparsePoint) != 0;
    }

    static void CopyMissing(FileStream source, string destination)
    {
        string temp = Path.Combine(Path.GetDirectoryName(destination), Path.GetRandomFileName());
        var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write);
        try
        {
            using (output) source.CopyTo(output);
            // Steam puede haber instalado el archivo en español durante la copia.
            File.Move(temp, destination);
        }
        catch { File.Delete(temp); throw; }
    }

    void CheckPair(FileInfo ff, HashSet<string> current, Map map)
    {
        string file = ff.Name;
        string esFF = Path.Combine(ff.DirectoryName, "es_" + file.Substring(3));
        string esPak = Path.ChangeExtension(esFF, ".xpak");
        map.FF = File.Exists(esFF);
        map.Pak = File.Exists(esPak);
        if (map.FF && map.Pak) return;

        var pak = new FileInfo(Path.ChangeExtension(ff.FullName, ".xpak"));
        if (!pak.Exists || IsLink(ff) || IsLink(pak) || ff.Length == 0 || pak.Length == 0) return;

        // Esperar dos lecturas iguales para evitar copiar una descarga a medias.
        string stamp = ff.FullName + "|" + ff.Length + "|" + ff.LastWriteTimeUtc.Ticks
                     + "|" + pak.Length + "|" + pak.LastWriteTimeUtc.Ticks;
        current.Add(stamp);
        if (!previous.Contains(stamp)) return;

        using (var a = File.OpenRead(ff.FullName))
        using (var b = File.OpenRead(pak.FullName))
        {
            if (a.Length != ff.Length || b.Length != pak.Length ||
                File.GetLastWriteTimeUtc(ff.FullName) != ff.LastWriteTimeUtc ||
                File.GetLastWriteTimeUtc(pak.FullName) != pak.LastWriteTimeUtc) return;
            if (!map.FF) { CopyMissing(a, esFF); map.FF = true; log("Creado " + esFF); }
            if (!map.Pak) { CopyMissing(b, esPak); map.Pak = true; log("Creado " + esPak); }
        }
    }

    void Report(string message)
    {
        Issue = message;
        log(message);
    }

    internal void Scan(string root)
    {
        Issue = null;
        Maps.Clear();
        var current = new HashSet<string>();
        try
        {
            foreach (var dir in new DirectoryInfo(root).GetDirectories())
            {
                if (!Regex.IsMatch(dir.Name, "^[0-9]+$") || IsLink(dir)) continue;
                try
                {
                    foreach (var ff in dir.GetFiles("en_zm_*.ff"))
                    {
                        if (!Regex.IsMatch(ff.Name, @"^en_zm_[^.]+\.ff$", RegexOptions.IgnoreCase) ||
                            ff.Name.Equals("en_zm_mod.ff", StringComparison.OrdinalIgnoreCase)) continue;
                        var map = new Map { Name = Path.GetFileNameWithoutExtension(ff.Name).Substring(3), Id = dir.Name };
                        Maps.Add(map);
                        CheckPair(ff, current, map);
                    }
                }
                catch (IOException e) { Report(dir.Name + " pendiente. " + e.Message); }
                catch (UnauthorizedAccessException e) { Report(dir.Name + " sin acceso. " + e.Message); }
            }
        }
        catch (IOException e) { Report("Workshop no disponible. " + e.Message); }
        catch (UnauthorizedAccessException e) { Report("Sin acceso a Workshop. " + e.Message); }
        previous = current;
    }

    static string lastMessage;
    static void Log(string message)
    {
        if (lastMessage == message) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss  ") + message + Environment.NewLine);
            lastMessage = message;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    [STAThread]
    static void Main(string[] args)
    {
        bool hidden = Array.IndexOf(args, "--tray") >= 0;
        bool first;
        using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\BO3MapasES.Show", out first))
        {
            if (!first)
            {
                if (!hidden) show.Set();
                return;
            }
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs error) {
                Log(error.Exception.ToString());
                MessageBox.Show(error.Exception.Message + "\nConsulta el registro para ver los detalles.", Name);
            };
            Application.EnableVisualStyles();
            using (var window = new Dashboard())
            using (var menu = new ContextMenuStrip())
            using (var icon = new NotifyIcon())
            using (var timer = new System.Windows.Forms.Timer { Interval = 15000 })
            {
                var monitor = new BO3MapasES(Log);
                menu.Items.Add("Abrir BO3 Mapas ES", null, delegate { window.Reveal(); });
                EventHandler openFolder = delegate {
                    if (Directory.Exists(Workshop)) Process.Start("explorer.exe", "\"" + Workshop + "\"");
                    else MessageBox.Show("No se encuentra " + Workshop, Name);
                };
                EventHandler openLog = delegate {
                    if (File.Exists(LogPath)) Process.Start("notepad.exe", "\"" + LogPath + "\"");
                    else MessageBox.Show("No se ha podido abrir el registro.", Name);
                };
                window.Folder.Click += openFolder;
                window.LogButton.Click += openLog;
                menu.Items.Add("Abrir carpeta de mapas", null, openFolder);
                menu.Items.Add("Ver registro", null, openLog);
                var startup = new ToolStripMenuItem("Iniciar con Windows");
                window.Startup.Checked = startup.Checked = Registry.GetValue(@"HKEY_CURRENT_USER\" + RunKey, Name, null) != null;
                EventHandler toggleStartup = delegate {
                    try
                    {
                        using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
                        {
                            if (startup.Checked) key.DeleteValue(Name, false);
                            else key.SetValue(Name, "\"" + Application.ExecutablePath + "\" --tray");
                            startup.Checked = !startup.Checked;
                        }
                    }
                    catch (Exception e) { MessageBox.Show(e.Message, Name); }
                    window.Startup.Checked = startup.Checked;
                };
                startup.Click += toggleStartup;
                window.Startup.Click += toggleStartup;
                menu.Items.Add(startup);
                menu.Items.Add(new ToolStripSeparator());
                var exit = menu.Items.Add("Salir", null, delegate { Application.Exit(); });
                icon.Text = "BO3 · Revisión de mapas ES activa";
                icon.Icon = window.Icon;
                icon.ContextMenuStrip = menu;
                icon.DoubleClick += delegate { window.Reveal(); };
                icon.Visible = true;
                Log("Vigilancia iniciada en " + Workshop);
                var context = SynchronizationContext.Current;
                var listener = ThreadPool.RegisterWaitForSingleObject(show, delegate {
                    context.Post(delegate { window.Reveal(); }, null);
                }, null, Timeout.Infinite, false);
                EventHandler scan = async delegate {
                    timer.Stop();
                    window.Review.Enabled = exit.Enabled = false;
                    await Task.Run(() => monitor.Scan(Workshop));
                    try { if (window.Visible) window.Display(monitor); }
                    finally
                    {
                        window.Review.Enabled = exit.Enabled = true;
                        timer.Start();
                    }
                };
                timer.Tick += scan;
                window.Review.Click += scan;
                window.VisibleChanged += delegate {
                    if (window.Visible && window.Review.Enabled) window.Display(monitor);
                };
                scan(null, EventArgs.Empty);
                if (!hidden) window.Reveal();
                Application.Run();
                listener.Unregister(null);
                icon.Visible = false;
                Log("Vigilancia detenida.");
            }
        }
    }
}
