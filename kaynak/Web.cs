// Ördek Live Wallpaper - web motoru (WebView2): HTML sayfalari, .webm ve .gif. Yalnizca gerektiginde calisir.
// Sayfalar baskasinin kodudur: bilgisayara ve yerel aga erisemez, pencere acamaz, indirme yapamaz, izin alamaz.
using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

class Web
{
    const string Ev = "duvar.example", Sarici = "oynatici.example";
    static Task<CoreWebView2Environment> ortam;
    CoreWebView2Controller c; CoreWebView2 w; bool dead, hazir, oynuyor = true, yavas; double ses; string olcek = "doldur"; readonly Control ui; readonly bool sayfa;
    public Action<string> Hata;

    // requestAnimationFrame'i gerektiginde saniyede 10 kareye indirir
    const string FpsKodu = @"(function(){var r=window.requestAnimationFrame.bind(window),y=false,son=0,no=0,b={};window.__ordekYavas=function(v){y=v};
window.requestAnimationFrame=function(f){var n=++no;b[n]=1;function d(t){if(!b[n])return;if(y&&t!==son&&t-son<100){r(d);return}son=t;delete b[n];f(t)}r(d);return n};window.cancelAnimationFrame=function(n){delete b[n]};})();";
    const string SariciKodu = "<!doctype html><meta charset=utf-8><style>html,body{margin:0;height:100%;background:#000;overflow:hidden}video,img{width:100vw;height:100vh;display:block}</style><body><script>var p=new URLSearchParams(location.search),d=p.get('d'),e=document.createElement(/\\.(gif|jpe?g|png|bmp|webp)$/i.test(d)?'img':'video');e.id='o';e.style.objectFit=p.get('f');if(e.tagName==='VIDEO'){e.loop=true;e.autoplay=true;e.muted=true}e.src='https://duvar.example/'+encodeURIComponent(d);document.body.appendChild(e)</script>";

    public Web(Control k, string dosya, string ol) { ui = k; olcek = ol; sayfa = Ayar.Sayfa(dosya); var t = Baslat(dosya); }
    static string Uyum(string o) { return o == "sigdir" ? "contain" : o == "esnet" ? "fill" : o == "ortala" ? "none" : "cover"; }

    async Task Baslat(string dosya)
    {
        string h = null;
        try
        {
            if (ortam == null || ortam.IsFaulted) ortam = CoreWebView2Environment.CreateAsync(null, Path.Combine(Ayar.Klasor, "webveri"),
                new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required --host-resolver-rules=\"MAP localhost ~NOTFOUND, MAP 127.0.0.1 ~NOTFOUND\"", "tr"));
            var env = await ortam; if (dead) return;
            c = await env.CreateCoreWebView2ControllerAsync(ui.Handle); if (dead) { c.Close(); return; }
            w = c.CoreWebView2; c.DefaultBackgroundColor = Color.Black; c.Bounds = new Rectangle(Point.Empty, ui.ClientSize);
            var s = w.Settings; s.AreDevToolsEnabled = false; s.AreDefaultContextMenusEnabled = false; s.AreHostObjectsAllowed = false; s.IsWebMessageEnabled = false; s.AreDefaultScriptDialogsEnabled = false; s.IsStatusBarEnabled = false; s.IsPasswordAutosaveEnabled = false; s.IsGeneralAutofillEnabled = false; s.IsZoomControlEnabled = false; s.AreBrowserAcceleratorKeysEnabled = false;
            w.NewWindowRequested += (o, e) => { e.Handled = true; }; w.PermissionRequested += (o, e) => { e.State = CoreWebView2PermissionState.Deny; e.Handled = true; }; w.DownloadStarting += (o, e) => { e.Cancel = true; };
            w.NavigationStarting += (o, e) => { var u = Adres(e.Uri); if (u == null || (u.Host != Ev && u.Host != Sarici)) e.Cancel = true; };
            w.FrameNavigationStarting += (o, e) => { if (!e.Uri.StartsWith("about:") && !Izinli(e.Uri)) e.Cancel = true; };
            w.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All, CoreWebView2WebResourceRequestSourceKinds.All);
            w.WebResourceRequested += (o, e) => { if (!Izinli(e.Request.Uri)) e.Response = env.CreateWebResourceResponse(null, 403, "Engellendi", ""); };
            w.ProcessFailed += (o, e) => { if (!dead && Hata != null && e.ProcessFailedKind != CoreWebView2ProcessFailedKind.GpuProcessExited && e.ProcessFailedKind != CoreWebView2ProcessFailedKind.UtilityProcessExited) Hata(L.T("Web duvar kağıdı durdu.")); };
            w.NavigationCompleted += (o, e) => { hazir = true; Uygula(); };
            await w.AddScriptToExecuteOnDocumentCreatedAsync(FpsKodu); if (dead) return;
            var sk = Path.Combine(Ayar.Klasor, "web"); Directory.CreateDirectory(sk); File.WriteAllText(Path.Combine(sk, "oynat.html"), SariciKodu);
            w.SetVirtualHostNameToFolderMapping(Ev, Path.GetDirectoryName(dosya), CoreWebView2HostResourceAccessKind.DenyCors); w.SetVirtualHostNameToFolderMapping(Sarici, sk, CoreWebView2HostResourceAccessKind.DenyCors);
            var ad = Uri.EscapeDataString(Path.GetFileName(dosya)); w.IsMuted = true; w.Navigate(sayfa ? "https://" + Ev + "/" + ad : "https://" + Sarici + "/oynat.html?f=" + Uyum(olcek) + "&d=" + ad);
            c.IsVisible = true; if (!oynuyor) Duraklat();
        }
        catch (WebView2RuntimeNotFoundException) { h = L.T("WebView2 bulunamadı."); }
        catch (Exception e) { h = L.T("Web motoru başlatılamadı: ") + e.Message; }
        if (h != null && !dead && Hata != null) Hata(h);
    }
    static Uri Adres(string s) { Uri u; return Uri.TryCreate(s, UriKind.Absolute, out u) ? u : null; }
    // Yalnizca duvar kagidinin kendi dosyalari ve internetteki https adresleri; yerel ag ve bu bilgisayar kapali
    static bool Izinli(string s)
    {
        if (s.StartsWith("data:") || s.StartsWith("blob:")) return true; var u = Adres(s); if (u == null || u.Scheme != "https") return false; if (u.Host == Ev || u.Host == Sarici) return true;
        IPAddress ip; var h = u.DnsSafeHost.TrimEnd('.').ToLowerInvariant(); if (IPAddress.TryParse(h, out ip) || !h.Contains(".")) return false;
        foreach (var y in new[] { ".localhost", ".local", ".lan", ".home", ".internal", ".arpa" }) if (h.EndsWith(y)) return false; return true;
    }
    void Kod(string s) { if (w != null && hazir && !dead) { var t = w.ExecuteScriptAsync(s); } }
    void Uygula()
    {
        if (w == null || dead) return; w.IsMuted = ses <= 0;
        Kod("document.querySelectorAll('video,audio').forEach(function(m){m.volume=" + ses.ToString("0.00", CultureInfo.InvariantCulture) + (sayfa ? "" : ";m.muted=" + (ses <= 0 ? "true" : "false")) + "});window.__ordekYavas&&__ordekYavas(" + (yavas ? "true" : "false") + ");" + (sayfa ? "" : "document.getElementById('o').style.objectFit='" + Uyum(olcek) + "'"));
    }
    public void Ayarla(double v, string o, bool y) { if (Math.Abs(v - ses) < .004 && o == olcek && y == yavas) return; ses = v; olcek = o; yavas = y; Uygula(); }
    async void Duraklat() { try { c.IsVisible = false; await Task.Delay(300); if (!dead && !oynuyor) await w.TrySuspendAsync(); } catch (Exception) { } }
    public void Oynat(bool on)
    {
        if (on == oynuyor) return; oynuyor = on; if (c == null || w == null) return;
        if (on) { try { w.Resume(); c.IsVisible = true; Uygula(); } catch (Exception) { } } else Duraklat();
    }
    public bool Oynuyor { get { return oynuyor; } }
    public bool Interaktif { get { return sayfa && hazir && oynuyor && !dead; } }
    public void Boyutla() { if (c != null) c.Bounds = new Rectangle(Point.Empty, ui.ClientSize); }
    // Masaustundeki fareyi sayfaya iletir
    public void Fare(string tur, int x, int y, bool basili)
    {
        if (!Interaktif) return; double k = c.RasterizationScale; Func<double, string> f = v => v.ToString("0.0", CultureInfo.InvariantCulture);
        var t = w.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent", "{\"type\":\"" + tur + "\",\"x\":" + f(x / k) + ",\"y\":" + f(y / k) + ",\"button\":\"" + (tur == "mouseMoved" && !basili ? "none" : "left") + "\",\"buttons\":" + (basili ? 1 : 0) + ",\"clickCount\":" + (tur == "mouseMoved" ? 0 : 1) + "}");
    }
    public string Ozet() { return "web hazir=" + hazir + " baslik=" + (w == null ? "-" : w.DocumentTitle); }
    public void Kapat() { dead = true; if (c != null) { try { c.Close(); } catch (Exception) { } c = null; w = null; } }
}
