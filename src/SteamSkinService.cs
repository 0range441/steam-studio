using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace SteamStudio
{
    internal sealed class CdpTarget
    {
        public string id { get; set; }
        public string title { get; set; }
        public string type { get; set; }
        public string url { get; set; }
        public string webSocketDebuggerUrl { get; set; }
    }

    internal sealed class SteamSkinService
    {
        private readonly SteamService _steam;
        private readonly Settings _settings;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        private readonly Dictionary<string, DateTime> _lastInjected = new Dictionary<string, DateTime>();
        private readonly object _gate = new object();
        private Timer _timer;
        private string _css = "";
        private string _version = "";
        private string _themeKey = "";
        private bool _busy;
        private bool _lastActive;
        private string _lastMessage = "";

        public event Action<bool, string> StateChanged;

        public SteamSkinService(SteamService steam, Settings settings)
        {
            _steam = steam;
            _settings = settings;
        }

        public int Port
        {
            get { return _settings.InterfacePort <= 0 ? 27333 : _settings.InterfacePort; }
        }

        public void Start()
        {
            if (_timer != null) return;
            _timer = new Timer(OnTimer, null, 1200, 3000);
        }

        public void Stop()
        {
            if (_timer != null)
            {
                _timer.Dispose();
                _timer = null;
            }
        }

        private async void OnTimer(object state)
        {
            if (!_settings.InterfaceEnabled) return;
            try { await ApplyNow(false).ConfigureAwait(false); }
            catch { }
        }

        public async Task<bool> ApplyNow(bool force)
        {
            if (!_settings.InterfaceEnabled)
            {
                await RemoveNow().ConfigureAwait(false);
                return false;
            }

            lock (_gate)
            {
                if (_busy) return false;
                _busy = true;
            }

            try
            {
                string key = ThemeKey();
                if (force || key != _themeKey || string.IsNullOrEmpty(_css))
                {
                    using (var bg = LoadThemeBackground())
                    {
                        if (bg == null) { SetState(false, "Нет фона для интерфейса"); return false; }
                        _css = ThemeCssBuilder.Build(_settings, bg, out _version);
                    }
                    _themeKey = key;
                    _lastInjected.Clear();
                }

                int port = FindPort();
                if (port <= 0)
                {
                    SetState(false, "Интерфейс: перезапусти Steam");
                    return false;
                }

                var targets = GetTargets(port).Where(IsThemeTarget).ToList();
                if (targets.Count == 0)
                {
                    SetState(false, "Интерфейс: страница Steam не найдена");
                    return false;
                }

                string expr = BuildInjectExpression(_css, _version);
                int ok = 0;
                int skipped = 0;
                var sem = new SemaphoreSlim(4);
                var tasks = new List<Task>();
                foreach (var target in targets)
                {
                    var t = target;
                    tasks.Add(Task.Run(async () =>
                    {
                        await sem.WaitAsync().ConfigureAwait(false);
                        try
                        {
                            if (!force && ShouldSkip(t)) { Interlocked.Increment(ref skipped); return; }
                            string result = await InjectAsync(t.webSocketDebuggerUrl, expr).ConfigureAwait(false);
                            if (result == "ok" || result == "cached")
                            {
                                lock (_gate) { _lastInjected[t.id] = DateTime.UtcNow; Interlocked.Increment(ref ok); }
                            }
                        }
                        catch { }
                        finally { sem.Release(); }
                    }));
                }
                await Task.WhenAll(tasks).ConfigureAwait(false);
                sem.Dispose();

                if (ok > 0 || skipped >= targets.Count)
                {
                    SetState(true, "Интерфейс: активен");
                    return true;
                }
                SetState(false, "Интерфейс: перезапусти Steam");
                return false;
            }
            catch
            {
                SetState(false, "Интерфейс: ошибка подключения");
                return false;
            }
            finally
            {
                lock (_gate) _busy = false;
            }
        }

        public async Task RemoveNow()
        {
            try
            {
                int port = FindPort();
                if (port <= 0) { SetState(false, "Интерфейс: выключен"); return; }
                var targets = GetTargets(port);
                string expr = RemoveExpression;
                foreach (var target in targets)
                {
                    try { await InjectAsync(target.webSocketDebuggerUrl, expr).ConfigureAwait(false); }
                    catch { }
                }
            }
            catch { }
            SetState(false, "Интерфейс: выключен");
        }

        public bool IsCdpAvailable()
        {
            return FindPort() > 0;
        }

        public bool ConfigureSteamAutostart(out string error)
        {
            error = "";
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key == null) { error = "Раздел автозапуска недоступен"; return false; }
                    var current = key.GetValue("Steam") as string;
                    if (string.IsNullOrWhiteSpace(current)) return true;

                    if (!_settings.SteamAutostartManaged)
                    {
                        _settings.SteamAutostartOriginal = current;
                        _settings.SteamAutostartManaged = true;
                        _settings.Save();
                    }

                    string exe = Path.Combine(_steam.SteamPath, "steam.exe");
                    string value = "\"" + exe + "\" -cef-enable-debugging -devtools-port=" + Port + " -silent";
                    key.SetValue("Steam", value, RegistryValueKind.String);
                    return true;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public bool RestoreSteamAutostart(out string error)
        {
            error = "";
            if (!_settings.SteamAutostartManaged) return true;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key != null && !string.IsNullOrWhiteSpace(_settings.SteamAutostartOriginal))
                        key.SetValue("Steam", _settings.SteamAutostartOriginal, RegistryValueKind.String);
                }
                _settings.SteamAutostartManaged = false;
                _settings.SteamAutostartOriginal = "";
                _settings.Save();
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public bool RestartSteamWithDebug(out string error)
        {
            error = "";
            try
            {
                var exe = Path.Combine(_steam.SteamPath, "steam.exe");
                if (_steam.IsRunning)
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = exe,
                            Arguments = "-shutdown",
                            UseShellExecute = true
                        });
                    }
                    catch { }
                    for (int i = 0; i < 60; i++)
                    {
                        Thread.Sleep(250);
                        if (!_steam.IsRunning) break;
                    }
                    if (_steam.IsRunning)
                    {
                        error = "Steam не закрылся. Закрой его вручную и повтори.";
                        return false;
                    }
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = "-cef-enable-debugging -devtools-port=" + Port,
                    UseShellExecute = true
                });

                for (int i = 0; i < 40; i++)
                {
                    Thread.Sleep(500);
                    if (FindPort() > 0) return true;
                }
                error = "Steam запущен, но режим оформления не ответил.";
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private Image LoadThemeBackground()
        {
            try
            {
                if (!string.IsNullOrEmpty(_settings.BackgroundPath) && File.Exists(_settings.BackgroundPath))
                    return ThemeRenderer.LoadBackground(_settings.BackgroundPath, 1920);
            }
            catch { }
            int idx = _settings.PresetIndex < 0 ? 0 : _settings.PresetIndex;
            return ThemeRenderer.CreatePreset(idx, _settings.Accent);
        }

        private string ThemeKey()
        {
            long ticks = 0;
            long length = 0;
            try
            {
                if (!string.IsNullOrEmpty(_settings.BackgroundPath) && File.Exists(_settings.BackgroundPath))
                {
                    var fi = new FileInfo(_settings.BackgroundPath);
                    ticks = fi.LastWriteTimeUtc.Ticks;
                    length = fi.Length;
                }
            }
            catch { }
            return string.Join("|", new[]
            {
                _settings.InterfaceStyle.ToString(),
                _settings.Accent.ToArgb().ToString(),
                _settings.Overlay.ToString(),
                _settings.PresetIndex.ToString(),
                _settings.BackgroundPath ?? "",
                ticks.ToString(),
                length.ToString()
            });
        }

        private static bool IsThemeTarget(CdpTarget t)
        {
            if (t == null) return false;
            string title = t.title ?? "";
            if (title == "Steam" || title == "Войти в Steam" || title == "SharedJSContext") return true;
            if (title.IndexOf("Добро пожаловать в Steam", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        private bool ShouldSkip(CdpTarget t)
        {
            lock (_gate)
            {
                DateTime when;
                if (_lastInjected.TryGetValue(t.id, out when) && (DateTime.UtcNow - when).TotalSeconds < 8)
                    return true;
            }
            return false;
        }

        private int FindPort()
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT CommandLine FROM Win32_Process WHERE Name='steam.exe'"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        var cmd = obj["CommandLine"] as string;
                        if (string.IsNullOrEmpty(cmd)) continue;
                        var m = Regex.Match(cmd, @"-devtools-port=(\d+)");
                        if (m.Success)
                        {
                            int p;
                            if (int.TryParse(m.Groups[1].Value, out p) && TestPort(p)) return p;
                        }
                    }
                }
            }
            catch { }

            foreach (var p in new[] { _settings.InterfacePort, 27333, 23456 })
            {
                if (p > 0 && TestPort(p)) return p;
            }
            return 0;
        }

        private bool TestPort(int port)
        {
            try
            {
                var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + port + "/json");
                req.Proxy = null;
                req.Timeout = 900;
                req.ReadWriteTimeout = 900;
                req.KeepAlive = false;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    string text = reader.ReadToEnd();
                    return text.IndexOf("webSocketDebuggerUrl", StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch { return false; }
        }

        private List<CdpTarget> GetTargets(int port)
        {
            var list = new List<CdpTarget>();
            try
            {
                var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + port + "/json");
                req.Proxy = null;
                req.Timeout = 1500;
                req.ReadWriteTimeout = 1500;
                req.KeepAlive = false;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    string text = reader.ReadToEnd();
                    var arr = _json.Deserialize<CdpTarget[]>(text);
                    if (arr != null) list.AddRange(arr);
                }
            }
            catch { }

            return list.Where(t => t != null && t.type == "page" &&
                                    !string.IsNullOrEmpty(t.webSocketDebuggerUrl) &&
                                    !(t.url ?? "").StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                       .ToList();
        }

        private async Task<string> InjectAsync(string wsUrl, string expression)
        {
            if (string.IsNullOrEmpty(wsUrl)) return "no-url";
            using (var ws = new ClientWebSocket())
            using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(8)))
            {
                try
                {
                    ws.Options.SetRequestHeader("Origin", "http://127.0.0.1");
                    await ws.ConnectAsync(new Uri(wsUrl), cts.Token).ConfigureAwait(false);
                    var payload = _json.Serialize(new Dictionary<string, object>
                    {
                        { "id", 1 },
                        { "method", "Runtime.evaluate" },
                        { "params", new Dictionary<string, object>
                            {
                                { "expression", expression },
                                { "returnByValue", true }
                            }
                        }
                    });
                    var bytes = Encoding.UTF8.GetBytes(payload);
                    await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cts.Token).ConfigureAwait(false);

                    var buffer = new byte[8192];
                    var sb = new StringBuilder();
                    while (ws.State == WebSocketState.Open)
                    {
                        var result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token).ConfigureAwait(false);
                        if (result.MessageType == WebSocketMessageType.Close) break;
                        sb.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                        if (!result.EndOfMessage) continue;
                        string msg = sb.ToString();
                        if (msg.IndexOf("\"id\":1", StringComparison.Ordinal) >= 0)
                        {
                            if (msg.IndexOf("exceptionDetails", StringComparison.Ordinal) >= 0) return "js-error";
                            if (msg.IndexOf("\"value\":\"ok\"", StringComparison.Ordinal) >= 0) return "ok";
                            if (msg.IndexOf("\"value\":\"cached\"", StringComparison.Ordinal) >= 0) return "cached";
                            return "unknown";
                        }
                        sb.Clear();
                    }
                }
                catch { return "error"; }
            }
            return "error";
        }

        private void SetState(bool active, string message)
        {
            bool changed;
            lock (_gate)
            {
                changed = _lastActive != active || _lastMessage != message;
                _lastActive = active;
                _lastMessage = message;
            }
            if (!changed) return;
            var handler = StateChanged;
            if (handler != null) handler(active, message);
        }

        private string BuildInjectExpression(string css, string version)
        {
            string b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(css));
            var sb = new StringBuilder();
            sb.Append("(function(){");
            sb.Append("var v='").Append(version).Append("';");
            sb.Append("var s=document.getElementById('oblock-theme');");
            sb.Append("if(s&&s.getAttribute('data-v')===v&&document.documentElement.getAttribute('data-oblock')==='1')return 'cached';");
            sb.Append("if(s)s.remove();");
            sb.Append("var b=atob('").Append(b64).Append("');");
            sb.Append("var u=new Uint8Array(b.length);for(var i=0;i<b.length;i++)u[i]=b.charCodeAt(i);");
            sb.Append("s=document.createElement('style');s.id='oblock-theme';s.setAttribute('data-v',v);");
            sb.Append("s.textContent=new TextDecoder('utf-8').decode(u);document.head.appendChild(s);");
            sb.Append("document.documentElement.setAttribute('data-oblock','1');");
            sb.Append(Tagger);
            sb.Append("return 'ok';})()");
            return sb.ToString();
        }

        private const string RemoveExpression = @"(function(){var s=document.getElementById('oblock-theme');if(s)s.remove();document.documentElement.removeAttribute('data-oblock');var a=document.querySelectorAll('[data-oblock-root],[data-oblock-topbar],[data-oblock-bottombar],[data-oblock-side],[data-oblock-main],[data-oblock-panel]');for(var i=0;i<a.length;i++){a[i].removeAttribute('data-oblock-root');a[i].removeAttribute('data-oblock-topbar');a[i].removeAttribute('data-oblock-bottombar');a[i].removeAttribute('data-oblock-side');a[i].removeAttribute('data-oblock-main');a[i].removeAttribute('data-oblock-panel');}return 'ok';})()";

        private const string Tagger = @"(function(){
  var w=window.innerWidth,h=window.innerHeight;
  function mark(el,a){if(!el.hasAttribute(a))el.setAttribute(a,'');}
  var divs=document.querySelectorAll('div'),big=null,bigArea=0;
  for(var i=0;i<divs.length;i++){
    var el=divs[i],r=el.getBoundingClientRect();
    if(r.width<100||r.height<20)continue;
    var cs=getComputedStyle(el),bg=cs.backgroundColor;
    if(r.width>w*0.92&&r.height>h*0.8&&(bg==='rgb(0, 0, 0)'||bg==='rgb(23, 29, 37)'))mark(el,'data-oblock-root');
    if(r.width>w*0.75&&r.height<=100&&r.top<120)mark(el,'data-oblock-topbar');
    if(r.width>w*0.75&&r.height<=100&&r.bottom>h-120)mark(el,'data-oblock-bottombar');
    if(r.left<230&&r.width>120&&r.width<330&&r.height>h*0.35)mark(el,'data-oblock-side');
    if(r.width>w*0.45&&r.height>h*0.45&&bg==='rgb(34, 36, 42)')mark(el,'data-oblock-main');
    if(r.width>w*0.5&&r.height>h*0.4&&cs.backgroundImage&&cs.backgroundImage.indexOf('linear-gradient')>=0){
      var ar=r.width*r.height;if(ar>bigArea){bigArea=ar;big=el;}
    }
  }
  if(big)mark(big,'data-oblock-main');
  var panels=document.querySelectorAll('.Panel');
  for(var j=0;j<panels.length;j++){var pr=panels[j].getBoundingClientRect();if(pr.width>90&&pr.height>55)panels[j].setAttribute('data-oblock-panel','');}
})();";
    }
}