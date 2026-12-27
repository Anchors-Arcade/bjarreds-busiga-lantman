// The launcher of Bjärreds Busiga Lantmän: installs, updates and starts the game, and shows what is new in every version.
// The versions and their texts are the releases on GitHub, so a new release is all it takes. Build it with build.sh.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: AssemblyTitle("Bjärreds Busiga Lantmän Launcher")]
[assembly: AssemblyProduct("Bjärreds Busiga Lantmän Launcher")]
[assembly: AssemblyCompany("Anchor's Arcade")]
[assembly: AssemblyVersion("1.0.0.0")]

class Release { public string tag, name, text, url, sha; public long size; public DateTime day; }

/// What is on the disk and what is on GitHub. No windows in here.
static class Store
{
    public const int Version = 1;   // of the launcher itself: raise it for every new one, build.sh writes it to launcher.txt
    const string Api = "https://api.github.com/repos/Anchors-Arcade/bjarreds-busiga-lantman/releases?per_page=100", Site = "https://anchors-arcade.github.io/bjarreds-busiga-lantman/", Asset = "BjarredsBusigaLantman-Windows.zip";
    public static readonly string Home = Environment.GetEnvironmentVariable("BBL_HOME") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Bjarreds Busiga Lantman");
    static string Mark { get { return Path.Combine(Home, "installed.txt"); } } static string Saved { get { return Path.Combine(Home, "releases.json"); } } static string Games { get { return Path.Combine(Home, "game"); } }

    static HttpWebRequest Ask(string url) { var q = (HttpWebRequest)WebRequest.Create(url); q.UserAgent = "BBL-Launcher"; q.Timeout = 15000; q.ReadWriteTimeout = 30000; return q; }
    static string Read(string url) { using (var a = Ask(url).GetResponse()) using (var r = new StreamReader(a.GetResponseStream(), Encoding.UTF8)) return r.ReadToEnd(); }

    /// Newest first. Without internet: the list from last time.
    public static List<Release> Releases(out bool online)
    {
        string s = null; online = false; try { s = Read(Api); Parse(s); online = true; Directory.CreateDirectory(Home); File.WriteAllText(Saved, s); } catch (Exception) { s = File.Exists(Saved) ? File.ReadAllText(Saved) : "[]"; }
        try { return Parse(s); } catch (Exception) { return new List<Release>(); }
    }
    public static List<Release> Parse(string json)
    {
        var l = new List<Release>(); foreach (Dictionary<string, object> r in (IEnumerable)new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(json))
        {
            if ((bool)r["draft"] || (bool)r["prerelease"]) continue; var a = ((IEnumerable)r["assets"]).Cast<Dictionary<string, object>>().FirstOrDefault(x => (string)x["name"] == Asset); if (a == null) continue; object d; a.TryGetValue("digest", out d);
            l.Add(new Release { tag = (string)r["tag_name"], name = ((string)r["tag_name"]).TrimStart('v'), text = (r["body"] as string) ?? "", url = (string)a["browser_download_url"], size = Convert.ToInt64(a["size"]), sha = ((d as string) ?? "").Replace("sha256:", ""), day = DateTime.Parse((string)r["published_at"]) });
        }
        return l.OrderByDescending(x => Number(x.tag)).ToList();
    }
    static System.Version Number(string tag) { System.Version v; return System.Version.TryParse(tag.TrimStart('v'), out v) ? v : new System.Version(0, 0); }

    /// The version that is installed and can be started, or null.
    public static string Installed { get { try { string t = File.ReadAllText(Mark).Trim(); return Exe(t) == null ? null : t; } catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; } } }
    static string Exe(string tag) { string d = Path.Combine(Games, tag); return tag == "" || !Directory.Exists(d) ? null : Directory.GetFiles(d, "*.exe", SearchOption.AllDirectories).FirstOrDefault(f => !Path.GetFileName(f).StartsWith("UnityCrash") && Directory.Exists(Path.ChangeExtension(f, null) + "_Data")); }
    public static void Launch() { string e = Exe(Installed); using (Process.Start(new ProcessStartInfo(e) { WorkingDirectory = Path.GetDirectoryName(e), UseShellExecute = false })) { } }

    /// say gets what is going on and how much of it is done, 0 to 1. The old version stays until the new one is complete.
    public static void Install(Release r, Action<string, double> say, CancellationToken stop)
    {
        Directory.CreateDirectory(Games); if (Installed == null) File.Delete(Mark); Tidy(); long need = r.size * 7 / 2, free = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Home))).AvailableFreeSpace; if (free < need) throw new Exception("Not enough room on the disk. The game needs " + Math.Ceiling(need / 1e9) + " GB free while it installs.");
        string zip = Path.Combine(Home, "download.part"), done = Path.Combine(Games, r.tag);
        using (var sha = SHA256.Create())
        {
            using (var a = Ask(r.url).GetResponse()) using (var from = a.GetResponseStream()) using (var to = File.Create(zip))
            {
                var b = new byte[1 << 17]; long got = 0; int n; while ((n = from.Read(b, 0, b.Length)) > 0) { stop.ThrowIfCancellationRequested(); to.Write(b, 0, n); sha.TransformBlock(b, 0, n, null, 0); got += n; say("Downloading " + got / 1000000 + " of " + r.size / 1000000 + " MB", (double)got / r.size); } sha.TransformFinalBlock(b, 0, 0);
                if (got != r.size) throw new Exception("The download stopped too early. Try again.");
            }
            if (r.sha != "" && BitConverter.ToString(sha.Hash).Replace("-", "").ToLowerInvariant() != r.sha) throw new Exception("The download was damaged on the way. Try again.");
        }
        /* straight to its place: a virus scan holds new files for a while, and then a folder cannot be renamed. It counts as installed when Mark says so */ string root = Path.GetFullPath(done) + Path.DirectorySeparatorChar; using (var z = ZipFile.OpenRead(zip)) { long all = Math.Max(1, z.Entries.Sum(e => e.Length)), out_ = 0; foreach (var e in z.Entries) { stop.ThrowIfCancellationRequested(); string p = Path.GetFullPath(Path.Combine(root, e.FullName)); if (!p.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new Exception("The download has a file that does not belong there."); if (e.Name == "") { Directory.CreateDirectory(p); continue; } Directory.CreateDirectory(Path.GetDirectoryName(p)); e.ExtractToFile(p, true); out_ += e.Length; say("Installing", (double)out_ / all); } }
        if (Exe(r.tag) == null) throw new Exception("The game is not in the download. Try again later."); File.WriteAllText(Mark, r.tag); Tidy();
    }
    /// Away with old versions and halves. One that is being played stays until next time.
    public static void Tidy()
    {
        string keep = Installed; try { File.Delete(Path.Combine(Home, "download.part")); } catch (Exception) { } if (!Directory.Exists(Games)) return;
        foreach (string d in Directory.GetDirectories(Games)) if (Path.GetFileName(d) != keep) try { string e = Exe(Path.GetFileName(d)); if (e != null) File.Delete(e); Directory.Delete(d, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }   // the exe first: that fails while somebody plays, and then the rest is left alone
    }

    /// A newer launcher on the website? Then it takes this one's place. True: the new one has started.
    public static bool Renew()
    {
        string me = Application.ExecutablePath, old = me + ".old", fresh = me + ".new"; try { File.Delete(old); } catch (Exception) { }
        try
        {
            var l = Read(Site + "launcher.txt").Split('\n'); if (int.Parse(l[0].Trim()) <= Version) return false; byte[] b; using (var a = Ask(Site + "BBL-Launcher.exe?v=" + l[0].Trim()).GetResponse()) using (var m = new MemoryStream()) { a.GetResponseStream().CopyTo(m); b = m.ToArray(); }
            using (var s = SHA256.Create()) if (BitConverter.ToString(s.ComputeHash(b)).Replace("-", "").ToLowerInvariant() != l[1].Trim()) return false;
            File.WriteAllBytes(fresh, b); File.Move(me, old); try { File.Move(fresh, me); } catch (Exception) { File.Move(old, me); throw; } using (Process.Start(me, "renewed")) { } return true;
        }
        catch (Exception) { return false; }   // the old one works too
    }
}

class Window : Form
{
    static readonly Color Deep = Color.FromArgb(16, 23, 58), Sun = Color.FromArgb(255, 232, 31), Shade = Color.FromArgb(185, 143, 0), Sky = Color.FromArgb(207, 224, 255), Light_ = Color.FromArgb(244, 247, 255);
    static readonly PrivateFontCollection fonts = new PrivateFontCollection(); static readonly List<IntPtr> kept = new List<IntPtr>();
    [DllImport("gdi32.dll")] static extern IntPtr AddFontMemResourceEx(IntPtr p, uint n, IntPtr zero, ref uint count);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr w, int what, ref int v, int size);
    readonly float k; readonly Button go = new Button(); readonly RichTextBox log = new RichTextBox(); readonly Label state = new Label(); readonly Image back, logo; readonly CancellationTokenSource stop = new CancellationTokenSource();
    List<Release> all = new List<Release>(); double part = -1; bool busy = true, shown; int tick; Panel left;

    static Stream File_(string n) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(n); }
    static void Load_(string n) { using (var m = new MemoryStream()) { File_(n).CopyTo(m); var b = m.ToArray(); var p = Marshal.AllocCoTaskMem(b.Length); Marshal.Copy(b, 0, p, b.Length); fonts.AddMemoryFont(p, b.Length); uint c = 0; AddFontMemResourceEx(p, (uint)b.Length, IntPtr.Zero, ref c); kept.Add(p); } }
    Font Block(float px, FontStyle s = FontStyle.Regular) { var f = fonts.Families.OrderBy(x => x.Name.Contains("ExtraBold") ? 0 : 1).First(); return new Font(f, px * k, f.IsStyleAvailable(s) ? s : FontStyle.Bold, GraphicsUnit.Pixel); }
    Font Plain(float px, FontStyle s = FontStyle.Regular) { return new Font("Segoe UI", px * k, s, GraphicsUnit.Pixel); }
    int P(float v) { return (int)Math.Round(v * k); }

    public Window()
    {
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) k = g.DpiX / 96f; Load_("Block-ExtraBold.ttf"); back = Image.FromStream(File_("back.jpg")); logo = Image.FromStream(File_("logo.png"));
        Text = "Bjärreds Busiga Lantmän"; Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(P(1000), P(620)); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; BackColor = Deep; ForeColor = Light_;
        left = new Still { Bounds = new Rectangle(0, 0, P(580), P(620)) }; left.Paint += Picture; Controls.Add(left);
        go.SetBounds(P(40), P(446), P(400), P(82)); go.FlatStyle = FlatStyle.Flat; go.FlatAppearance.BorderSize = 0; go.Font = Block(44); go.BackColor = Sun; go.ForeColor = Deep; go.Cursor = Cursors.Hand; go.TabIndex = 0; go.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 242, 122); go.FlatAppearance.MouseDownBackColor = Color.FromArgb(245, 181, 58); go.UseCompatibleTextRendering = true; go.Click += Press; go.EnabledChanged += (s, e) => go.BackColor = go.Enabled ? Sun : Color.FromArgb(120, 128, 160); left.Controls.Add(go);
        state.SetBounds(P(40), P(552), P(500), P(50)); state.BackColor = Color.Transparent; state.ForeColor = Sky; state.Font = Plain(16); left.Controls.Add(state);
        var h = new Label { Text = "Update log", Font = Block(36), UseCompatibleTextRendering = true, Bounds = new Rectangle(P(610), P(24), P(360), P(50)) }; Controls.Add(h);
        log.SetBounds(P(612), P(82), P(380), P(526)); log.BorderStyle = BorderStyle.None; log.BackColor = Deep; log.ForeColor = Light_; log.ReadOnly = true; log.DetectUrls = false; log.ScrollBars = RichTextBoxScrollBars.Vertical; log.TabStop = true; log.AccessibleName = "Update log"; log.Font = Plain(15); Controls.Add(log);
        Show_("Looking for updates...", false);
    }
    class Still : Panel { public Still() { DoubleBuffered = true; } }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); int on = 1; try { DwmSetWindowAttribute(Handle, 20, ref on, 4); } catch (Exception) { } }

    void Picture(object s, PaintEventArgs e)
    {
        var g = e.Graphics; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(back, 0, 0, P(580), P(620)); g.DrawImage(logo, P(40), P(44), P(500), P(500) * logo.Height / logo.Width);
        using (var b = new SolidBrush(go.Enabled ? Shade : Color.FromArgb(70, 78, 110))) g.FillRectangle(b, go.Left, go.Bottom, go.Width, P(6)); if (part < 0) return;
        using (var b = new SolidBrush(Color.FromArgb(43, 86, 200))) g.FillRectangle(b, P(40), P(538), P(400), P(8)); using (var b = new SolidBrush(Sun)) g.FillRectangle(b, P(40), P(538), (int)(P(400) * Math.Min(1, part)), P(8));
    }
    void Show_(string what, bool can) { state.Text = what; go.Enabled = can; left.Invalidate(); }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e); if (Environment.GetEnvironmentVariable("BBL_HOME") == null && await Task.Run(() => Store.Renew())) { Close(); return; } await Look();
        var t = new System.Windows.Forms.Timer { Interval = 600000 }; t.Tick += async (a, b) => { if (!busy) await Look(); }; t.Start();   // a launcher that is left open finds new versions too
    }
    async Task Look()
    {
        busy = true; bool online = false; await Task.Run(() => { Store.Tidy(); var l = Store.Releases(out online); if (l.Count > 0) all = l; }); busy = false; if (IsDisposed) return; Log(); Ready(online ? null : "No contact with the internet right now.");
    }
    /// The button says what is needed: install, update or launch.
    void Ready(string trouble)
    {
        string have = Store.Installed; bool old = have != null && all.Count > 0 && have != all[0].tag; part = -1; go.Text = have == null ? "INSTALL GAME" : old ? "UPDATE GAME" : "LAUNCH GAME";
        string size = all.Count > 0 ? " (" + all[0].size / 1000000 + " MB)" : ""; Show_(trouble ?? (have == null ? "Version " + all[0].name + size : old ? "You have " + have.TrimStart('v') + ". New: " + all[0].name + size : "Version " + have.TrimStart('v') + ", the newest one"), true);
    }
    async void Press(object s, EventArgs e)
    {
        if (busy) return; if (go.Text == "LAUNCH GAME") { try { Store.Launch(); Close(); } catch (Exception x) { Ready("The game did not start: " + x.Message); } return; }
        if (all.Count == 0) { Show_("Looking for the game...", false); await Look(); return; } busy = true; var r = all[0]; part = 0; Show_("Starting the download...", false); string trouble = null;
        try { await Task.Run(() => Store.Install(r, Tell, stop.Token)); } catch (OperationCanceledException) { return; } catch (WebException) { trouble = "The download was cut off. Check the internet and try again."; } catch (Exception x) { trouble = x.Message; } busy = false; if (!IsDisposed) Ready(trouble);
    }
    void Tell(string what, double done) { int now = Environment.TickCount; if (now - tick < 80 && done < 1) return; tick = now; if (IsHandleCreated && !IsDisposed) try { BeginInvoke((Action)(() => { if (!busy) return; part = done; state.Text = what; left.Invalidate(new Rectangle(0, P(536), P(580), P(12))); })); } catch (InvalidOperationException) { } }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (busy && part >= 0 && e.CloseReason == CloseReason.UserClosing && MessageBox.Show(this, "The game is not ready yet. Stop the download?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No) e.Cancel = true; else stop.Cancel(); base.OnFormClosing(e);
    }

    /// The texts of the releases, without how to unzip them: that is done here.
    public static string News(string s) { s = Regex.Replace(s.Replace("\r", ""), @"\*\*How to install\*\*[\s\S]*", ""); return string.Join("\n", s.Split('\n').Where(l => !Regex.IsMatch(l, @"^\d+\. |^For 64-bit|^Made by|^The game has horror"))).Trim(); }
    void Log()
    {
        string sum = string.Join("|", all.Select(r => r.tag + r.text.Length)); if (shown && (string)log.Tag == sum) return; shown = true; log.Tag = sum; log.Clear(); if (all.Count == 0) log.Text = "The update log shows up here when there is internet."; Font head = Block(27), day = Plain(13), body = Plain(15), bold = Plain(15, FontStyle.Bold);
        foreach (var r in all)
        {
            Put("Version " + r.name + "\n", head, Sun); Put(r.day.ToLocalTime().ToString("d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("en-GB")) + "\n\n", day, Sky);
            foreach (string l in News(r.text).Split('\n')) { bool dot = l.StartsWith("- "); log.SelectionStart = log.TextLength; log.SelectionBullet = dot; log.BulletIndent = P(12); var bits = (dot ? l.Substring(2) : l).Split(new[] { "**" }, StringSplitOptions.None); for (int i = 0; i < bits.Length; i++) Put(bits[i], i % 2 == 1 ? bold : body, Light_); Put("\n", body, Light_); } log.SelectionBullet = false; Put("\n\n", body, Light_);
        }
        log.SelectionStart = 0; log.ScrollToCaret();
    }
    void Put(string s, Font f, Color c) { if (s == "") return; log.SelectionStart = log.TextLength; log.SelectionFont = f; log.SelectionColor = c; log.AppendText(s); }

    [STAThread] static void Main(string[] a)
    {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12; Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); bool first; var one = new Mutex(true, "BBL-Launcher", out first); if (!first && !one.WaitOne(a.Contains("renewed") ? 8000 : 0)) { MessageBox.Show("The launcher is already open.", "Bjärreds Busiga Lantmän"); return; } Application.Run(new Window()); one.ReleaseMutex();
    }
}
