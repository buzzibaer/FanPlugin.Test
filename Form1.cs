using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace FanPlugin.Test
{
    public partial class Form1 : Form
    {
        private readonly SettingsStore store;
        private readonly TesterSettings settings;
        private readonly BoundedLog log = new BoundedLog();
        private readonly object[] devices = new object[4];
        private bool closing;
        private TabPage[] tabPages { get { return new[] { tabV2, tabV3, tab20320, tabFanHttp }; } }

        public Form1() : this(null) { }

        public Form1(string settingsPath)
        {
            store = new SettingsStore(settingsPath);
            settings = store.Load();
            InitializeComponent();
            txtFanHttpIp.TextChanged += (sender, args) => ClearFanHttpFiles();
            txtFanHttpPort.TextChanged += (sender, args) => ClearFanHttpFiles();
            for (int i = 0; i < 4; i++) LoadTab(i);
            tabs.SelectedIndex = settings.SelectedTab;
            FormClosing += (sender, args) =>
            {
                closing = true;
                SaveSettings();
            };
            tabs.SelectedIndexChanged += (sender, args) =>
            {
                settings.SelectedTab = tabs.SelectedIndex;
                buttonResetDefaults.Enabled = tabs.SelectedTab.Enabled;
                SaveSettings();
            };
        }

        private TextBox[][] Fields
        {
            get
            {
                return new[]
                {
                    new[] { txtV2Ip, txtV2Port, txtV2ConnectTimeout, txtV2SocketTimeout, textBox1 },
                    new[] { txtV3Ip, txtV3Port, txtV3ConnectTimeout, txtV3SocketTimeout, textBox3 },
                    new[] { txt20320Ip, txt20320Port, txt20320ConnectTimeout, txt20320SocketTimeout, txt20320VideoId },
                    new[] { txtFanHttpIp, txtFanHttpPort, txtFanHttpConnectTimeout, txtFanHttpSocketTimeout, txtFanHttpVideoId }
                };
            }
        }

        private void LoadTab(int index)
        {
            TabSettings value = settings.Tabs[index];
            TextBox[] fields = Fields[index];
            fields[0].Text = value.Ip;
            fields[1].Text = value.Port.ToString(CultureInfo.InvariantCulture);
            fields[2].Text = value.ConnectTimeoutMs.ToString(CultureInfo.InvariantCulture);
            fields[3].Text = value.SocketTimeoutMs.ToString(CultureInfo.InvariantCulture);
            fields[4].Text = value.VideoId;
        }

        private bool TryReadTab(int index, out TabSettings value, out string error, bool requireVideo = true)
        {
            TextBox[] fields = Fields[index];
            value = new TabSettings();
            int port, connect, socket, video;
            if (!SettingsStore.IsIPv4(fields[0].Text.Trim()))
            {
                error = "Server IP must be a literal IPv4 address.";
                return false;
            }
            if (!int.TryParse(fields[1].Text, NumberStyles.None, CultureInfo.InvariantCulture, out port) || port < 1 || port > 65535)
            {
                error = "Server Port must be an integer from 1 to 65535.";
                return false;
            }
            if (!int.TryParse(fields[2].Text, NumberStyles.None, CultureInfo.InvariantCulture, out connect) || connect < 1)
            {
                error = "Connect Timeout ms must be a positive integer.";
                return false;
            }
            if (!int.TryParse(fields[3].Text, NumberStyles.None, CultureInfo.InvariantCulture, out socket) || socket < 1)
            {
                error = "Socket Timeout ms must be a positive integer.";
                return false;
            }
            if (!int.TryParse(fields[4].Text, NumberStyles.None, CultureInfo.InvariantCulture, out video) || video < 0 || video > 99)
            {
                if (requireVideo)
                {
                    error = "Video ID must be an integer from 0 to 99.";
                    return false;
                }
            }

            value.Ip = fields[0].Text.Trim();
            value.Port = port;
            value.ConnectTimeoutMs = connect;
            value.SocketTimeoutMs = socket;
            value.VideoId = video.ToString(CultureInfo.InvariantCulture);
            error = null;
            return true;
        }

        private void SaveSettings()
        {
            if (IsDisposed || Disposing) return;
            for (int i = 0; i < 4; i++)
            {
                TabSettings current;
                string ignored;
                if (TryReadTab(i, out current, out ignored))
                {
                    settings.Tabs[i] = current;
                }
            }
            try { store.Save(settings); }
            catch (Exception ex) { AppendLog("Settings save failed: " + ex.Message); }
        }

        private void AppendLog(string text)
        {
            if (IsDisposed || Disposing) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string>(AppendLog), text); }
                catch (InvalidOperationException) { }
                return;
            }
            log.Add(text);
            tbLog.Text = log.Text;
            tbLog.SelectionStart = tbLog.TextLength;
            tbLog.ScrollToCaret();
        }

        private async void Run(int index, string action, Func<object, string> operation, bool playback = false, Action<string> onResult = null)
        {
            if (IsDisposed || Disposing || closing || tabPages[index].Enabled == false) return;

            TabSettings config;
            string error;
            if (!TryReadTab(index, out config, out error, playback))
            {
                AppendLog(DateTime.Now.ToString("o") + " | " + tabPages[index].Text + " | Invalid configuration: " + error);
                return;
            }

            string tabName = tabPages[index].Text;
            string endpoint = (index == 3 ? "http://" : "tcp://") + config.Ip + ":" +
                config.Port.ToString(CultureInfo.InvariantCulture);
            if (playback) action += " " + config.VideoId;
            tabPages[index].Enabled = false;
            buttonResetDefaults.Enabled = false;
            Stopwatch timer = Stopwatch.StartNew();
            AppendLog(DateTime.Now.ToString("o") + " | " + tabName + " | " + endpoint + " | " + action + " | Started");

            try
            {
                string result = await Task.Run(() =>
                {
                    ConfigureDevice(index, config);
                    return operation(devices[index]);
                });
                if (!IsDisposed && !Disposing)
                {
                    AppendLog(DateTime.Now.ToString("o") + " | " + tabName + " | " + endpoint + " | " + action +
                        " | Result: " + result + " | " + timer.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms");
                    onResult?.Invoke(result);
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed && !Disposing)
                    AppendLog(DateTime.Now.ToString("o") + " | " + tabName + " | " + endpoint + " | " + action +
                        " | Error: " + ex.Message + " | " + timer.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms");
            }
            finally
            {
                timer.Stop();
                if (!IsDisposed && !Disposing && !closing)
                {
                    tabPages[index].Enabled = true;
                    buttonResetDefaults.Enabled = tabs.SelectedTab.Enabled;
                }
            }
        }

        private void ConfigureDevice(int index, TabSettings config)
        {
            if (index == 0)
            {
                if (devices[index] == null) devices[index] = new FanPlugin.Wrapper.Fan();
                var fan = (FanPlugin.Wrapper.Fan)devices[index];
                fan.ServerIp = config.Ip; fan.ServerPort = config.Port;
                fan.ConnectTimeoutMs = config.ConnectTimeoutMs; fan.SocketTimeoutMs = config.SocketTimeoutMs;
            }
            else if (index == 1)
            {
                if (devices[index] == null) devices[index] = new FanPlugin.Wrapper.FanV3();
                var fan = (FanPlugin.Wrapper.FanV3)devices[index];
                fan.ServerIp = config.Ip; fan.ServerPort = config.Port;
                fan.ConnectTimeoutMs = config.ConnectTimeoutMs; fan.SocketTimeoutMs = config.SocketTimeoutMs;
            }
            else if (index == 2)
            {
                if (devices[index] == null) devices[index] = new FanPlugin.Wrapper.Fan20320();
                var fan = (FanPlugin.Wrapper.Fan20320)devices[index];
                fan.ServerIp = config.Ip; fan.ServerPort = config.Port;
                fan.ConnectTimeoutMs = config.ConnectTimeoutMs; fan.SocketTimeoutMs = config.SocketTimeoutMs;
            }
            else
            {
                if (devices[index] == null) devices[index] = new FanPlugin.Wrapper.FanHttp();
                var fan = (FanPlugin.Wrapper.FanHttp)devices[index];
                fan.ServerIp = config.Ip; fan.ServerPort = config.Port;
                fan.ConnectTimeoutMs = config.ConnectTimeoutMs; fan.SocketTimeoutMs = config.SocketTimeoutMs;
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string id = textBox1.Text.Trim();
            Run(0, "Play video", f => ((FanPlugin.Wrapper.Fan)f).playVideoWithId(id), true);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Run(0, "Single video mode", f => ((FanPlugin.Wrapper.Fan)f).selectSingleVideoPlaybackMode());
        }

        private void button3_Click(object sender, EventArgs e)
        {
            Run(0, "Get file list", f => ((FanPlugin.Wrapper.Fan)f).getFileListFromFan());
        }

        private void button4_Click(object sender, EventArgs e)
        {
            Run(0, "Play last video", f => ((FanPlugin.Wrapper.Fan)f).playLastFromFan());
        }

        private void button5_Click(object sender, EventArgs e)
        {
            Run(0, "Play old video", f => ((FanPlugin.Wrapper.Fan)f).playOldFromFan());
        }

        private void button6_Click(object sender, EventArgs e)
        {
            Run(0, "Loop video mode", f => ((FanPlugin.Wrapper.Fan)f).selectLoopVideoPlaybackMode());
        }

        private void button9_Click(object sender, EventArgs e)
        {
            string id = textBox3.Text.Trim();
            Run(1, "Play video", f => ((FanPlugin.Wrapper.FanV3)f).playVideoWithId(id), true);
        }

        private void button12_Click(object sender, EventArgs e)
        {
            Run(1, "Get file list", f => ((FanPlugin.Wrapper.FanV3)f).getFileListFromFan());
        }

        private void button11_Click(object sender, EventArgs e)
        {
            Run(1, "Play last video", f => ((FanPlugin.Wrapper.FanV3)f).playLastFromFan());
        }

        private void button8_Click(object sender, EventArgs e)
        {
            Run(1, "Power on", f => ((FanPlugin.Wrapper.FanV3)f).sendPowerOn());
        }

        private void button7_Click(object sender, EventArgs e)
        {
            Run(1, "Power off", f => ((FanPlugin.Wrapper.FanV3)f).sendPowerOff());
        }

        private void button10_Click(object sender, EventArgs e)
        {
            Run(1, "Play old video", f => ((FanPlugin.Wrapper.FanV3)f).playOldFromFan());
        }

        private void buttonFan20320Play_Click(object sender, EventArgs e)
        {
            string id = txt20320VideoId.Text.Trim();
            Run(2, "Play video", f => ((FanPlugin.Wrapper.Fan20320)f).playVideoWithId(id), true);
        }

        private void buttonFanHttpFileList_Click(object sender, EventArgs e)
        {
            Run(3, "Get file list", f => ((FanPlugin.Wrapper.FanHttp)f).getFileListFromFan(), onResult: result =>
            {
                ClearFanHttpFiles();
                if (!result.StartsWith("[", StringComparison.Ordinal)) return;
                fanHttpFiles.Items.AddRange(new JavaScriptSerializer().Deserialize<string[]>(result));
                if (fanHttpFiles.Items.Count > 0) fanHttpFiles.SelectedIndex = 0;
            });
        }

        private void ClearFanHttpFiles()
        {
            fanHttpFiles.SelectedIndex = -1;
            fanHttpFiles.Items.Clear();
        }

        private void buttonFanHttpPlaySelected_Click(object sender, EventArgs e)
        {
            string filename = fanHttpFiles.SelectedItem as string;
            if (filename == null) return;
            Run(3, "Play file " + filename, f => ((FanPlugin.Wrapper.FanHttp)f).playVideoWithName(filename));
        }

        private void buttonFanHttpStatus_Click(object sender, EventArgs e)
        {
            Run(3, "Get playback status", f => ((FanPlugin.Wrapper.FanHttp)f).getPlaybackStatus());
        }

        private void buttonFanHttpPlay_Click(object sender, EventArgs e)
        {
            string id = txtFanHttpVideoId.Text.Trim();
            Run(3, "Play video", f => ((FanPlugin.Wrapper.FanHttp)f).playVideoWithId(id), true);
        }

        private void buttonCopyConfig_Click(object sender, EventArgs e)
        {
            int index = tabs.SelectedIndex;
            TextBox[] fields = Fields[index];
            try
            {
                Clipboard.SetText(PupScriptExporter.Export(index, fields[0].Text.Trim(), fields[1].Text, fields[2].Text, fields[3].Text));
                AppendLog("PupScript configuration copied.");
            }
            catch (Exception ex) { AppendLog("Configuration copy failed: " + ex.Message); }
        }

        private void buttonCopyLog_Click(object sender, EventArgs e)
        {
            try
            {
                Clipboard.SetText(log.Text);
                AppendLog("Log copied.");
            }
            catch (Exception ex) { AppendLog("Log copy failed: " + ex.Message); }
        }

        private void buttonClearLog_Click(object sender, EventArgs e)
        {
            log.Clear();
            tbLog.Clear();
        }

        private void buttonSaveLog_Click(object sender, EventArgs e)
        {
            try
            {
                using (var dialog = new SaveFileDialog { Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*", FileName = "FanPlugin.Test.log" })
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                        File.WriteAllText(dialog.FileName, log.Text, new UTF8Encoding(false));
                }
            }
            catch (Exception ex) { AppendLog("Log save failed: " + ex.Message); }
        }

        private void buttonResetDefaults_Click(object sender, EventArgs e)
        {
            int index = tabs.SelectedIndex;
            if (IsDisposed || Disposing || !tabPages[index].Enabled) return;
            settings.Tabs[index] = new TesterSettings().Tabs[index];
            LoadTab(index);
            SaveSettings();
        }

        private void radioActionV2Single(object sender, EventArgs e) { button2_Click(sender, e); }
        private void radioActionV2Loop(object sender, EventArgs e) { button6_Click(sender, e); }
        private void radioActionV3Single(object sender, EventArgs e) { Run(1, "Single video mode", f => ((FanPlugin.Wrapper.FanV3)f).selectSingleVideoPlaybackMode()); }
        private void radioActionV3Loop(object sender, EventArgs e) { Run(1, "Loop video mode", f => ((FanPlugin.Wrapper.FanV3)f).selectLoopVideoPlaybackMode()); }
    }
}
