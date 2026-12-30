using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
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

    void CheckPair(FileInfo ff, HashSet<string> current)
    {
        string file = ff.Name;
        if (!Regex.IsMatch(file, @"^en_zm_[^.]+\.ff$", RegexOptions.IgnoreCase) ||
            file.Equals("en_zm_mod.ff", StringComparison.OrdinalIgnoreCase)) return;

        string esFF = Path.Combine(ff.DirectoryName, "es_" + file.Substring(3));
        string esPak = Path.ChangeExtension(esFF, ".xpak");
        if (File.Exists(esFF) && File.Exists(esPak)) return;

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
            if (!File.Exists(esFF)) { CopyMissing(a, esFF); log("Creado " + esFF); }
            if (!File.Exists(esPak)) { CopyMissing(b, esPak); log("Creado " + esPak); }
        }
    }

    internal void Scan(string root)
    {
        var current = new HashSet<string>();
        try
        {
            foreach (var dir in new DirectoryInfo(root).GetDirectories())
            {
                if (!Regex.IsMatch(dir.Name, "^[0-9]+$") || IsLink(dir)) continue;
                try
                {
                    foreach (var ff in dir.GetFiles("en_zm_*.ff")) CheckPair(ff, current);
                }
                catch (IOException e) { log(dir.Name + " pendiente. " + e.Message); }
                catch (UnauthorizedAccessException e) { log(dir.Name + " sin acceso. " + e.Message); }
            }
        }
        catch (IOException e) { log("Workshop no disponible. " + e.Message); }
        catch (UnauthorizedAccessException e) { log("Sin acceso a Workshop. " + e.Message); }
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
    static void Main()
    {
        bool first;
        using (var single = new Mutex(true, @"Local\BO3MapasES", out first))
        {
            if (!first)
            {
                MessageBox.Show("La revisión automática ya está activa. Busca el icono ES junto al reloj.", Name);
                return;
            }
            Application.EnableVisualStyles();
            using (var menu = new ContextMenuStrip())
            using (var icon = new NotifyIcon())
            using (var timer = new System.Windows.Forms.Timer { Interval = 15000 })
            {
                var monitor = new BO3MapasES(Log);
                menu.Items.Add("BO3 · Mapas en español").Enabled = false;
                menu.Items.Add("Abrir carpeta de mapas", null, delegate {
                    if (Directory.Exists(Workshop)) Process.Start("explorer.exe", "\"" + Workshop + "\"");
                    else MessageBox.Show("No se encuentra " + Workshop, Name);
                });
                menu.Items.Add("Ver registro", null, delegate {
                    if (File.Exists(LogPath)) Process.Start("notepad.exe", "\"" + LogPath + "\"");
                    else MessageBox.Show("No se ha podido abrir el registro.", Name);
                });
                var startup = new ToolStripMenuItem("Iniciar con Windows");
                startup.Checked = Registry.GetValue(@"HKEY_CURRENT_USER\" + RunKey, Name, null) != null;
                startup.Click += delegate {
                    try
                    {
                        using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
                        {
                            if (startup.Checked) key.DeleteValue(Name, false);
                            else key.SetValue(Name, "\"" + Application.ExecutablePath + "\"");
                            startup.Checked = !startup.Checked;
                        }
                    }
                    catch (Exception e) { MessageBox.Show(e.Message, Name); }
                };
                menu.Items.Add(startup);
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add("Salir", null, delegate { Application.Exit(); });
                icon.Text = "BO3 · Revisión de mapas ES activa";
                icon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                icon.ContextMenuStrip = menu;
                icon.Visible = true;
                Log("Vigilancia iniciada en " + Workshop);
                monitor.Scan(Workshop);
                timer.Tick += delegate { monitor.Scan(Workshop); };
                timer.Start();
                Application.Run();
                icon.Visible = false;
                Log("Vigilancia detenida.");
            }
        }
    }
}
