using System;
using System.IO;
using FanPlugin.Test;

internal static class FeatureChecks
{
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    private static int Main()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "settings.xml");
        try
        {
            var store = new SettingsStore(path);
            var settings = store.Load();
            settings.SelectedTab = 2;
            settings.Tabs[2].Ip = "10.0.0.7";
            settings.Tabs[2].VideoId = "22";
            store.Save(settings);
            var loaded = store.Load();
            Check(loaded.SelectedTab == 2 && loaded.Tabs[2].Ip == "10.0.0.7" && loaded.Tabs[2].VideoId == "22", "settings round trip");
            File.WriteAllText(path, "<broken");
            Check(new SettingsStore(path).Load().SelectedTab == 0, "corrupt settings defaults");
            Check(PupScriptExporter.Export(3, "192.168.1.2", "80", "1000", "2000").Contains("var fanModel = 80;"), "http model export");
            bool rejected = false;
            try { PupScriptExporter.Export(0, "192.168.1.2\";alert(1);//", "5233", "1000", "2000"); }
            catch (ArgumentException) { rejected = true; }
            Check(rejected, "export rejects injected address");
            var log = new BoundedLog(2);
            log.Add("one"); log.Add("two"); log.Add("three");
            Check(log.Text == "two" + Environment.NewLine + "three", "bounded log");
            log.Clear(); Check(log.Text == "", "clear log");
            Console.WriteLine("Feature checks passed.");
            return 0;
        }
        finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
    }
}
