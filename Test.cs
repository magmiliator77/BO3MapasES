using System;
using System.IO;
using System.Linq;

class Test
{
    static void Check(bool ok) { if (!ok) throw new Exception("Test failed"); }
    static void Main()
    {
        string root = Path.GetFullPath("work/test-" + Guid.NewGuid());
        var watcher = new BO3MapasES(Console.WriteLine);
        Action scan = () => watcher.Scan(root);
        string map = Directory.CreateDirectory(root + "/123").FullName + "/";
        string en = map + "en_zm_example_2.";
        string es = map + "es_zm_example_2.";
        scan();
        File.WriteAllText(en + "ff", "uno");
        scan(); scan();
        Check(!File.Exists(es + "ff"));
        File.WriteAllText(en + "xpak", "");
        scan(); scan();
        Check(!File.Exists(es + "ff"));
        File.WriteAllText(en + "xpak", "dos");
        scan();
        File.AppendAllText(en + "xpak", "!");
        scan();
        Check(!File.Exists(es + "xpak"));
        using (File.Open(en + "xpak",FileMode.Open,FileAccess.Write,FileShare.None))
            scan();
        Check(!File.Exists(es + "ff"));
        scan();
        Check(File.ReadAllText(es + "xpak") == "dos!" && File.ReadAllText(es+"ff") == "uno");
        File.WriteAllText(es + "ff", "español");
        File.Delete(es + "xpak");
        scan(); scan();
        Check(File.ReadAllText(es + "ff") == "español" && File.ReadAllText(es + "xpak") == "dos!");
        foreach (string name in new[]{"en_zm_mod","en_mp_test","en_zm_.","fr_zm_test"})
        {
            File.WriteAllText(map + name + ".ff","test");
            File.WriteAllText(map + name + ".xpak","test");
        }
        File.WriteAllText(map + "en_zm_other.ff","test");
        File.WriteAllText(map + "en_zm_wrong.xpak","test");
        scan(); scan();
        Check(Directory.GetFiles(map,"es_*").Length == 2 && !Directory.GetFiles(map,"*.tmp").Any());
        Check(File.ReadAllText(en + "ff") == "uno" && File.ReadAllText(en + "xpak") == "dos!");
        Console.WriteLine("OK");
    }
}
