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
            string[] models = { "2", "3", "20320", "80" };
            for (int i = 0; i < models.Length; i++)
            {
                string newline = Environment.NewLine;
                string expected = "var FAN_HARDWARE_VERSION = " + models[i] + ";" + newline +
                    "var FAN_SERVER_IP_OVERRIDE = \"192.168.1.2\";" + newline +
                    "var FAN_SERVER_PORT_OVERRIDE = 12345;" + newline +
                    "var FAN_CONNECT_TIMEOUT_OVERRIDE = 1000;" + newline +
                    "var FAN_SOCKET_TIMEOUT_OVERRIDE = 2000;";
                Check(PupScriptExporter.Export(i, "192.168.1.2", "12345", "1000", "2000") == expected, "exact PupScript export tab " + i);
                Check(PupScriptExporter.Export(i, "192.168.1.2", "1", "1000", "2000").Contains("FAN_SERVER_PORT_OVERRIDE = 1;"), "minimum custom port");
                Check(PupScriptExporter.Export(i, "192.168.1.2", "65535", "1000", "2000").Contains("FAN_SERVER_PORT_OVERRIDE = 65535;"), "maximum custom port");
            }
            bool rejected = false;
            try { PupScriptExporter.Export(0, "192.168.1.2\";alert(1);//", "5233", "1000", "2000"); }
            catch (ArgumentException) { rejected = true; }
            Check(rejected, "export rejects injected address");
            var log = new BoundedLog(2, 8);
            log.Add("one"); log.Add("two"); log.Add("three");
            Check(log.Text == "three", "bounded log character limit");
            log.Clear(); Check(log.Text == "", "clear log");
            log.Add("123456789012345");
            Check(log.Text.Length == 8 && log.Text.StartsWith("12345"), "oversized entry remains visible");
            Console.WriteLine("Feature checks passed.");
            return 0;
        }
        finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
    }
}
