using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;
using WinTimer = System.Windows.Forms.Timer;

[assembly: AssemblyTitle("OpenRGB Accent Sync")]
[assembly: AssemblyProduct("OpenRGB Accent Sync")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace OpenRGBAccentSync
{
    // ------------------------------------------------------------------ infraestrutura

    static class Native
    {
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr handle);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
    }

    static class AppInfo
    {
        public const string Version = "1.0";
        public static string Dir { get { return Path.GetDirectoryName(Application.ExecutablePath); } }
    }

    static class Log
    {
        static readonly object gate = new object();
        public static string FilePath { get { return Path.Combine(AppInfo.Dir, "sync.log"); } }
        public static void Write(string message)
        {
            try
            {
                lock (gate)
                {
                    FileInfo fi = new FileInfo(FilePath);
                    if (fi.Exists && fi.Length > 512 * 1024) File.Delete(FilePath);
                    File.AppendAllText(FilePath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch { }
        }
    }

    static class Res
    {
        public static Icon LoadIcon(int size)
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("AppIcon.ico"))
                {
                    if (s == null) return null;
                    return new Icon(s, size, size);
                }
            }
            catch { return null; }
        }
    }

    // Idiomas: segue o idioma de exibição do Windows (pt, en ou es; outros usam inglês).
    // Pode ser forçado com "Language": "pt" | "en" | "es" no config.json.
    static class Loc
    {
        static int lang = 1;
        static readonly Dictionary<string, string[]> Map = Build();

        static Loc() { Init("auto"); }

        public static void Init(string pref)
        {
            string code = pref;
            if (string.IsNullOrEmpty(code) || code.Equals("auto", StringComparison.OrdinalIgnoreCase))
                code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            if (code == null) code = "";
            code = code.ToLowerInvariant();
            if (code == "pt") lang = 0;
            else if (code == "es") lang = 2;
            else lang = 1;
        }

        public static string T(string key)
        {
            string[] v;
            if (Map.TryGetValue(key, out v)) return v[lang];
            return key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }

        static void Add(Dictionary<string, string[]> m, string key, string pt, string en, string es)
        {
            m[key] = new string[] { pt, en, es };
        }

        static Dictionary<string, string[]> Build()
        {
            Dictionary<string, string[]> m = new Dictionary<string, string[]>();
            Add(m, "ui_subtitle", "Seus LEDs seguem a cor de destaque do Windows", "Your LEDs follow the Windows accent color", "Sus LED siguen el color de énfasis de Windows");
            Add(m, "ui_accent", "COR DE DESTAQUE DO WINDOWS", "WINDOWS ACCENT COLOR", "COLOR DE ÉNFASIS DE WINDOWS");
            Add(m, "st_checking", "Verificando...", "Checking...", "Comprobando...");
            Add(m, "ui_effect", "EFEITO", "EFFECT", "EFECTO");
            Add(m, "fx_static", "Estático", "Static", "Estático");
            Add(m, "fx_wave", "Onda", "Wave", "Onda");
            Add(m, "fx_breath", "Respiração", "Breathing", "Respiración");
            Add(m, "ui_speed", "Velocidade", "Speed", "Velocidad");
            Add(m, "ui_transition", "Duração da transição de cor", "Color transition duration", "Duración de la transición de color");
            Add(m, "ui_instant", "Instantânea", "Instant", "Instantánea");
            Add(m, "ui_options", "OPÇÕES", "OPTIONS", "OPCIONES");
            Add(m, "ui_autosync", "Sincronização automática", "Automatic sync", "Sincronización automática");
            Add(m, "ui_startup", "Iniciar com o Windows", "Start with Windows", "Iniciar con Windows");
            Add(m, "ui_trayStart", "Iniciar minimizado na bandeja", "Start minimized to tray", "Iniciar minimizado en la bandeja");
            Add(m, "ui_change", "Alterar", "Change", "Cambiar");
            Add(m, "ui_notset", "Não configurado", "Not set", "Sin configurar");
            Add(m, "ui_syncnow", "Sincronizar agora", "Sync now", "Sincronizar ahora");
            Add(m, "ui_hide", "Ir para a bandeja", "Go to tray", "Ir a la bandeja");
            Add(m, "ui_log", "Abrir log", "Open log", "Abrir registro");
            Add(m, "ui_footer", "Fechar a janela mantém o programa ativo na bandeja do sistema.", "Closing the window keeps the program running in the system tray.", "Cerrar la ventana mantiene el programa activo en la bandeja del sistema.");
            Add(m, "ui_dlgtitle", "Selecione o OpenRGB.exe", "Select OpenRGB.exe", "Seleccione OpenRGB.exe");
            Add(m, "tray_open", "Abrir OpenRGB Accent Sync", "Open OpenRGB Accent Sync", "Abrir OpenRGB Accent Sync");
            Add(m, "tray_pause", "Pausar sincronização", "Pause sync", "Pausar sincronización");
            Add(m, "tray_resume", "Retomar sincronização", "Resume sync", "Reanudar sincronización");
            Add(m, "tray_fx", "Efeito", "Effect", "Efecto");
            Add(m, "tray_exit", "Sair", "Exit", "Salir");
            Add(m, "tray_balloon", "O programa continua ativo na bandeja do sistema.", "The program keeps running in the system tray.", "El programa sigue activo en la bandeja del sistema.");
            Add(m, "st_trayhidden", "Iniciará escondido na bandeja", "Will start hidden in the tray", "Se iniciará oculto en la bandeja");
            Add(m, "st_trayshown", "Iniciará com a janela aberta", "Will start with the window open", "Se iniciará con la ventana abierta");
            Add(m, "st_selectpath", "Selecione o OpenRGB.exe em Alterar", "Select OpenRGB.exe using Change", "Seleccione OpenRGB.exe con Cambiar");
            Add(m, "st_syncing", "Sincronizando...", "Syncing...", "Sincronizando...");
            Add(m, "st_paused", "Sincronização pausada", "Sync paused", "Sincronización en pausa");
            Add(m, "st_enabled", "Sincronização ativada", "Sync enabled", "Sincronización activada");
            Add(m, "st_startup_on", "Inicialização automática ativada", "Start with Windows enabled", "Inicio automático activado");
            Add(m, "st_startup_off", "Inicialização automática desativada", "Start with Windows disabled", "Inicio automático desactivado");
            Add(m, "st_pathsaved", "Caminho do OpenRGB salvo", "OpenRGB path saved", "Ruta de OpenRGB guardada");
            Add(m, "st_restarting", "OpenRGB fechado; reiniciando...", "OpenRGB was closed; restarting...", "OpenRGB se cerró; reiniciando...");
            Add(m, "st_synced", "Sincronizado", "Synced", "Sincronizado");
            Add(m, "st_launching", "Iniciando o OpenRGB...", "Starting OpenRGB...", "Iniciando OpenRGB...");
            Add(m, "st_transition", "Transição de cor...", "Color transition...", "Transición de color...");
            Add(m, "err_accent", "Cor de destaque do Windows não encontrada no registro.", "Windows accent color not found in the registry.", "No se encontró el color de énfasis de Windows en el registro.");
            Add(m, "err_path", "Caminho do OpenRGB.exe inválido. Clique em Alterar para selecioná-lo.", "Invalid OpenRGB.exe path. Click Change to select it.", "Ruta de OpenRGB.exe no válida. Haga clic en Cambiar para seleccionarla.");
            Add(m, "err_nostart", "O OpenRGB não iniciou em até 25 segundos.", "OpenRGB did not start within 25 seconds.", "OpenRGB no se inició en 25 segundos.");
            Add(m, "err_timeout", "O OpenRGB CLI não respondeu a tempo.", "The OpenRGB CLI did not respond in time.", "OpenRGB CLI no respondió a tiempo.");
            Add(m, "err_cli", "OpenRGB CLI retornou código {0}.", "OpenRGB CLI returned code {0}.", "OpenRGB CLI devolvió el código {0}.");
            Add(m, "log_cfg_invalid", "Configuração inválida: {0}", "Invalid configuration: {0}", "Configuración no válida: {0}");
            Add(m, "log_cfg_save", "Falha ao salvar a configuração: {0}", "Failed to save configuration: {0}", "Error al guardar la configuración: {0}");
            Add(m, "log_error", "ERRO: {0}", "ERROR: {0}", "ERROR: {0}");
            Add(m, "log_device", "Dispositivo {0}: {1} | modos: {2}", "Device {0}: {1} | modes: {2}", "Dispositivo {0}: {1} | modos: {2}");
            Add(m, "log_nodev", "Nenhum dispositivo/modo detectado via --list-devices; os efeitos usarão o fallback.", "No device/mode detected via --list-devices; effects will use the fallback.", "No se detectó ningún dispositivo/modo con --list-devices; los efectos usarán el método alternativo.");
            Add(m, "log_applied", "Cor aplicada: #{0} (efeito: {1})", "Color applied: #{0} (effect: {1})", "Color aplicado: #{0} (efecto: {1})");
            Add(m, "log_launching", "Iniciando OpenRGB.", "Starting OpenRGB.", "Iniciando OpenRGB.");
            Add(m, "log_launched", "OpenRGB iniciado.", "OpenRGB started.", "OpenRGB iniciado.");
            Add(m, "log_listfail", "Falha ao listar os dispositivos: {0}", "Failed to list devices: {0}", "Error al listar los dispositivos: {0}");
            Add(m, "log_cli_nospeed", "CLI retornou código {0}; tentando sem --speed.", "CLI returned code {0}; retrying without --speed.", "CLI devolvió el código {0}; reintentando sin --speed.");
            Add(m, "log_fallback", "Usando o fallback por nome de modo.", "Using the mode-name fallback.", "Usando el método alternativo por nombre de modo.");
            Add(m, "log_started", "Interface iniciada (v{0}).", "Interface started (v{0}).", "Interfaz iniciada (v{0}).");
            Add(m, "log_accent", "Cor de destaque: {0}", "Accent color: {0}", "Color de énfasis: {0}");
            Add(m, "log_path", "Caminho atualizado: {0}", "Path updated: {0}", "Ruta actualizada: {0}");
            Add(m, "log_check", "Verificação: {0}", "Check: {0}", "Comprobación: {0}");
            Add(m, "log_trayicon", "Ícone da bandeja: {0}", "Tray icon: {0}", "Icono de la bandeja: {0}");
            Add(m, "log_unhandled", "ERRO não tratado: {0}", "Unhandled ERROR: {0}", "ERROR no controlado: {0}");
            return m;
        }
    }

    class AppConfig
    {
        public string OpenRGBPath = "";
        public bool SyncEnabled = true;
        public bool TrayStart = true;
        public string Effect = "Static";   // Static | Wave | Breathing
        public int Speed = 50;             // 1-100
        public int TransitionMs = 1500;    // 0-5000
        public string Language = "auto";   // auto | pt | en | es

        static string FilePath { get { return Path.Combine(AppInfo.Dir, "config.json"); } }

        public static string Detect()
        {
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string la = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[] candidates = new string[]
            {
                Path.Combine(pf, @"OpenRGB\OpenRGB.exe"),
                Path.Combine(la, @"Programs\OpenRGB\OpenRGB.exe"),
                Path.Combine(la, @"Programs\OpenRGB\Portable\OpenRGB.exe")
            };
            foreach (string c in candidates) { if (File.Exists(c)) return c; }
            return null;
        }

        public static AppConfig Load()
        {
            AppConfig cfg = new AppConfig();
            try
            {
                if (File.Exists(FilePath))
                {
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    Dictionary<string, object> d = ser.Deserialize<Dictionary<string, object>>(File.ReadAllText(FilePath));
                    object v;
                    if (d.TryGetValue("OpenRGBPath", out v) && v != null) cfg.OpenRGBPath = Convert.ToString(v);
                    if (d.TryGetValue("SyncEnabled", out v) && v != null) cfg.SyncEnabled = Convert.ToBoolean(v);
                    if (d.TryGetValue("TrayStart", out v) && v != null) cfg.TrayStart = Convert.ToBoolean(v);
                    if (d.TryGetValue("Effect", out v) && v != null)
                    {
                        string e = Convert.ToString(v);
                        if (e == "Static" || e == "Wave" || e == "Breathing") cfg.Effect = e;
                    }
                    if (d.TryGetValue("Speed", out v) && v != null) cfg.Speed = Math.Max(1, Math.Min(100, Convert.ToInt32(v)));
                    if (d.TryGetValue("TransitionMs", out v) && v != null) cfg.TransitionMs = Math.Max(0, Math.Min(5000, Convert.ToInt32(v)));
                    if (d.TryGetValue("Language", out v) && v != null) cfg.Language = Convert.ToString(v);
                }
            }
            catch (Exception ex) { Log.Write(Loc.F("log_cfg_invalid", ex.Message)); }
            if (string.IsNullOrEmpty(cfg.OpenRGBPath) || !File.Exists(cfg.OpenRGBPath))
            {
                string found = Detect();
                if (found != null) cfg.OpenRGBPath = found;
            }
            return cfg;
        }

        public void Save()
        {
            try
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["OpenRGBPath"] = OpenRGBPath;
                d["SyncEnabled"] = SyncEnabled;
                d["TrayStart"] = TrayStart;
                d["Effect"] = Effect;
                d["Speed"] = Speed;
                d["TransitionMs"] = TransitionMs;
                d["Language"] = Language;
                File.WriteAllText(FilePath, new JavaScriptSerializer().Serialize(d), Encoding.UTF8);
            }
            catch (Exception ex) { Log.Write(Loc.F("log_cfg_save", ex.Message)); }
        }
    }

    static class AccentColor
    {
        public static string ReadHex()
        {
            object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\DWM", "AccentColor", null);
            if (v == null) throw new Exception(Loc.T("err_accent"));
            uint n = unchecked((uint)Convert.ToInt32(v));
            int r = (int)(n & 255);
            int g = (int)((n >> 8) & 255);
            int b = (int)((n >> 16) & 255);
            return string.Format("{0:X2}{1:X2}{2:X2}", r, g, b);
        }

        public static Color ToColor(string hex)
        {
            return Color.FromArgb(Convert.ToInt32(hex.Substring(0, 2), 16), Convert.ToInt32(hex.Substring(2, 2), 16), Convert.ToInt32(hex.Substring(4, 2), 16));
        }
    }

    static class Startup
    {
        const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ValueName = "OpenRGBAccentSync";

        public static bool IsEnabled()
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(KeyPath))
            {
                return k != null && k.GetValue(ValueName) != null;
            }
        }

        public static void Set(bool enabled, bool tray)
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(KeyPath, true))
            {
                if (k == null) return;
                if (enabled) k.SetValue(ValueName, "\"" + Application.ExecutablePath + "\"" + (tray ? " --tray" : ""));
                else k.DeleteValue(ValueName, false);
            }
        }
    }

    // ------------------------------------------------------------------ motor de sincronização (OpenRGB CLI)

    class DeviceInfo
    {
        public int Index;
        public string Name;
        public List<string> Modes = new List<string>();
    }

    class CliResult
    {
        public int ExitCode;
        public string Output;
    }

    class SyncEngine
    {
        readonly AppConfig cfg;
        List<DeviceInfo> devices = new List<DeviceInfo>();
        DateTime lastLaunch = DateTime.MinValue;
        public volatile bool Busy;
        public string LastColor = "";
        public Action<string, string> Status = delegate { };
        public Action<string> Preview = delegate { };
        public Action<string> Applied = delegate { };

        public SyncEngine(AppConfig cfg) { this.cfg = cfg; }

        public bool PathValid { get { return !string.IsNullOrEmpty(cfg.OpenRGBPath) && File.Exists(cfg.OpenRGBPath); } }
        public bool CanRestart { get { return (DateTime.Now - lastLaunch).TotalSeconds > 8; } }
        public void ResetDevices() { devices = new List<DeviceInfo>(); }

        public static bool IsRunning()
        {
            Process[] ps = Process.GetProcessesByName("OpenRGB");
            bool running = ps.Length > 0;
            foreach (Process p in ps) p.Dispose();
            return running;
        }

        public void Apply(string hex, bool instant)
        {
            if (Busy) return;
            Busy = true;
            Thread t = new Thread(delegate()
            {
                try { DoApply(hex, instant); }
                catch (Exception ex)
                {
                    Log.Write(Loc.F("log_error", ex.Message));
                    Status(ex.Message, "bad");
                }
                finally { Busy = false; }
            });
            t.IsBackground = true;
            t.Start();
        }

        void DoApply(string hex, bool instant)
        {
            Status(Loc.T("st_syncing"), "normal");
            EnsureOpenRGB();
            if (cfg.Effect != "Static" && devices.Count == 0)
            {
                devices = ListDevices();
                foreach (DeviceInfo d in devices)
                    Log.Write(Loc.F("log_device", d.Index, d.Name, string.Join(", ", d.Modes.ToArray())));
                if (devices.Count == 0) Log.Write(Loc.T("log_nodev"));
            }
            if (!instant && cfg.TransitionMs > 0 && LastColor.Length > 0 && LastColor != hex)
                Transition(LastColor, hex, cfg.TransitionMs);
            ApplyEffect(hex);
            LastColor = hex;
            Applied(hex);
            Status(Loc.T("st_synced"), "ok");
            Log.Write(Loc.F("log_applied", hex, cfg.Effect));
        }

        void EnsureOpenRGB()
        {
            if (!PathValid) throw new Exception(Loc.T("err_path"));
            if (IsRunning()) return;
            Status(Loc.T("st_launching"), "normal");
            Log.Write(Loc.T("log_launching"));
            lastLaunch = DateTime.Now;
            ProcessStartInfo psi = new ProcessStartInfo(cfg.OpenRGBPath);
            psi.WorkingDirectory = Path.GetDirectoryName(cfg.OpenRGBPath);
            psi.WindowStyle = ProcessWindowStyle.Minimized;
            psi.UseShellExecute = true;
            Process started = Process.Start(psi);
            if (started != null) started.Dispose();
            DateTime limit = DateTime.Now.AddSeconds(25);
            while (!IsRunning() && DateTime.Now < limit) Thread.Sleep(350);
            if (!IsRunning()) throw new Exception(Loc.T("err_nostart"));
            Log.Write(Loc.T("log_launched"));
            devices = new List<DeviceInfo>();
            LastColor = "";
            Thread.Sleep(4000);   // tempo para o OpenRGB detectar os dispositivos
        }

        static string Quote(string v)
        {
            if (v.Length == 0 || v.IndexOf(' ') >= 0 || v.IndexOf('"') >= 0)
                return "\"" + v.Replace("\"", "\\\"") + "\"";
            return v;
        }

        static string JoinArgs(List<string> args)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string a in args)
            {
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(Quote(a));
            }
            return sb.ToString();
        }

        CliResult Cmd(params string[] args)
        {
            return Run(new List<string>(args), 20000);
        }

        CliResult Run(List<string> args, int timeoutMs)
        {
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = cfg.OpenRGBPath;
            psi.WorkingDirectory = Path.GetDirectoryName(cfg.OpenRGBPath);
            psi.Arguments = JoinArgs(args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            StringBuilder sb = new StringBuilder();
            using (Process p = Process.Start(psi))
            {
                p.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
                {
                    if (e.Data != null) { lock (sb) { sb.AppendLine(e.Data); } }
                };
                p.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) { };
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                if (!p.WaitForExit(timeoutMs))
                {
                    try { p.Kill(); } catch { }
                    throw new Exception(Loc.T("err_timeout"));
                }
                p.WaitForExit();
                CliResult r = new CliResult();
                r.ExitCode = p.ExitCode;
                lock (sb) { r.Output = sb.ToString(); }
                return r;
            }
        }

        List<DeviceInfo> ListDevices()
        {
            List<DeviceInfo> list = new List<DeviceInfo>();
            try
            {
                CliResult r = Cmd("--list-devices");
                DeviceInfo cur = null;
                foreach (string raw in r.Output.Split('\n'))
                {
                    string line = raw.TrimEnd('\r');
                    Match dm = Regex.Match(line, @"^(\d+):\s+(.+?)\s*$");
                    if (dm.Success)
                    {
                        cur = new DeviceInfo();
                        cur.Index = int.Parse(dm.Groups[1].Value);
                        cur.Name = dm.Groups[2].Value;
                        list.Add(cur);
                        continue;
                    }
                    if (cur == null) continue;
                    Match mm = Regex.Match(line, @"^\s*Modes:\s*(.*)$");
                    if (!mm.Success) continue;
                    foreach (Match tok in Regex.Matches(mm.Groups[1].Value, @"\[([^\]]+)\]|'([^']+)'|(\S+)"))
                    {
                        if (tok.Groups[1].Success) cur.Modes.Add(tok.Groups[1].Value);
                        else if (tok.Groups[2].Success) cur.Modes.Add(tok.Groups[2].Value);
                        else cur.Modes.Add(tok.Groups[3].Value);
                    }
                }
            }
            catch (Exception ex) { Log.Write(Loc.F("log_listfail", ex.Message)); }
            list.RemoveAll(delegate(DeviceInfo d) { return d.Modes.Count == 0; });
            return list;
        }

        static string SelectMode(List<string> modes, string effect)
        {
            string[] patterns;
            if (effect == "Wave") patterns = new string[] { "^wave$", "^color wave$", "^(?!.*(rainbow|spectrum)).*wave", "wave" };
            else if (effect == "Breathing") patterns = new string[] { "^breathing$", "breath", "pulse" };
            else patterns = new string[0];
            foreach (string p in patterns)
            {
                foreach (string m in modes) { if (Regex.IsMatch(m, p, RegexOptions.IgnoreCase)) return m; }
            }
            string[] fallback = new string[] { "^static$", "^direct$", "static|direct|custom" };
            foreach (string p2 in fallback)
            {
                foreach (string m2 in modes) { if (Regex.IsMatch(m2, p2, RegexOptions.IgnoreCase)) return m2; }
            }
            return null;
        }

        List<string> BuildEffectArgs(string hex, bool withSpeed)
        {
            List<string> list = new List<string>();
            foreach (DeviceInfo d in devices)
            {
                string m = SelectMode(d.Modes, cfg.Effect);
                if (m == null) continue;
                list.Add("--device"); list.Add(d.Index.ToString());
                list.Add("--mode"); list.Add(m);
                list.Add("--color"); list.Add(hex);
                if (withSpeed && !Regex.IsMatch(m, "^(static|direct|custom)", RegexOptions.IgnoreCase))
                {
                    list.Add("--speed"); list.Add(cfg.Speed.ToString());
                }
            }
            return list;
        }

        static string Blend(string from, string to, double t)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < 6; i += 2)
            {
                int a = Convert.ToInt32(from.Substring(i, 2), 16);
                int b = Convert.ToInt32(to.Substring(i, 2), 16);
                sb.Append(((int)Math.Round(a + (b - a) * t)).ToString("X2"));
            }
            return sb.ToString();
        }

        void Transition(string from, string to, int ms)
        {
            Status(Loc.T("st_transition"), "normal");
            Stopwatch sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < ms)
            {
                double t = Math.Min(1.0, sw.ElapsedMilliseconds / (double)ms);
                t = t * t * (3 - 2 * t);   // suavização (ease in/out)
                string mid = Blend(from, to, t);
                Preview(mid);
                CliResult r = Cmd("--mode", "static", "--color", mid);
                if (r.ExitCode != 0) break;
            }
        }

        void ApplyEffect(string hex)
        {
            if (cfg.Effect == "Static")
            {
                CliResult rs = Cmd("--mode", "static", "--color", hex);
                if (rs.ExitCode != 0) throw new Exception(Loc.F("err_cli", rs.ExitCode));
                return;
            }
            List<string> cmd = BuildEffectArgs(hex, true);
            if (cmd.Count > 0)
            {
                Log.Write("CLI: " + string.Join(" ", cmd.ToArray()));
                CliResult r1 = Run(cmd, 20000);
                if (r1.ExitCode == 0) return;
                Log.Write(Loc.F("log_cli_nospeed", r1.ExitCode));
                cmd = BuildEffectArgs(hex, false);
                CliResult r2 = Run(cmd, 20000);
                if (r2.ExitCode == 0) return;
            }
            // Fallback: estático em tudo e depois tenta o efeito pelo nome nos dispositivos que o suportam.
            Log.Write(Loc.T("log_fallback"));
            CliResult r3 = Cmd("--mode", "static", "--color", hex);
            if (r3.ExitCode != 0) throw new Exception(Loc.F("err_cli", r3.ExitCode));
            string[] names = (cfg.Effect == "Wave") ? new string[] { "Wave", "Color Wave" } : new string[] { "Breathing", "Pulse" };
            foreach (string n in names) Cmd("--mode", n, "--color", hex);
        }
    }

    // ------------------------------------------------------------------ tema e controles personalizados

    static class Theme
    {
        public static float K = 1f;
        public static Color Bg = Color.FromArgb(17, 18, 23);
        public static Color Card = Color.FromArgb(27, 29, 37);
        public static Color CardBorder = Color.FromArgb(42, 45, 57);
        public static Color Well = Color.FromArgb(20, 21, 27);
        public static Color Text = Color.FromArgb(236, 238, 244);
        public static Color Muted = Color.FromArgb(140, 146, 162);
        public static Color Track = Color.FromArgb(52, 56, 70);
        public static Color Accent = Color.FromArgb(0, 120, 212);
        public static Color Ok = Color.FromArgb(70, 200, 135);
        public static Color Bad = Color.FromArgb(255, 105, 105);

        public static int S(int v) { return (int)Math.Round(v * K); }

        public static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        static double Lum(Color c) { return (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255.0; }

        // Clareia cores de destaque muito escuras para continuarem visíveis na interface escura.
        public static Color Readable(Color c)
        {
            double lum = Lum(c);
            if (lum >= 0.30) return c;
            float f = (float)Math.Min(0.8, (0.30 - lum) / (1.0 - lum) + 0.1);
            return Mix(c, Color.White, f);
        }

        // Cor do texto sobre o destaque (escuro quando o destaque é muito claro).
        public static Color OnAccent
        {
            get { return Lum(Accent) > 0.62 ? Color.FromArgb(20, 22, 28) : Color.White; }
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            if (r.Width < 1f) r.Width = 1f;
            if (r.Height < 1f) r.Height = 1f;
            float d = radius * 2f;
            if (d > r.Height) d = r.Height;
            if (d > r.Width) d = r.Width;
            if (d < 1f) d = 1f;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    class BufferedControl : Control
    {
        public BufferedControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
            Font = new Font("Segoe UI", 9f);
        }

        protected void Prep(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);
        }
    }

    class Card : BufferedControl
    {
        public string Title = "";

        public Card() { BackColor = Theme.Bg; }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Prep(g);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath gp = Theme.Round(r, Theme.S(14)))
            {
                using (SolidBrush fill = new SolidBrush(Theme.Card)) g.FillPath(fill, gp);
                using (Pen border = new Pen(Theme.CardBorder)) g.DrawPath(border, gp);
            }
            if (Title.Length > 0)
            {
                using (SolidBrush tb = new SolidBrush(Theme.Muted))
                using (Font f = new Font("Segoe UI Semibold", 8f))
                    g.DrawString(Title, f, tb, Theme.S(18), Theme.S(14));
            }
        }
    }

    class ColorOrb : BufferedControl
    {
        Color val = Color.FromArgb(0, 120, 212);

        public Color Value
        {
            get { return val; }
            set { val = value; Invalidate(); }
        }

        public ColorOrb() { Size = new Size(Theme.S(88), Theme.S(88)); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Prep(g);
            float cx = Width / 2f;
            float cy = Height / 2f;
            float big = Width / 2f - 1f;
            using (GraphicsPath glow = new GraphicsPath())
            {
                glow.AddEllipse(cx - big, cy - big, 2f * big, 2f * big);
                using (PathGradientBrush pgb = new PathGradientBrush(glow))
                {
                    pgb.CenterColor = Color.FromArgb(120, val);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, val) };
                    g.FillPath(pgb, glow);
                }
            }
            float r = big * 0.62f;
            RectangleF rect = new RectangleF(cx - r, cy - r, 2f * r, 2f * r);
            using (LinearGradientBrush lb = new LinearGradientBrush(rect, Theme.Mix(val, Color.White, 0.25f), val, 90f))
                g.FillEllipse(lb, rect);
            using (Pen p = new Pen(Color.FromArgb(90, 255, 255, 255), Theme.S(2)))
                g.DrawEllipse(p, rect);
        }
    }

    class ToggleSwitch : BufferedControl
    {
        bool isChecked;
        float pos;
        readonly WinTimer anim = new WinTimer();
        public event EventHandler CheckedChanged;   // disparado só por ação do usuário

        public ToggleSwitch()
        {
            Cursor = Cursors.Hand;
            Size = new Size(Theme.S(44), Theme.S(24));
            anim.Interval = 15;
            anim.Tick += delegate
            {
                float target = isChecked ? 1f : 0f;
                float diff = target - pos;
                if (Math.Abs(diff) < 0.05f) { pos = target; anim.Stop(); }
                else pos += diff * 0.35f;
                Invalidate();
            };
        }

        public bool Checked
        {
            get { return isChecked; }
            set { isChecked = value; pos = value ? 1f : 0f; Invalidate(); }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            isChecked = !isChecked;
            anim.Start();
            EventHandler h = CheckedChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) anim.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Prep(g);
            float h = Height - 1f;
            float w = Width - 1f;
            Color track = Theme.Mix(Theme.Track, Theme.Accent, pos);
            using (GraphicsPath gp = Theme.Round(new RectangleF(0.5f, 0.5f, w, h), h / 2f))
            using (SolidBrush b = new SolidBrush(track))
                g.FillPath(b, gp);
            float d = Height - Theme.S(8);
            float x = Theme.S(4) + pos * (Width - Theme.S(8) - d);
            using (SolidBrush kb = new SolidBrush(Color.White))
                g.FillEllipse(kb, x, (Height - d) / 2f, d, d);
        }
    }

    class FlatSlider : BufferedControl
    {
        int min = 0;
        int max = 100;
        int val = 0;
        bool dragging;
        public event EventHandler ValueChanged;   // disparado só por ação do usuário

        public int Minimum { get { return min; } set { min = value; Invalidate(); } }
        public int Maximum { get { return max; } set { max = value; Invalidate(); } }
        public int Value
        {
            get { return val; }
            set { val = Math.Max(min, Math.Min(max, value)); Invalidate(); }
        }

        public FlatSlider()
        {
            Cursor = Cursors.Hand;
            Height = Theme.S(24);
        }

        int PadX { get { return Theme.S(9); } }

        void SetFromX(int x)
        {
            double span = Math.Max(1, Width - 2 * PadX);
            double t = Math.Max(0.0, Math.Min(1.0, (x - PadX) / span));
            int nv = min + (int)Math.Round(t * (max - min));
            if (nv != val)
            {
                val = nv;
                Invalidate();
                EventHandler h = ValueChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left) return;
            dragging = true;
            Capture = true;
            SetFromX(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging) SetFromX(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
            Capture = false;
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Prep(g);
            float cy = Height / 2f;
            float th = Theme.S(6);
            float x0 = PadX;
            float x1 = Width - PadX;
            float frac = max > min ? (val - min) / (float)(max - min) : 0f;
            float xv = x0 + (x1 - x0) * frac;
            Color fill = Enabled ? Theme.Accent : Theme.Mix(Theme.Track, Theme.Muted, 0.35f);
            using (GraphicsPath trackPath = Theme.Round(new RectangleF(x0, cy - th / 2f, x1 - x0, th), th / 2f))
            using (SolidBrush tb = new SolidBrush(Theme.Track))
                g.FillPath(tb, trackPath);
            if (xv > x0 + 1f)
            {
                using (GraphicsPath fillPath = Theme.Round(new RectangleF(x0, cy - th / 2f, xv - x0, th), th / 2f))
                using (SolidBrush fb = new SolidBrush(fill))
                    g.FillPath(fb, fillPath);
            }
            float r = Theme.S(8);
            Color thumb = Enabled ? Color.White : Theme.Mix(Theme.Track, Theme.Muted, 0.6f);
            using (SolidBrush thb = new SolidBrush(thumb))
                g.FillEllipse(thb, xv - r, cy - r, r * 2f, r * 2f);
        }
    }

    class Segmented : BufferedControl
    {
        string[] items = new string[0];
        int sel;
        public event EventHandler SelectedIndexChanged;   // disparado só por ação do usuário

        public string[] Items { get { return items; } set { items = value; Invalidate(); } }
        public int SelectedIndex { get { return sel; } set { sel = value; Invalidate(); } }

        public Segmented()
        {
            Cursor = Cursors.Hand;
            Height = Theme.S(36);
            Font = new Font("Segoe UI Semibold", 9.5f);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (items.Length == 0 || e.Button != MouseButtons.Left) return;
            int idx = Math.Min(items.Length - 1, Math.Max(0, e.X * items.Length / Math.Max(1, Width)));
            if (idx != sel)
            {
                sel = idx;
                Invalidate();
                EventHandler h = SelectedIndexChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Prep(g);
            RectangleF all = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath wellPath = Theme.Round(all, Theme.S(10)))
            using (SolidBrush wb = new SolidBrush(Theme.Well))
                g.FillPath(wb, wellPath);
            if (items.Length == 0) return;
            float segW = all.Width / items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                RectangleF r = new RectangleF(all.X + i * segW + 3f, all.Y + 3f, segW - 6f, all.Height - 6f);
                if (i == sel)
                {
                    using (GraphicsPath selPath = Theme.Round(r, Theme.S(8)))
                    using (SolidBrush sb = new SolidBrush(Theme.Accent))
                        g.FillPath(sb, selPath);
                }
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    using (SolidBrush txt = new SolidBrush(i == sel ? Theme.OnAccent : Theme.Muted))
                        g.DrawString(items[i], Font, txt, r, sf);
                }
            }
        }
    }

    class FlatButton : BufferedControl
    {
        bool hover;
        bool down;
        public bool Primary;

        public FlatButton()
        {
            Cursor = Cursors.Hand;
            Height = Theme.S(40);
            Font = new Font("Segoe UI Semibold", 9.5f);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; down = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); down = true; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); down = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Prep(g);
            Color fill = Primary ? Theme.Accent : Color.FromArgb(40, 44, 56);
            if (down) fill = Theme.Mix(fill, Color.Black, 0.2f);
            else if (hover) fill = Theme.Mix(fill, Color.White, 0.1f);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath gp = Theme.Round(r, Theme.S(10)))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, gp);
                if (!Primary) { using (Pen p = new Pen(Theme.CardBorder)) g.DrawPath(p, gp); }
            }
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                using (SolidBrush tb = new SolidBrush(Primary ? Theme.OnAccent : Theme.Text))
                    g.DrawString(Text, Font, tb, new RectangleF(0f, 0f, Width, Height), sf);
            }
        }
    }

    static class IconFactory
    {
        static Color Hsv(double h, double s, double v)
        {
            double c = v * s;
            double x = c * (1 - Math.Abs((h / 60.0) % 2 - 1));
            double m = v - c;
            double r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; }
            else if (h < 120) { r = x; g = c; }
            else if (h < 180) { g = c; b = x; }
            else if (h < 240) { g = x; b = c; }
            else if (h < 300) { r = x; b = c; }
            else { r = c; b = x; }
            return Color.FromArgb((int)((r + m) * 255), (int)((g + m) * 255), (int)((b + m) * 255));
        }

        // Ícone da bandeja: anel de cores + ponto central com a cor de destaque atual.
        public static Icon Make(Color center, int size)
        {
            if (size < 16) size = 16;
            using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    float pen = Math.Max(2f, size * 0.22f);
                    RectangleF r = new RectangleF(pen / 2f + 0.5f, pen / 2f + 0.5f, size - pen - 1f, size - pen - 1f);
                    for (int i = 0; i < 36; i++)
                    {
                        using (Pen p = new Pen(Hsv(i * 10.0, 0.85, 1.0), pen))
                            g.DrawArc(p, r, i * 10f, 11f);
                    }
                    float inner = size * 0.42f;
                    using (SolidBrush b = new SolidBrush(center))
                        g.FillEllipse(b, (size - inner) / 2f, (size - inner) / 2f, inner, inner);
                }
                IntPtr h = bmp.GetHicon();
                try { return (Icon)Icon.FromHandle(h).Clone(); }
                finally { Native.DestroyIcon(h); }
            }
        }
    }

    // ------------------------------------------------------------------ janela principal

    class MainForm : Form
    {
        static readonly string[] EffectKeys = new string[] { "Static", "Wave", "Breathing" };
        string[] effectNames;

        readonly AppConfig cfg;
        readonly SyncEngine engine;
        readonly NotifyIcon tray = new NotifyIcon();
        readonly WinTimer pollTimer = new WinTimer();
        readonly WinTimer applyTimer = new WinTimer();
        readonly EventWaitHandle showEvent;
        bool startHidden;
        bool allowExit;
        bool balloonShown;
        Icon trayIcon;

        PictureBox logo;
        Label title, subtitle;
        Card hero, effectCard, optCard;
        ColorOrb orb;
        Label hexLabel, caption, statusDot, statusText;
        Segmented effectSeg;
        FlatSlider speedSlider, transSlider;
        Label speedLabel, speedValue, transLabel, transValue;
        ToggleSwitch syncToggle, startupToggle, trayToggle;
        Label pathCaption, pathValue;
        FlatButton changeBtn, syncNowBtn, hideBtn, logBtn;
        ToolStripMenuItem miSync;
        ToolStripMenuItem[] miEffects;

        public MainForm(bool startHidden, EventWaitHandle showEvent)
        {
            this.startHidden = startHidden;
            this.showEvent = showEvent;
            cfg = AppConfig.Load();
            engine = new SyncEngine(cfg);
            Loc.Init(cfg.Language);
            effectNames = new string[] { Loc.T("fx_static"), Loc.T("fx_wave"), Loc.T("fx_breath") };

            Text = "OpenRGB Accent Sync";
            Font = new Font("Segoe UI", 9f);
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(Theme.S(460), Theme.S(680));
            Icon formIcon = Res.LoadIcon(32);
            if (formIcon != null) Icon = formIcon;

            BuildUi();
            BuildTray();
            IntPtr forceHandle = Handle;   // garante o handle mesmo iniciando escondido (necessário para BeginInvoke)

            engine.Status = delegate(string t, string k) { Ui(delegate { SetStatus(t, k); }); };
            engine.Preview = delegate(string hex) { Ui(delegate { PreviewColor(hex); }); };
            engine.Applied = delegate(string hex) { Ui(delegate { UpdateTheme(hex); }); };

            StartBackground();
        }

        // ---------------------------------------------------------- construção da interface

        static Point P(int x, int y) { return new Point(Theme.S(x), Theme.S(y)); }
        static Size Sz(int w, int h) { return new Size(Theme.S(w), Theme.S(h)); }

        static Label MakeLabel(Control parent, string text, float pt, bool bold, Color color, int x, int y, int w, int h)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = false;
            l.Font = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", pt);
            l.ForeColor = color;
            l.BackColor = (parent is Card) ? Theme.Card : Theme.Bg;
            l.Location = P(x, y);
            l.Size = Sz(w, h);
            parent.Controls.Add(l);
            return l;
        }

        void BuildUi()
        {
            int M = 20;
            int CW = 420;

            // cabeçalho
            logo = new PictureBox();
            logo.SizeMode = PictureBoxSizeMode.Zoom;
            logo.BackColor = Theme.Bg;
            logo.Location = P(M, 16);
            logo.Size = Sz(40, 40);
            Icon logoIcon = Res.LoadIcon(64);
            if (logoIcon != null) logo.Image = logoIcon.ToBitmap();
            Controls.Add(logo);
            title = MakeLabel(this, "OpenRGB Accent Sync", 15f, true, Theme.Text, 70, 14, 340, 28);
            subtitle = MakeLabel(this, Loc.T("ui_subtitle"), 8.5f, false, Theme.Muted, 72, 43, 340, 18);

            // cor atual
            hero = new Card();
            hero.Location = P(M, 72);
            hero.Size = Sz(CW, 112);
            Controls.Add(hero);
            orb = new ColorOrb();
            orb.Location = P(14, 12);
            hero.Controls.Add(orb);
            caption = MakeLabel(hero, Loc.T("ui_accent"), 8f, true, Theme.Muted, 118, 20, 280, 16);
            hexLabel = MakeLabel(hero, "#0078D4", 26f, true, Theme.Text, 116, 36, 280, 44);
            statusDot = MakeLabel(hero, "\u25CF", 9f, false, Theme.Muted, 118, 83, 16, 18);
            statusText = MakeLabel(hero, Loc.T("st_checking"), 9f, false, Theme.Muted, 134, 83, 270, 18);
            statusText.AutoEllipsis = true;

            // efeito
            effectCard = new Card();
            effectCard.Title = Loc.T("ui_effect");
            effectCard.Location = P(M, 196);
            effectCard.Size = Sz(CW, 190);
            Controls.Add(effectCard);
            effectSeg = new Segmented();
            effectSeg.Items = effectNames;
            effectSeg.Location = P(18, 38);
            effectSeg.Size = Sz(CW - 36, 36);
            effectCard.Controls.Add(effectSeg);
            speedLabel = MakeLabel(effectCard, Loc.T("ui_speed"), 9f, false, Theme.Text, 18, 86, 200, 18);
            speedValue = MakeLabel(effectCard, "50%", 9f, true, Theme.Muted, CW - 18 - 100, 86, 100, 18);
            speedValue.TextAlign = ContentAlignment.TopRight;
            speedSlider = new FlatSlider();
            speedSlider.Minimum = 1;
            speedSlider.Maximum = 100;
            speedSlider.Location = P(18, 106);
            speedSlider.Size = Sz(CW - 36, 24);
            effectCard.Controls.Add(speedSlider);
            transLabel = MakeLabel(effectCard, Loc.T("ui_transition"), 9f, false, Theme.Text, 18, 138, 260, 18);
            transValue = MakeLabel(effectCard, "1,5 s", 9f, true, Theme.Muted, CW - 18 - 100, 138, 100, 18);
            transValue.TextAlign = ContentAlignment.TopRight;
            transSlider = new FlatSlider();
            transSlider.Minimum = 0;
            transSlider.Maximum = 50;
            transSlider.Location = P(18, 158);
            transSlider.Size = Sz(CW - 36, 24);
            effectCard.Controls.Add(transSlider);

            // opções
            optCard = new Card();
            optCard.Title = Loc.T("ui_options");
            optCard.Location = P(M, 398);
            optCard.Size = Sz(CW, 196);
            Controls.Add(optCard);
            int tx = CW - 18 - 44;
            Label l1 = MakeLabel(optCard, Loc.T("ui_autosync"), 9.5f, false, Theme.Text, 18, 36, 280, 24);
            l1.TextAlign = ContentAlignment.MiddleLeft;
            syncToggle = new ToggleSwitch();
            syncToggle.Location = P(tx, 36);
            optCard.Controls.Add(syncToggle);
            Label l2 = MakeLabel(optCard, Loc.T("ui_startup"), 9.5f, false, Theme.Text, 18, 70, 280, 24);
            l2.TextAlign = ContentAlignment.MiddleLeft;
            startupToggle = new ToggleSwitch();
            startupToggle.Location = P(tx, 70);
            optCard.Controls.Add(startupToggle);
            Label l3 = MakeLabel(optCard, Loc.T("ui_trayStart"), 9.5f, false, Theme.Text, 18, 104, 280, 24);
            l3.TextAlign = ContentAlignment.MiddleLeft;
            trayToggle = new ToggleSwitch();
            trayToggle.Location = P(tx, 104);
            optCard.Controls.Add(trayToggle);
            Panel divider = new Panel();
            divider.BackColor = Theme.CardBorder;
            divider.Location = P(18, 142);
            divider.Size = new Size(Theme.S(CW - 36), 1);
            optCard.Controls.Add(divider);
            pathCaption = MakeLabel(optCard, "OPENRGB.EXE", 8f, true, Theme.Muted, 18, 152, 200, 16);
            pathValue = MakeLabel(optCard, "", 9f, false, Theme.Text, 18, 170, 290, 18);
            pathValue.AutoEllipsis = true;
            changeBtn = new FlatButton();
            changeBtn.BackColor = Theme.Card;
            changeBtn.Text = Loc.T("ui_change");
            changeBtn.Location = P(CW - 18 - 84, 152);
            changeBtn.Size = Sz(84, 34);
            optCard.Controls.Add(changeBtn);

            // botões
            syncNowBtn = new FlatButton();
            syncNowBtn.BackColor = Theme.Bg;
            syncNowBtn.Primary = true;
            syncNowBtn.Text = Loc.T("ui_syncnow");
            syncNowBtn.Location = P(M, 606);
            syncNowBtn.Size = Sz(190, 40);
            Controls.Add(syncNowBtn);
            hideBtn = new FlatButton();
            hideBtn.BackColor = Theme.Bg;
            hideBtn.Text = Loc.T("ui_hide");
            hideBtn.Location = P(M + 200, 606);
            hideBtn.Size = Sz(130, 40);
            Controls.Add(hideBtn);
            logBtn = new FlatButton();
            logBtn.BackColor = Theme.Bg;
            logBtn.Text = Loc.T("ui_log");
            logBtn.Location = P(M + 340, 606);
            logBtn.Size = Sz(80, 40);
            Controls.Add(logBtn);
            Label footer = MakeLabel(this, Loc.T("ui_footer") + "  \u2022  v" + AppInfo.Version, 8f, false, Theme.Muted, M, 654, CW, 16);
            footer.TextAlign = ContentAlignment.TopCenter;

            // estado inicial (sem disparar eventos)
            effectSeg.SelectedIndex = Math.Max(0, Array.IndexOf(EffectKeys, cfg.Effect));
            speedSlider.Value = cfg.Speed;
            transSlider.Value = cfg.TransitionMs / 100;
            syncToggle.Checked = cfg.SyncEnabled;
            trayToggle.Checked = cfg.TrayStart;
            bool startupOn = false;
            try { startupOn = Startup.IsEnabled(); } catch { }
            startupToggle.Checked = startupOn;
            pathValue.Text = string.IsNullOrEmpty(cfg.OpenRGBPath) ? Loc.T("ui_notset") : cfg.OpenRGBPath;
            UpdateEffectUi();

            // eventos
            effectSeg.SelectedIndexChanged += delegate { SetEffect(effectSeg.SelectedIndex); };
            speedSlider.ValueChanged += delegate
            {
                cfg.Speed = speedSlider.Value;
                UpdateEffectUi();
                cfg.Save();
                if (cfg.Effect != "Static") ScheduleApply();
            };
            transSlider.ValueChanged += delegate
            {
                cfg.TransitionMs = transSlider.Value * 100;
                UpdateEffectUi();
                cfg.Save();
            };
            syncToggle.CheckedChanged += delegate { SetSync(syncToggle.Checked); };
            startupToggle.CheckedChanged += delegate { ApplyStartup(); };
            trayToggle.CheckedChanged += delegate
            {
                cfg.TrayStart = trayToggle.Checked;
                cfg.Save();
                if (startupToggle.Checked) ApplyStartup();
                SetStatus(cfg.TrayStart ? Loc.T("st_trayhidden") : Loc.T("st_trayshown"), "ok");
            };
            changeBtn.Click += delegate { ChooseOpenRgb(); };
            syncNowBtn.Click += delegate { SyncNow(); };
            hideBtn.Click += delegate { HideToTray(); };
            logBtn.Click += delegate { OpenLog(); };
        }

        void BuildTray()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            ToolStripMenuItem open = new ToolStripMenuItem(Loc.T("tray_open"));
            open.Click += delegate { ShowWindow(); };
            menu.Items.Add(open);
            ToolStripMenuItem now = new ToolStripMenuItem(Loc.T("ui_syncnow"));
            now.Click += delegate { SyncNow(); };
            menu.Items.Add(now);
            miSync = new ToolStripMenuItem(Loc.T("tray_pause"));
            miSync.Click += delegate
            {
                SetSync(!cfg.SyncEnabled);
                syncToggle.Checked = cfg.SyncEnabled;
            };
            menu.Items.Add(miSync);
            ToolStripMenuItem fx = new ToolStripMenuItem(Loc.T("tray_fx"));
            miEffects = new ToolStripMenuItem[effectNames.Length];
            for (int i = 0; i < effectNames.Length; i++)
            {
                int idx = i;
                ToolStripMenuItem item = new ToolStripMenuItem(effectNames[i]);
                item.Click += delegate
                {
                    SetEffect(idx);
                    effectSeg.SelectedIndex = idx;
                };
                miEffects[i] = item;
                fx.DropDownItems.Add(item);
            }
            menu.Items.Add(fx);
            menu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem exit = new ToolStripMenuItem(Loc.T("tray_exit"));
            exit.Click += delegate { ExitApp(); };
            menu.Items.Add(exit);
            menu.Opening += delegate(object sender, CancelEventArgs e)
            {
                miSync.Text = cfg.SyncEnabled ? Loc.T("tray_pause") : Loc.T("tray_resume");
                for (int j = 0; j < miEffects.Length; j++) miEffects[j].Checked = (EffectKeys[j] == cfg.Effect);
            };
            tray.ContextMenuStrip = menu;
            tray.Text = "OpenRGB Accent Sync";
            Icon small = Res.LoadIcon(SystemInformation.SmallIconSize.Width);
            tray.Icon = (small != null) ? small : SystemIcons.Application;
            tray.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) ShowWindow();
            };
            tray.Visible = true;
        }

        void StartBackground()
        {
            string hex = "0078D4";
            try { hex = AccentColor.ReadHex(); }
            catch (Exception ex) { Log.Write(Loc.F("log_accent", ex.Message)); }
            PreviewColor(hex);
            UpdateTheme(hex);
            Log.Write(Loc.F("log_started", AppInfo.Version));

            if (!engine.PathValid) SetStatus(Loc.T("st_selectpath"), "bad");
            else if (cfg.SyncEnabled) { SetStatus(Loc.T("st_syncing"), "normal"); engine.Apply(hex, true); }
            else SetStatus(Loc.T("st_paused"), "normal");

            pollTimer.Interval = 1500;
            pollTimer.Tick += delegate { PollTick(); };
            pollTimer.Start();

            applyTimer.Interval = 700;
            applyTimer.Tick += delegate
            {
                applyTimer.Stop();
                if (!cfg.SyncEnabled || !engine.PathValid) return;
                if (engine.Busy) { applyTimer.Start(); return; }
                try { engine.Apply(AccentColor.ReadHex(), true); }
                catch (Exception ex) { SetStatus(ex.Message, "bad"); }
            };

            // Segunda execução do programa pede para esta janela aparecer.
            EventWaitHandle ev = showEvent;
            Thread watcher = new Thread(delegate()
            {
                while (true)
                {
                    try { ev.WaitOne(); Ui(ShowWindow); }
                    catch { return; }
                }
            });
            watcher.IsBackground = true;
            watcher.Start();
        }

        // ---------------------------------------------------------- lógica

        void Ui(Action a)
        {
            try { if (IsHandleCreated && !IsDisposed) BeginInvoke(a); }
            catch { }
        }

        void PollTick()
        {
            try
            {
                string hex = AccentColor.ReadHex();
                if (!engine.Busy && hexLabel.Text != "#" + hex) PreviewColor(hex);
                if (!cfg.SyncEnabled || engine.Busy) return;
                if (!engine.PathValid) { SetStatus(Loc.T("st_selectpath"), "bad"); return; }
                if (!SyncEngine.IsRunning())
                {
                    if (engine.CanRestart)
                    {
                        SetStatus(Loc.T("st_restarting"), "normal");
                        engine.LastColor = "";
                        engine.Apply(hex, true);
                    }
                    return;
                }
                if (hex != engine.LastColor) engine.Apply(hex, false);
            }
            catch (Exception ex) { Log.Write(Loc.F("log_check", ex.Message)); }
        }

        void ScheduleApply()
        {
            applyTimer.Stop();
            applyTimer.Start();
        }

        void SetEffect(int idx)
        {
            cfg.Effect = EffectKeys[idx];
            cfg.Save();
            UpdateEffectUi();
            ScheduleApply();
        }

        void SetSync(bool on)
        {
            cfg.SyncEnabled = on;
            cfg.Save();
            SetStatus(on ? Loc.T("st_enabled") : Loc.T("st_paused"), on ? "ok" : "normal");
        }

        void UpdateEffectUi()
        {
            bool fxOn = cfg.Effect != "Static";
            speedSlider.Enabled = fxOn;
            speedLabel.ForeColor = fxOn ? Theme.Text : Theme.Muted;
            speedValue.Text = cfg.Speed + "%";
            transValue.Text = (cfg.TransitionMs == 0) ? Loc.T("ui_instant") : (cfg.TransitionMs / 1000.0).ToString("0.0") + " s";
        }

        void ApplyStartup()
        {
            try
            {
                Startup.Set(startupToggle.Checked, cfg.TrayStart);
                SetStatus(startupToggle.Checked ? Loc.T("st_startup_on") : Loc.T("st_startup_off"), "ok");
            }
            catch (Exception ex) { SetStatus(ex.Message, "bad"); }
        }

        void ChooseOpenRgb()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = Loc.T("ui_dlgtitle");
                dlg.Filter = "OpenRGB.exe|OpenRGB.exe";
                dlg.CheckFileExists = true;
                if (!string.IsNullOrEmpty(cfg.OpenRGBPath) && File.Exists(cfg.OpenRGBPath))
                    dlg.InitialDirectory = Path.GetDirectoryName(cfg.OpenRGBPath);
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                cfg.OpenRGBPath = dlg.FileName;
                pathValue.Text = cfg.OpenRGBPath;
                cfg.Save();
                engine.ResetDevices();
                engine.LastColor = "";
                Log.Write(Loc.F("log_path", cfg.OpenRGBPath));
                SetStatus(Loc.T("st_pathsaved"), "ok");
                if (cfg.SyncEnabled) SyncNow();
            }
        }

        void SyncNow()
        {
            try
            {
                if (!engine.PathValid) { SetStatus(Loc.T("st_selectpath"), "bad"); return; }
                engine.Apply(AccentColor.ReadHex(), true);
            }
            catch (Exception ex) { SetStatus(ex.Message, "bad"); }
        }

        void OpenLog()
        {
            try
            {
                if (!File.Exists(Log.FilePath)) File.WriteAllText(Log.FilePath, "", Encoding.UTF8);
                Process.Start("notepad.exe", "\"" + Log.FilePath + "\"");
            }
            catch (Exception ex) { SetStatus(ex.Message, "bad"); }
        }

        void PreviewColor(string hex)
        {
            orb.Value = AccentColor.ToColor(hex);
            hexLabel.Text = "#" + hex;
        }

        void UpdateTheme(string hex)
        {
            PreviewColor(hex);
            Theme.Accent = Theme.Readable(AccentColor.ToColor(hex));
            InvalidateAll(this);
            try
            {
                Icon ic = IconFactory.Make(AccentColor.ToColor(hex), SystemInformation.SmallIconSize.Width);
                Icon old = trayIcon;
                trayIcon = ic;
                tray.Icon = ic;
                if (old != null) old.Dispose();
            }
            catch (Exception ex) { Log.Write(Loc.F("log_trayicon", ex.Message)); }
        }

        static void InvalidateAll(Control c)
        {
            c.Invalidate();
            foreach (Control child in c.Controls) InvalidateAll(child);
        }

        void SetStatus(string text, string kind)
        {
            statusText.Text = text;
            Color dot = Theme.Muted;
            if (kind == "ok") dot = Theme.Ok;
            else if (kind == "bad") dot = Theme.Bad;
            statusDot.ForeColor = dot;
            statusText.ForeColor = (kind == "bad") ? Theme.Bad : Theme.Muted;
            string tip = "OpenRGB Accent Sync - " + text;
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            tray.Text = tip;
        }

        void ShowWindow()
        {
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        void HideToTray()
        {
            Hide();
            if (!balloonShown)
            {
                balloonShown = true;
                tray.ShowBalloonTip(1800, "OpenRGB Accent Sync", Loc.T("tray_balloon"), ToolTipIcon.Info);
            }
        }

        void ExitApp()
        {
            allowExit = true;
            Close();
        }

        // ---------------------------------------------------------- sobrescritas do Form

        protected override void SetVisibleCore(bool value)
        {
            if (startHidden)
            {
                startHidden = false;
                if (!IsHandleCreated) CreateHandle();
                value = false;
            }
            base.SetVisibleCore(value);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int on = 1;
                if (Native.DwmSetWindowAttribute(Handle, 20, ref on, 4) != 0)
                    Native.DwmSetWindowAttribute(Handle, 19, ref on, 4);
            }
            catch { }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized) Hide();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!allowExit && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideToTray();
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            pollTimer.Stop();
            applyTimer.Stop();
            tray.Visible = false;
            tray.Dispose();
            base.OnFormClosed(e);
        }
    }

    // ------------------------------------------------------------------ ponto de entrada

    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            try { Native.SetProcessDPIAware(); } catch { }

            bool created;
            Mutex mutex = new Mutex(true, @"Local\OpenRGBAccentSyncExe_Mutex", out created);
            if (!created)
            {
                try { EventWaitHandle.OpenExisting(@"Local\OpenRGBAccentSyncExe_Show").Set(); } catch { }
                return 0;
            }
            bool eventCreated;
            EventWaitHandle showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\OpenRGBAccentSyncExe_Show", out eventCreated);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) { Theme.K = g.DpiX / 96f; }
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
            {
                Log.Write(Loc.F("log_unhandled", e.Exception));
            };

            bool hidden = false;
            foreach (string a in args)
            {
                if (a.Equals("--tray", StringComparison.OrdinalIgnoreCase)) hidden = true;
            }

            Application.Run(new MainForm(hidden, showEvent));
            GC.KeepAlive(mutex);
            return 0;
        }
    }
}
