// Ördek Live Wallpaper - galeri: Sucrose Store'daki (github.com/Taiizor/Store) video duvar kagitlarini listeler, indirir, uygular.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

public class Duvar
{
    public string k { get; set; } // kategori
    public string n { get; set; } // klasor adi
    public string t { get; set; } // baslik
    public string v { get; set; } // video dosyasi (bos: video degil, gosterilmez)
    public string c { get; set; } // kapak resmi
    public string y { get; set; } // yapan
    public bool a { get; set; }   // yetiskin icerik
    [ScriptIgnore] public string m { get; set; } // magaza (bos: Sucrose ya da kendi dosyasi)
    [ScriptIgnore] public string u { get; set; } // magazadaki adresi
    public int s { get; set; }    // dizin surumu (2: web ve gif de denetlendi)
}

static class GaleriVeri
{
    const string Kok = "https://raw.githubusercontent.com/Taiizor/Store/develop/";
    public static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
    public static readonly HttpClient Indirici = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
    static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 50000000 };
    public static string Dosya { get { return Path.Combine(Ayar.Klasor, "galeri.json"); } }
    public static string Adres(Duvar d, string f) { if (d.m != null) return f; return Kok + string.Join("/", ("src/" + d.k + "/" + d.n + "/" + f).Split('/').Select(Uri.EscapeDataString)); }
    public static List<Duvar> Oku() { return File.Exists(Dosya) ? Json.Deserialize<List<Duvar>>(File.ReadAllText(Dosya, Encoding.UTF8)) : new List<Duvar>(); }
    static object Al(Dictionary<string, object> d, string k) { object o; return d.TryGetValue(k, out o) ? o : null; }

    // Cocuk / resit olmayan cagristiran basliklar yetiskin bolumune hic alinmaz
    static readonly System.Text.RegularExpressions.Regex Yasak = new System.Text.RegularExpressions.Regex(@"loli|shota|child|\bkids?\b|school|student|\bteens?\b|\bbaby\b|little girl|young girl", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    // Yalnizca yeni eklenenlerin bilgisini indirir
    public static async Task<int> Yenile(Action<int, int> ilerleme)
    {
        var eski = Oku().ToDictionary(d => d.k + "/" + d.n); var liste = new List<Duvar>();
        var kok = (Dictionary<string, object>)Json.DeserializeObject(await Http.GetStringAsync(Kok + "src/Store.json").ConfigureAwait(false));
        foreach (var kat in (Dictionary<string, object>)kok["Categories"])
            foreach (var w in (Dictionary<string, object>)((Dictionary<string, object>)kat.Value)["Wallpapers"])
            {
                var o = (Dictionary<string, object>)w.Value; bool yet = !false.Equals(Al(o, "Adult")); if (yet && (Yasak.IsMatch(w.Key) || kat.Key == "Kids and Cartoon")) continue;
                liste.Add(new Duvar { k = kat.Key, n = w.Key, c = Al(o, "Cover") as string, a = yet });
            }
        var sonuc = new List<Duvar>(); int yapilan = 0; var kapi = new SemaphoreSlim(10);
        await Task.WhenAll(liste.Select(async d =>
        {
            Duvar e; if (eski.TryGetValue(d.k + "/" + d.n, out e) && (e.v != null || e.s == 2)) { e.a = d.a; lock (sonuc) sonuc.Add(e); return; }
            await kapi.WaitAsync().ConfigureAwait(false);
            try
            {
                for (int i = 0; i < 4; i++)
                {
                    bool bekle = false;
                    try
                    {
                        using (var r = await Http.GetAsync(Adres(d, "SucroseInfo.json")).ConfigureAwait(false))
                        {
                            if ((int)r.StatusCode == 404) break; r.EnsureSuccessStatusCode();
                            var b = (Dictionary<string, object>)Json.DeserializeObject((await r.Content.ReadAsStringAsync().ConfigureAwait(false)).TrimStart('﻿')); var s = Al(b, "Source") as string ?? "";
                            d.t = Al(b, "Title") as string ?? d.n; if (d.a && Yasak.IsMatch(d.t + " " + Al(b, "Description"))) break; d.y = Al(b, "Author") as string;
                            d.s = 2; var uz = s.ToLowerInvariant(); var tip = Al(b, "Type");
                            bool uygun = (3.Equals(tip) && (uz.EndsWith(".mp4") || uz.EndsWith(".webm"))) || (0.Equals(tip) && uz.EndsWith(".gif")) || (2.Equals(tip) && uz.EndsWith(".html"));
                            d.v = uygun && !s.StartsWith("http") && s == Path.GetFileName(s) ? s : null;
                            if (d.v != null && Ayar.Sayfa(d.v)) // Sucrose'a ozel ses / sistem verisi isteyenler burada calismaz
                                using (var q = await Http.GetAsync(Adres(d, "SucroseCompatible.json")).ConfigureAwait(false)) if ((int)q.StatusCode != 404) { q.EnsureSuccessStatusCode(); d.v = null; }
                            lock (sonuc) sonuc.Add(d); break;
                        }
                    }
                    catch (HttpRequestException) { bekle = true; }
                    catch (TaskCanceledException) { bekle = true; }
                    catch (ArgumentException) { break; }
                    if (bekle) await Task.Delay(3000 * (i + 1)).ConfigureAwait(false);
                }
            }
            finally { kapi.Release(); int y = Interlocked.Increment(ref yapilan); if (ilerleme != null) ilerleme(y, liste.Count - eski.Count); }
        })).ConfigureAwait(false);
        var tmp = Dosya + ".yeni"; File.WriteAllText(tmp, Json.Serialize(sonuc.OrderBy(d => d.k).ThenBy(d => d.t).ToList()), new UTF8Encoding(false));
        if (File.Exists(Dosya)) File.Replace(tmp, Dosya, null); else File.Move(tmp, Dosya);
        return sonuc.Count(d => d.v != null) - eski.Values.Count(d => d.v != null);
    }

    static string Temiz(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Trim().TrimEnd('.'); }
    public static string VideoYolu(Duvar d) { if (d.m != null) return MagazaVeri.VideoYolu(d); var ad = Temiz(d.k + " - " + d.n); return Ayar.Sayfa(d.v) ? Path.Combine(Ayar.WebKlasoru, ad, d.v) : Path.Combine(Ayar.VideoKlasoru, ad + Path.GetExtension(d.v).ToLowerInvariant()); }
    public static string KapakYolu(Duvar d) { if (d.m != null) return MagazaVeri.KapakYolu(d); return Path.Combine(Ayar.Klasor, "kapaklar", Temiz(d.k + " - " + d.n) + ".jpg"); }

    // Web duvar kagidi bir klasordur: dosya listesini alir, hepsini gecici klasore indirir, tamamsa yerine tasir
    public static async Task IndirWeb(Duvar d, Action<double, double> ilerleme, CancellationToken iptal)
    {
        var hedef = Path.GetDirectoryName(VideoYolu(d)); var tmp = hedef + "." + Guid.NewGuid().ToString("N").Substring(0, 6) + ".parca"; var kok = Path.GetFullPath(tmp) + "\\";
        var iste = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/repos/Taiizor/Store/git/trees/" + Uri.EscapeDataString("develop:src/" + d.k + "/" + d.n) + "?recursive=1"); iste.Headers.Add("User-Agent", "OrdekWallpaper");
        Dictionary<string, object> agac; using (var r = await Http.SendAsync(iste, iptal).ConfigureAwait(false)) { if ((int)r.StatusCode == 403 || (int)r.StatusCode == 429) throw new IOException(L.T("GitHub saatlik sınırı doldu, biraz sonra yeniden dene.")); r.EnsureSuccessStatusCode(); agac = (Dictionary<string, object>)Json.DeserializeObject(await r.Content.ReadAsStringAsync().ConfigureAwait(false)); }
        var yasak = new[] { ".exe", ".dll", ".bat", ".cmd", ".ps1", ".vbs", ".lnk", ".msi", ".scr", ".com", ".hta", ".url" }; var l = new List<KeyValuePair<string, long>>();
        foreach (Dictionary<string, object> x in (object[])agac["tree"])
        {
            var p = (string)x["path"]; if ((string)x["type"] != "blob" || p == "preview.gif" || yasak.Contains(Path.GetExtension(p).ToLowerInvariant())) continue;
            if (p.IndexOfAny(new[] { (char)92, (char)58 }) >= 0 || !Path.GetFullPath(Path.Combine(tmp, p)).StartsWith(kok, StringComparison.OrdinalIgnoreCase)) continue; l.Add(new KeyValuePair<string, long>(p, Convert.ToInt64(x["size"])));
        }
        double top = l.Sum(x => (double)x.Value), biten = 0; if (top > 400e6 || l.Count > 3000) throw new IOException(L.T("Bu duvar kağıdı çok büyük."));
        try
        {
            foreach (var x in l) { double b = biten; await Indir(Adres(d, x.Key), Path.Combine(tmp, x.Key), ilerleme == null ? (Action<double, double>)null : (al, _) => ilerleme(b + al, top), iptal).ConfigureAwait(false); biten += x.Value; }
            if (!File.Exists(Path.Combine(tmp, d.v))) throw new IOException(L.T("Duvar kağıdının ana dosyası eksik.")); File.WriteAllText(Path.Combine(tmp, "_ana.txt"), d.v);
            if (Directory.Exists(hedef)) Directory.Delete(hedef, true); Directory.Move(tmp, hedef);
        }
        finally { if (Directory.Exists(tmp)) try { Directory.Delete(tmp, true); } catch (IOException) { } }
    }

    public static async Task Indir(string url, string hedef, Action<double, double> ilerleme, CancellationToken iptal)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(hedef)); var tmp = hedef + "." + Guid.NewGuid().ToString("N").Substring(0, 6) + ".parca";
        try
        {
            using (var r = await Indirici.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, iptal).ConfigureAwait(false))
            {
                r.EnsureSuccessStatusCode(); long top = r.Content.Headers.ContentLength ?? -1, al = 0; var b = new byte[131072];
                using (var g = await r.Content.ReadAsStreamAsync().ConfigureAwait(false)) using (var c = File.Create(tmp))
                    while (true)
                    {
                        var oku = g.ReadAsync(b, 0, b.Length, iptal);
                        if (await Task.WhenAny(oku, Task.Delay(30000, iptal)).ConfigureAwait(false) != oku) { iptal.ThrowIfCancellationRequested(); throw new IOException(L.T("Bağlantı yanıt vermiyor.")); }
                        int n = await oku.ConfigureAwait(false); if (n == 0) break; c.Write(b, 0, n); al += n; if (ilerleme != null) ilerleme(al, top);
                    }
                if (top > 0 && al != top) throw new IOException(L.T("İndirme yarım kaldı."));
            }
            if (File.Exists(hedef)) File.Delete(hedef); File.Move(tmp, hedef);
        }
        finally { if (File.Exists(tmp)) try { File.Delete(tmp); } catch (IOException) { } }
    }
}

static class GaleriUygulama
{
    public static void Calistir(string test)
    {
        bool ilk; using (new Mutex(true, test == null ? "OrdekWallpaperGaleri" : "OrdekWallpaperGaleriTest", out ilk))
        {
            if (!ilk) { try { Microsoft.VisualBasic.Interaction.AppActivate("Ördek Live Wallpaper"); } catch (ArgumentException) { } return; }
            GaleriPencere.Denemede = test != null; var p = new GaleriPencere();
            if (test != null && test.StartsWith("magaza:")) { p.ShowActivated = p.ShowInTaskbar = false; p.WindowStartupLocation = WindowStartupLocation.Manual; p.Left = -6000; p.Loaded += delegate { p.MagazaDene(test.Substring(7)); }; }
            else if (test != null && test.StartsWith("foto:")) { p.ShowActivated = p.ShowInTaskbar = false; p.WindowStartupLocation = WindowStartupLocation.Manual; p.Left = -8000; p.Loaded += delegate { p.Fotograf(test.Substring(5)); }; }
            else if (test != null) p.Loaded += delegate { p.Dene(test); };
            new Application().Run(p);
        }
    }
}
