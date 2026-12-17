using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Xml.Linq;

namespace FanPlugin.Test
{
    public sealed class TabSettings
    {
        public string Ip = "192.168.4.1";
        public int Port;
        public int ConnectTimeoutMs = 3000;
        public int SocketTimeoutMs = 3000;
        public string VideoId = "5";
    }

    public sealed class TesterSettings
    {
        public int SelectedTab;
        public readonly TabSettings[] Tabs = {
            new TabSettings { Port = 5233, VideoId = "6" },
            new TabSettings { Port = 5233, VideoId = "6" },
            new TabSettings { Port = 20320 },
            new TabSettings { Port = 80 }
        };
    }

    public sealed class SettingsStore
    {
        public readonly string Path;
        public SettingsStore(string path = null)
        {
            Path = path ?? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FanPlugin.Test", "settings.xml");
        }
        public TesterSettings Load()
        {
            var result = new TesterSettings();
            try
            {
                var root = XElement.Load(Path);
                int selected;
                if (int.TryParse((string)root.Attribute("selectedTab"), out selected) && selected >= 0 && selected < 4) result.SelectedTab = selected;
                foreach (var e in root.Elements("tab"))
                {
                    int i, port, connect, socket;
                    if (!int.TryParse((string)e.Attribute("index"), out i) || i < 0 || i > 3) continue;
                    var s = result.Tabs[i];
                    var ip = (string)e.Attribute("ip");
                    if (IsIPv4(ip)) s.Ip = ip;
                    if (int.TryParse((string)e.Attribute("port"), out port) && port > 0 && port <= 65535) s.Port = port;
                    if (int.TryParse((string)e.Attribute("connect"), out connect) && connect > 0) s.ConnectTimeoutMs = connect;
                    if (int.TryParse((string)e.Attribute("socket"), out socket) && socket > 0) s.SocketTimeoutMs = socket;
                    var id = (string)e.Attribute("videoId");
                    int parsed;
                    if (int.TryParse(id, out parsed) && parsed >= 0 && parsed <= 99) s.VideoId = id;
                }
            }
            catch { }
            return result;
        }
        public void Save(TesterSettings settings)
        {
            var root = new XElement("settings", new XAttribute("selectedTab", settings.SelectedTab));
            for (int i = 0; i < 4; i++)
            {
                var s = settings.Tabs[i];
                root.Add(new XElement("tab", new XAttribute("index", i), new XAttribute("ip", s.Ip),
                    new XAttribute("port", s.Port), new XAttribute("connect", s.ConnectTimeoutMs),
                    new XAttribute("socket", s.SocketTimeoutMs), new XAttribute("videoId", s.VideoId)));
            }
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
            new XDocument(root).Save(Path);
        }
        public static bool IsIPv4(string ip)
        {
            IPAddress address;
            return IPAddress.TryParse(ip, out address) && address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork &&
                address.ToString() == ip;
        }
    }

    public static class PupScriptExporter
    {
        public static string Export(int tab, string ip, string port, string connect, string socket)
        {
            if (tab < 0 || tab > 3 || !SettingsStore.IsIPv4(ip)) throw new ArgumentException("A literal IPv4 address is required.");
            int p, c, s;
            int[] ports = { 5233, 5233, 20320, 80 };
            if (!int.TryParse(port, NumberStyles.None, CultureInfo.InvariantCulture, out p) || p != ports[tab] ||
                !int.TryParse(connect, NumberStyles.None, CultureInfo.InvariantCulture, out c) || c <= 0 ||
                !int.TryParse(socket, NumberStyles.None, CultureInfo.InvariantCulture, out s) || s <= 0)
                throw new ArgumentException("Port or timeout is invalid.");
            return "var serverIp = \"" + ip + "\";\nvar serverPort = " + p.ToString(CultureInfo.InvariantCulture) +
                ";\nvar connectTimeoutMs = " + c.ToString(CultureInfo.InvariantCulture) +
                ";\nvar socketTimeoutMs = " + s.ToString(CultureInfo.InvariantCulture) +
                ";\nvar fanModel = " + new[] { "2", "3", "20320", "80" }[tab] + ";";
        }
    }

    public sealed class BoundedLog
    {
        private readonly int capacity;
        private readonly Queue<string> lines = new Queue<string>();
        public BoundedLog(int capacity = 1000) { this.capacity = Math.Max(1, capacity); }
        public void Add(string line) { lines.Enqueue(line); while (lines.Count > capacity) lines.Dequeue(); }
        public void Clear() { lines.Clear(); }
        public string Text { get { return string.Join(Environment.NewLine, lines.ToArray()); } }
    }
}
