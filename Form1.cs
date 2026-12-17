using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FanPlugin.Test
{
    public partial class Form1 : Form
    {
        private readonly SettingsStore store;
        private readonly TesterSettings settings;
        private readonly BoundedLog log = new BoundedLog();
        private readonly SemaphoreSlim[] gates = { new SemaphoreSlim(1), new SemaphoreSlim(1), new SemaphoreSlim(1), new SemaphoreSlim(1) };
        private readonly object[] devices = new object[4];

        public Form1() : this(null) { }
        public Form1(string settingsPath)
        {
            store = new SettingsStore(settingsPath);
            settings = store.Load();
            InitializeComponent();
            LoadTab(0); LoadTab(1); LoadTab(2); LoadTab(3);
            tabs.SelectedIndex = settings.SelectedTab;
            FormClosing += (s, e) => SaveAll();
            tabs.SelectedIndexChanged += (s, e) => { settings.SelectedTab = tabs.SelectedIndex; SaveAll(); };
            Shown += (s, e) => { };
        }

        private TextBox[][] Fields { get { return new[] { new[] {txtV2Ip,txtV2Port,txtV2ConnectTimeout,txtV2SocketTimeout,textBox1}, new[] {txtV3Ip,txtV3Port,txtV3ConnectTimeout,txtV3SocketTimeout,textBox3}, new[] {txt20320Ip,txt20320Port,txt20320ConnectTimeout,txt20320SocketTimeout,txt20320VideoId}, new[] {txtFanHttpIp,txtFanHttpPort,txtFanHttpConnectTimeout,txtFanHttpSocketTimeout,txtFanHttpVideoId} }; } }
        private void LoadTab(int i) { var s=settings.Tabs[i]; var f=Fields[i]; f[0].Text=s.Ip; f[1].Text=s.Port.ToString(CultureInfo.InvariantCulture); f[2].Text=s.ConnectTimeoutMs.ToString(CultureInfo.InvariantCulture); f[3].Text=s.SocketTimeoutMs.ToString(CultureInfo.InvariantCulture); f[4].Text=s.VideoId; }
        private void CaptureSettings()
        {
            for(int i=0;i<4;i++){var f=Fields[i]; var s=settings.Tabs[i]; s.Ip=f[0].Text.Trim(); int n; if(int.TryParse(f[1].Text,out n))s.Port=n; if(int.TryParse(f[2].Text,out n))s.ConnectTimeoutMs=n; if(int.TryParse(f[3].Text,out n))s.SocketTimeoutMs=n; s.VideoId=f[4].Text;}
        }
        private void SaveAll(){CaptureSettings(); try{store.Save(settings);}catch(Exception ex){if(!IsDisposed) AppendLog("Settings save failed: "+ex.Message);}}
        private void AppendLog(string text)
        {
            if (IsDisposed || Disposing) return;
            if (InvokeRequired) { try { BeginInvoke(new Action<string>(AppendLog), text); } catch { } return; }
            log.Add(text); tbLog.Text=log.Text; tbLog.SelectionStart=tbLog.TextLength; tbLog.ScrollToCaret();
        }
        private void Run(int tab, string action, Func<object,string> op)
        {
            var f=Fields[tab]; var ip=f[0].Text.Trim(); int port,connect,socket;
            if(!SettingsStore.IsIPv4(ip)||!int.TryParse(f[1].Text,out port)||port<1||port>65535||!int.TryParse(f[2].Text,out connect)||connect<1||!int.TryParse(f[3].Text,out socket)||socket<1){AppendLog(DateTime.Now.ToString("o")+" | "+tabs.TabPages[tab].Text+" | Invalid configuration");return;}
            var tabName=tabs.TabPages[tab].Text; var endpoint="http://"+ip+":"+port; var timer=Stopwatch.StartNew(); AppendLog(DateTime.Now.ToString("o")+" | "+tabName+" | "+endpoint+" | "+action+" | started");
            Task.Run(() =>
            {
                gates[tab].Wait();
                string result; string status="OK";
                try {
                    if(devices[tab]==null) devices[tab]=tab==0?(object)new FanPlugin.Wrapper.Fan():tab==1?(object)new FanPlugin.Wrapper.FanV3():tab==2?(object)new FanPlugin.Wrapper.Fan20320():new FanPlugin.Wrapper.FanHttp();
                    dynamic fan=devices[tab]; fan.ServerIp=ip; fan.ServerPort=port; fan.ConnectTimeoutMs=connect; fan.SocketTimeoutMs=socket;
                    result=op(fan);
                } catch(Exception ex){status="FAILED";result=ex.Message;} finally{gates[tab].Release();}
                timer.Stop(); AppendLog(DateTime.Now.ToString("o")+" | "+tabName+" | "+endpoint+" | "+action+" | "+status+": "+result+" | "+timer.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture)+" ms");
            });
        }
        private void button1_Click(object s,EventArgs e){var id=textBox1.Text;Run(0,"Play video",f=>((FanPlugin.Wrapper.Fan)f).playVideoWithId(id));}
        private void button2_Click(object s,EventArgs e){Run(0,"Single video mode",f=>((FanPlugin.Wrapper.Fan)f).selectSingleVideoPlaybackMode());}
        private void button3_Click(object s,EventArgs e){Run(0,"Get file list",f=>((FanPlugin.Wrapper.Fan)f).getFileListFromFan());}
        private void button4_Click(object s,EventArgs e){Run(0,"Play last video",f=>((FanPlugin.Wrapper.Fan)f).playLastFromFan());}
        private void button5_Click(object s,EventArgs e){Run(0,"Play old video",f=>((FanPlugin.Wrapper.Fan)f).playOldFromFan());}
        private void button6_Click(object s,EventArgs e){Run(0,"Loop video mode",f=>((FanPlugin.Wrapper.Fan)f).selectLoopVideoPlaybackMode());}
        private void button9_Click(object s,EventArgs e){var id=textBox3.Text;Run(1,"Play video",f=>((FanPlugin.Wrapper.FanV3)f).playVideoWithId(id));}
        private void button12_Click(object s,EventArgs e){Run(1,"Get file list",f=>((FanPlugin.Wrapper.FanV3)f).getFileListFromFan());}
        private void button11_Click(object s,EventArgs e){Run(1,"Play last video",f=>((FanPlugin.Wrapper.FanV3)f).playLastFromFan());}
        private void button8_Click(object s,EventArgs e){Run(1,"Power on",f=>((FanPlugin.Wrapper.FanV3)f).sendPowerOn());}
        private void button7_Click(object s,EventArgs e){Run(1,"Power off",f=>((FanPlugin.Wrapper.FanV3)f).sendPowerOff());}
        private void button10_Click(object s,EventArgs e){Run(1,"Play old video",f=>((FanPlugin.Wrapper.FanV3)f).playOldFromFan());}
        private void buttonFan20320Play_Click(object s,EventArgs e){var id=txt20320VideoId.Text;Run(2,"Play video",f=>((FanPlugin.Wrapper.Fan20320)f).playVideoWithId(id));}
        private void buttonFanHttpFileList_Click(object s,EventArgs e){Run(3,"Get file list",f=>((FanPlugin.Wrapper.FanHttp)f).getFileListFromFan());}
        private void buttonFanHttpStatus_Click(object s,EventArgs e){Run(3,"Get playback status",f=>((FanPlugin.Wrapper.FanHttp)f).getPlaybackStatus());}
        private void buttonFanHttpPlay_Click(object s,EventArgs e){var id=txtFanHttpVideoId.Text;Run(3,"Play video",f=>((FanPlugin.Wrapper.FanHttp)f).playVideoWithId(id));}
        private void buttonCopyConfig_Click(object s,EventArgs e)
        {
            var i=tabs.SelectedIndex; var f=Fields[i];
            try { Clipboard.SetText(PupScriptExporter.Export(i,f[0].Text.Trim(),f[1].Text,f[2].Text,f[3].Text)); AppendLog("PupScript configuration copied."); }
            catch(Exception ex){AppendLog("Configuration export failed: "+ex.Message);}
        }
        private void buttonClearLog_Click(object s,EventArgs e){log.Clear();tbLog.Clear();}
        private void buttonSaveLog_Click(object s,EventArgs e){using(var d=new SaveFileDialog{Filter="Text files (*.txt)|*.txt|All files (*.*)|*.*",FileName="FanPlugin.Test.log"})if(d.ShowDialog(this)==DialogResult.OK)File.WriteAllText(d.FileName,log.Text,new UTF8Encoding(false));}
        private void buttonResetDefaults_Click(object s,EventArgs e){var i=tabs.SelectedIndex; settings.Tabs[i]=new TesterSettings().Tabs[i]; LoadTab(i); SaveAll();}
    }
}
