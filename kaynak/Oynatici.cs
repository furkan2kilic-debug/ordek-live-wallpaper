// Ördek Live Wallpaper - oynatici: duvar kagidini masaustu simgelerinin arkasinda oynatir, tepside durur.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Win
{
    public delegate bool EnumP(IntPtr h, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] public struct R { public int L, T, Ri, B; }
    [StructLayout(LayoutKind.Sequential)] public struct P { public int X, Y; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
    [DllImport("user32.dll")] public static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint ms, out IntPtr r);
    [DllImport("user32.dll")] public static extern IntPtr SetParent(IntPtr c, IntPtr p);
    [DllImport("user32.dll")] public static extern IntPtr GetParent(IntPtr h);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr h, uint c, byte a, uint f);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumP f, IntPtr l);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out P p);
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(P p);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint f);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessage(string s);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll", SetLastError = true)] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr d, IntPtr yer, ref P boy, IntPtr kaynak, ref P kyer, uint renk, ref uint karisim, uint f);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr d);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr d, IntPtr o);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr d);
    public static string Sinif(IntPtr h) { var s = new StringBuilder(80); GetClassName(h, s, 80); return s.ToString(); }
    public static bool Masaustu(IntPtr h) { if (h == IntPtr.Zero) return true; var c = Sinif(h); return c == "Progman" || c == "WorkerW"; }
    static bool Kabuk(IntPtr h) { var c = Sinif(h); return c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Windows.UI.Core.CoreWindow" || c.StartsWith("XamlExplorerHost") || c == "TopLevelWindowForOverflowXamlIsland"; }
    public static bool TamEkran()
    {
        var f = GetForegroundWindow(); R r; if (f == IntPtr.Zero || Kabuk(f) || !GetWindowRect(f, out r)) return false; var b = Screen.FromHandle(f).Bounds;
        return r.L <= b.Left && r.T <= b.Top && r.Ri >= b.Right && r.B >= b.Bottom;
    }
    public static bool BaskaPencere() { var f = GetForegroundWindow(); return f != IntPtr.Zero && !Kabuk(f) && !IsIconic(f); }
    // Bu alani kaplayan, gorunen ve buyutulmus bir pencere var mi
    public static bool Kaplanmis(Rectangle alan)
    {
        var kalan = Screen.AllScreens.Select(s => Rectangle.Intersect(s.Bounds, alan)).Where(r => r.Width > 0 && r.Height > 0).ToList();
        EnumWindows(delegate(IntPtr h, IntPtr l) { int gizli; if (IsZoomed(h) && IsWindowVisible(h) && !IsIconic(h) && (DwmGetWindowAttribute(h, 14, out gizli, 4) != 0 || gizli == 0)) { var b = Screen.FromHandle(h).Bounds; kalan.RemoveAll(r => b.Contains(r)); } return kalan.Count > 0; }, IntPtr.Zero);
        return kalan.Count == 0;
    }
}

// Bir monitordeki (ya da tum monitorlere yayilmis) duvar kagidi penceresi
class Yuzey : Form
{
    class Cam : Control { public Cam() { SetStyle(ControlStyles.Opaque | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true); } } Cam cam;
    public readonly Rectangle Alan; readonly Action<string> uyari; Motor motor; Web web; Image resim; string yuklenen, hatali, olcek; bool sesli, esnekWeb; IntPtr ust;
    public Yuzey(Rectangle a, Action<string> u)
    {
        Alan = a; uyari = u; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; BackColor = Color.Black; Text = "Ördek Live Wallpaper Yüzeyi"; Bounds = a; AutoScaleMode = AutoScaleMode.None;
        SetStyle(ControlStyles.Opaque | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
    }
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x08000080; return c; } }
    public bool Saglam { get { return IsHandleCreated && ust != IntPtr.Zero && Win.GetParent(Handle) == ust; } }

    // Pencereyi masaustu simgelerinin arkasina (WorkerW katmani) yerlestirir
    public bool Bagla()
    {
        var pm = Win.FindWindow("Progman", null); if (pm == IntPtr.Zero) return false; IntPtr x; Win.SendMessageTimeout(pm, 0x052C, (IntPtr)0xD, (IntPtr)1, 0, 1000, out x);
        var simgeler = Win.FindWindowEx(pm, IntPtr.Zero, "SHELLDLL_DefView", null); IntPtr hedef = pm, sonra = simgeler;
        if (simgeler == IntPtr.Zero)
        {
            hedef = IntPtr.Zero; sonra = (IntPtr)1; // eski Windows duzeni
            Win.EnumWindows(delegate(IntPtr h, IntPtr l) { if (Win.FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) hedef = Win.FindWindowEx(IntPtr.Zero, h, "WorkerW", null); return true; }, IntPtr.Zero);
            if (hedef == IntPtr.Zero) return false;
        }
        Win.SetWindowLong(Handle, -16, (Win.GetWindowLong(Handle, -16) & ~unchecked((int)0x80000000)) | 0x40000000);
        Win.SetWindowLong(Handle, -20, Win.GetWindowLong(Handle, -20) | 0x80000); Win.SetLayeredWindowAttributes(Handle, 0, 255, 2);
        Win.SetParent(Handle, hedef); ust = hedef; var v = SystemInformation.VirtualScreen; Win.SetWindowPos(Handle, sonra, Alan.X - v.X, Alan.Y - v.Y, Alan.Width, Alan.Height, 0x10); return true;
    }
    protected override void OnPaint(PaintEventArgs e) { if (web == null && resim == null) e.Graphics.Clear(Color.Black); }

    // Windows 11 bu katmanda normal cizimi ekrana aktarmaz; resim dogrudan masaustu birlestiricisine verilir
    bool resimKatmani;
    void KatmanYenile() { int x = Win.GetWindowLong(Handle, -20); Win.SetWindowLong(Handle, -20, x & ~0x80000); Win.SetWindowLong(Handle, -20, x | 0x80000); }
    void ResimCiz()
    {
        int sw = Alan.Width, sh = Alan.Height; float a = (float)sw / resim.Width, b = (float)sh / resim.Height, kx, ky;
        if (olcek == "esnet") { kx = a; ky = b; } else if (olcek == "sigdir") kx = ky = Math.Min(a, b); else if (olcek == "ortala") kx = ky = 1; else kx = ky = Math.Max(a, b);
        using (var bm = new Bitmap(sw, sh, System.Drawing.Imaging.PixelFormat.Format32bppRgb))
        {
            using (var g = Graphics.FromImage(bm)) { g.Clear(Color.Black); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; using (var ia = new System.Drawing.Imaging.ImageAttributes()) { ia.SetWrapMode(WrapMode.TileFlipXY); g.DrawImage(resim, new Rectangle((int)Math.Round((sw - resim.Width * kx) / 2), (int)Math.Round((sh - resim.Height * ky) / 2), (int)Math.Round(resim.Width * kx), (int)Math.Round(resim.Height * ky)), 0, 0, resim.Width, resim.Height, GraphicsUnit.Pixel, ia); } }
            IntPtr dc = Win.CreateCompatibleDC(IntPtr.Zero), hb = bm.GetHbitmap(), eski = Win.SelectObject(dc, hb); var boy = new Win.P { X = sw, Y = sh }; var sifir = new Win.P(); uint karisim = 0x00FF0000;
            KatmanYenile(); resimKatmani = true; bool ok = Win.UpdateLayeredWindow(Handle, IntPtr.Zero, IntPtr.Zero, ref boy, dc, ref sifir, 0, ref karisim, 4); int hata = Marshal.GetLastWin32Error();
            Win.SelectObject(dc, eski); Win.DeleteObject(hb); Win.DeleteDC(dc); if (!ok) throw new InvalidOperationException("çizim hatası " + hata);
        }
    }    public void Bosalt(bool gizle)
    {
        if (motor != null) { motor.Kapat(); motor = null; } if (cam != null) { cam.Dispose(); cam = null; } if (web != null) { web.Kapat(); web = null; } if (resim != null) { resim.Dispose(); resim = null; } yuklenen = null; esnekWeb = false;
        if (resimKatmani && IsHandleCreated) { KatmanYenile(); Win.SetLayeredWindowAttributes(Handle, 0, 255, 2); resimKatmani = false; }
        if (gizle && IsHandleCreated) Win.ShowWindow(Handle, 0);
    }
    void HataVer(string h) { if (IsDisposed) return; hatali = yuklenen; Bosalt(true); uyari(h); }
    public void Yukle(string dosya, double ses, string ol, bool oynat, bool yavas)
    {
        if (dosya == hatali) return; bool s = ses > 0;
        // Windows motoru orani hep korur: oran farkliysa esnetmeyi web motoru yapar
        bool esnek = ol == "esnet" && (dosya.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) || dosya.EndsWith(".m4v", StringComparison.OrdinalIgnoreCase)) && (esnekWeb && dosya == yuklenen || (motor != null && dosya == yuklenen && motor.W > 0 && Math.Abs((double)motor.W / motor.H - (double)Alan.Width / Alan.Height) > .02));
        if (dosya != yuklenen || esnek != esnekWeb || (motor != null && s && !sesli))
        {
            Bosalt(false); hatali = null; yuklenen = dosya; olcek = ol; sesli = s; Win.ShowWindow(Handle, 8);
            try
            {
                if (Ayar.Resim(dosya)) { using (var m = new MemoryStream(File.ReadAllBytes(dosya))) using (var b = Image.FromStream(m)) resim = new Bitmap(b); ResimCiz(); }
                else if (esnek || Ayar.WebMotoru(dosya)) { esnekWeb = esnek; web = new Web(this, dosya, ol); web.Hata = HataVer; }
                else { cam = new Cam { Bounds = ClientRectangle }; Controls.Add(cam); cam.CreateControl(); var ch = cam.Handle; motor = new Motor(cam, dosya, s); motor.Olcek = ol; motor.Hata = HataVer; }
            }
            catch (Exception e) { HataVer(L.T("Duvar kağıdı açılamadı: ") + e.Message); return; }
        }
        if (olcek != ol) { olcek = ol; if (motor != null) { motor.Olcek = ol; motor.Sigdir(); } if (resim != null) ResimCiz(); }
        if (motor != null) { motor.Ses(ses); if (motor.Oynuyor != oynat) motor.Oynat(oynat); }
        if (web != null) { web.Ayarla(ses, ol, yavas); web.Oynat(oynat); }
    }
    public Web WebSayfa { get { return web != null && web.Interaktif ? web : null; } }
    public string Ozet() { return Alan + " " + (resim != null ? "resim " + resim.Width + "x" + resim.Height : web != null ? web.Ozet() + " oynuyor=" + web.Oynuyor : motor != null ? motor.W + "x" + motor.H + " zaman=" + motor.Zaman.ToString("0.00") + " oynuyor=" + motor.Oynuyor : "bos") + " olcek=" + olcek; }
    protected override void Dispose(bool d) { if (d) Bosalt(false); base.Dispose(d); }
}

class Oynatici : Form
{
    readonly List<Yuzey> yuzeyler = new List<Yuzey>(); Ayar ayar = Ayar.Oku(); DateTime ayarZamani, tamBasi = DateTime.MaxValue, sonGecis = DateTime.Now; bool elle, kilit; string sonDurum = ""; readonly bool sahte;
    readonly NotifyIcon tepsi = new NotifyIcon(); readonly System.Windows.Forms.Timer saat = new System.Windows.Forms.Timer { Interval = 500 }, fare = new System.Windows.Forms.Timer { Interval = 33 };
    readonly uint gorevCubugu = Win.RegisterWindowMessage("TaskbarCreated"); readonly Random zar = new Random(); public static bool denemede;

    public Oynatici(bool iki)
    {
        sahte = iki; Text = "Ördek Live Wallpaper Oynatıcı"; ShowInTaskbar = false; FormBorderStyle = FormBorderStyle.None; var h = Handle;
        tepsi.Icon = Simge(SystemInformation.SmallIconSize.Width); tepsi.Text = "Ördek Live Wallpaper"; var m = new ContextMenuStrip();
        m.Items.Add(L.T("Aç"), null, delegate { Galeri(); });
        var dur = m.Items.Add(L.T("Duvar Kağıdını Duraklat"), null, delegate { elle = !elle; Denetle(); });
        var ses = m.Items.Add(L.T("Sesi Aç"), null, delegate { Yaz(a => { a.ses = !a.ses; }); });
        var sonraki = m.Items.Add(L.T("Sonraki Duvar Kağıdı"), null, delegate { Sonraki(); });
        m.Items.Add(new ToolStripSeparator()); m.Items.Add(L.T("Çıkış"), null, delegate { Cik(); });
        m.Opening += delegate { ses.Text = ayar.ses ? L.T("Sesi Kapat") : L.T("Sesi Aç"); dur.Text = elle ? L.T("Duvar Kağıdını Devam Ettir") : L.T("Duvar Kağıdını Duraklat"); sonraki.Enabled = Ayar.Indirilenler().Count > 1; };
        tepsi.ContextMenuStrip = m; tepsi.DoubleClick += delegate { Galeri(); }; tepsi.Visible = true;
        SystemEvents.SessionSwitch += delegate(object s, SessionSwitchEventArgs a) { if (a.Reason == SessionSwitchReason.SessionLock) kilit = true; else if (a.Reason == SessionSwitchReason.SessionUnlock) kilit = false; };
        saat.Tick += delegate { Denetle(); }; saat.Start(); fare.Tick += delegate { Fare(); }; fare.Start(); Denetle();
    }
    protected override void SetVisibleCore(bool v) { base.SetVisibleCore(false); }
    protected override void WndProc(ref Message m) { if (gorevCubugu != 0 && m.Msg == (int)gorevCubugu && tepsi != null) { tepsi.Visible = false; tepsi.Visible = true; } base.WndProc(ref m); }
    public void Cik() { saat.Stop(); fare.Stop(); tepsi.Visible = false; Temizle(); Application.Exit(); }
    void Temizle() { foreach (var y in yuzeyler) y.Dispose(); yuzeyler.Clear(); }
    static void Galeri() { Process.Start(Application.ExecutablePath, "--galeri"); }
    void Yaz(Action<Ayar> f) { try { ayar = Ayar.Degistir(f); } catch (Exception e) { Kayit("ayar: " + e.Message); } Denetle(); }

    // Tepsi ve pencere simgesi: exe'ye gomulu simge.ico (ordek); bulunamazsa eski cizim
    public static Icon Simge(int boy = 16)
    {
        try { using (var s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("simge.ico")) if (s != null) return new Icon(s, boy, boy); } catch (Exception) { }
        using (var b = new Bitmap(32, 32)) using (var g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var br = new LinearGradientBrush(new Rectangle(0, 0, 32, 32), Color.FromArgb(124, 92, 255), Color.FromArgb(34, 211, 238), 45f)) g.FillRectangle(br, 2, 5, 28, 22);
            g.FillPolygon(Brushes.White, new[] { new Point(12, 10), new Point(23, 16), new Point(12, 22) }); return Icon.FromHandle(b.GetHicon());
        }
    }

    struct Hedef { public Rectangle Alan; public string Dosya; }
    List<Hedef> Hedefler()
    {
        var ek = Screen.AllScreens.Select(s => new KeyValuePair<string, Rectangle>(s.DeviceName, s.Bounds)).ToList(); var ana = Screen.PrimaryScreen.DeviceName;
        if (sahte) { var b = Screen.PrimaryScreen.Bounds; ek = new List<KeyValuePair<string, Rectangle>> { new KeyValuePair<string, Rectangle>("SAHTE1", new Rectangle(b.X, b.Y, b.Width / 2, b.Height)), new KeyValuePair<string, Rectangle>("SAHTE2", new Rectangle(b.X + b.Width / 2, b.Y, b.Width / 2, b.Height)) }; ana = "SAHTE1"; }
        if (ayar.ekranModu == "yay") { var r = ek[0].Value; foreach (var e in ek) r = Rectangle.Union(r, e.Value); return new List<Hedef> { new Hedef { Alan = r, Dosya = ayar.video } }; }
        if (ayar.ekranModu == "ayri") return ek.Select(e => { string v; return new Hedef { Alan = e.Value, Dosya = ayar.ekranVideolari.TryGetValue(e.Key, out v) && File.Exists(v) ? v : ayar.video }; }).ToList();
        var sec = ek.Any(e => e.Key == ayar.ekran) ? ayar.ekran : ana; return new List<Hedef> { new Hedef { Alan = ek.First(e => e.Key == sec).Value, Dosya = ayar.video } };
    }

    // Saniyede iki kez: gorunmuyorken durdur, oyunda bellekten tamamen at
    void Denetle()
    {
        try
        {
            if (File.Exists(Ayar.Yol)) { var z = File.GetLastWriteTimeUtc(Ayar.Yol); if (z != ayarZamani) { ayarZamani = z; var eski = ayar; ayar = Ayar.Oku(); if (eski.video != ayar.video || eski.slayt != ayar.slayt || eski.slaytDk != ayar.slaytDk) sonGecis = DateTime.Now; } }
            if (ayar.arsiv && !denemede) Arsiv.Bak(Kayit); bool tam = Win.TamEkran(); if (!tam) tamBasi = DateTime.MaxValue; else if (tamBasi == DateTime.MaxValue) tamBasi = DateTime.Now;
            bool pil = ayar.pildeDur && SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline, oyun = tam && ayar.tamEkranDur;
            if (ayar.slayt && ayar.acik && !elle && !kilit && !pil && !oyun && (DateTime.Now - sonGecis).TotalMinutes >= ayar.slaytDk) { Sonraki(); return; }

            var h = Hedefler();
            if (yuzeyler.Count != h.Count || yuzeyler.Where((y, i) => y.Alan != h[i].Alan || !y.Saglam).Any())
            {
                Temizle(); foreach (var x in h) { var y = new Yuzey(x.Alan, Uyar); if (!y.Bagla()) { y.Dispose(); Temizle(); return; } yuzeyler.Add(y); }
            }
            bool odakta = Win.BaskaPencere(); var durumlar = new List<string>();
            for (int i = 0; i < h.Count; i++)
            {
                string f = h[i].Dosya, d; bool yavas = false;
                if (!ayar.acik || string.IsNullOrEmpty(f) || !File.Exists(f)) { yuzeyler[i].Bosalt(true); durumlar.Add("kapali"); continue; }
                if (oyun && (DateTime.Now - tamBasi).TotalSeconds > 4) { yuzeyler[i].Bosalt(false); durumlar.Add("oyun"); continue; }
                if (oyun) d = "tam ekran"; else if (elle) d = "elle"; else if (kilit) d = "kilit"; else if (pil) d = "pil";
                else if (ayar.odak == "kapla" && Win.Kaplanmis(h[i].Alan)) d = "ortulu";
                else if (ayar.odak == "odak" && odakta) d = "odak";
                else if (ayar.odak == "fps" && odakta) { yavas = true; d = Ayar.Sayfa(f) ? "yavas" : "odak"; }
                else d = "oynuyor";
                double ses = ayar.ses && i == 0 ? ayar.sesDuzeyi / 100.0 * (tam && ayar.tamEkranKis ? .2 : 1) : 0;
                yuzeyler[i].Yukle(f, ses, ayar.olcek, d == "oynuyor" || d == "yavas", yavas); durumlar.Add(d);
            }
            var oz = string.Join(",", durumlar); if (oz != sonDurum) { sonDurum = oz; Kayit("durum: " + oz); }
        }
        catch (Exception e) { if (sonDurum != e.Message) { sonDurum = e.Message; Kayit("hata: " + e); } }
    }
    void Uyar(string h) { Kayit(h); tepsi.ShowBalloonTip(5000, "Ördek Live Wallpaper", h, ToolTipIcon.Warning); }

    // Slayt gosterisi: indirilenler arasinda siradaki (ya da rastgele) duvar kagidi
    string Siradaki(List<string> l, string simdi)
    {
        int i = l.FindIndex(x => string.Equals(x, simdi, StringComparison.OrdinalIgnoreCase)); if (!ayar.slaytKarisik) return l[(i + 1) % l.Count];
        int n = zar.Next(i < 0 ? l.Count : l.Count - 1); return l[i >= 0 && n >= i ? n + 1 : n];
    }
    void Sonraki()
    {
        sonGecis = DateTime.Now; var l = Ayar.Indirilenler(); l.Sort(StringComparer.OrdinalIgnoreCase); if (l.Count < 2) return;
        Yaz(a => { a.video = Siradaki(l, a.video); a.acik = true; if (a.ekranModu == "ayri") foreach (var k in a.ekranVideolari.Keys.ToList()) a.ekranVideolari[k] = Siradaki(l, a.ekranVideolari[k]); });
    }

    // Web duvar kagitlarina fareyi iletir (yalnizca imlec masaustundeyken; kanca kullanmaz)
    Win.P sonFare; bool basili;
    void Fare()
    {
        if (!yuzeyler.Any(y => y.WebSayfa != null)) return; Win.P p; if (!Win.GetCursorPos(out p)) return; bool sol = (Win.GetAsyncKeyState(1) & 0x8000) != 0;
        if (p.X == sonFare.X && p.Y == sonFare.Y && sol == basili) return; sonFare = p; bool ust = Win.Masaustu(Win.GetAncestor(Win.WindowFromPoint(p), 2)); if (!ust && !basili) return;
        foreach (var y in yuzeyler) { var w = y.WebSayfa; if (w == null || !y.Alan.Contains(p.X, p.Y)) continue; int x = p.X - y.Alan.X, yy = p.Y - y.Alan.Y; w.Fare("mouseMoved", x, yy, basili); if (sol != basili) w.Fare(sol ? "mousePressed" : "mouseReleased", x, yy, sol); }
        basili = sol;
    }
    static readonly object kayitKilidi = new object(); static void Kayit(string s) { lock (kayitKilidi) try { var f = Path.Combine(Ayar.Klasor, "kayit.txt"); if (File.Exists(f) && new FileInfo(f).Length > 100000) File.Delete(f); File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + s + "\r\n"); } catch (IOException) { } }
    // Deneme: tepsi menusundeki her secenegi gercekten tiklar
    public string MenuDene()
    {
        var m = tepsi.ContextMenuStrip; var s = new StringBuilder(); Func<int, ToolStripItem> i = n => m.Items[n]; s.Append("secenekler: " + string.Join(", ", m.Items.OfType<ToolStripMenuItem>().Select(x => x.Text)));
        i(1).PerformClick(); s.Append("\r\nduraklat -> " + sonDurum); i(1).PerformClick(); s.Append("\r\ndevam -> " + sonDurum); bool se = ayar.ses; i(2).PerformClick(); s.Append("\r\nses " + se + " -> " + Ayar.Oku().ses); i(2).PerformClick(); s.Append(" -> " + Ayar.Oku().ses);
        var v = ayar.video; i(3).PerformClick(); s.Append("\r\nsonraki: " + Path.GetFileName(v) + " -> " + Path.GetFileName(Ayar.Oku().video)); i(0).PerformClick(); s.Append("\r\nac: galeri baslatildi"); return s.ToString();
    }
    public void CikisTikla() { tepsi.ContextMenuStrip.Items[5].PerformClick(); }
    public string Ozet() { return "[" + sonDurum + "] " + string.Join(" | ", yuzeyler.Select(y => y.Ozet())); }
}

static class Program
{
    [STAThread]
    static void Main(string[] a)
    {
        System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12; System.Net.ServicePointManager.DefaultConnectionLimit = 12;
        if (a.Length > 0 && a[0] == "--dizin") { GaleriVeri.Yenile(null).Wait(); return; }
        if (a.Length == 0) { GaleriUygulama.Calistir(null); return; } // cift tiklayinca galeri acilir, oynaticiyi galeri baslatir
        if (a[0] == "--galeri") { GaleriUygulama.Calistir(a.Length > 2 && a[1] == "--test" ? a[2] : null); return; }
        if (a[0] == "--arsiv" && a.Length > 1) { Arsiv.Klasor = a[1]; int s = Arsiv.Simdi(); Environment.Exit(s); } Oynatici.denemede = a[0] == "--test"; // --arsiv <klasor>: deneme
        bool ilk; using (new Mutex(true, "OrdekWallpaperOynatici", out ilk))
        {
            if (!ilk) return; Win.SetProcessDPIAware(); Application.EnableVisualStyles(); Marshal.ThrowExceptionForHR(Mf.MFStartup(0x20070, 0));
            var o = new Oynatici(a.Length > 2 && a[2] == "iki");
            if (a.Length > 1 && a[0] == "--test") { int n = 0; var t = new System.Windows.Forms.Timer { Interval = 1500 }; t.Tick += delegate { File.AppendAllText(a[1], o.Ozet() + "\r\n"); if (n == 3 && a.Length > 2 && a[2] == "menu") File.AppendAllText(a[1], o.MenuDene() + "\r\n"); if (++n == 6) o.CikisTikla(); }; t.Start(); }
            Application.Run();
        }
    }
}
