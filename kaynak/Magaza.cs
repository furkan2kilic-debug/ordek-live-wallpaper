// Ördek Live Wallpaper - ek kaynaklar: MoeWalls, MotionBGs ve Pixabay; Sucrose listesiyle tek galeride, ayni kartlarla.
// Yalnizca bakilan sayfa ve secilen video istenir, hicbir site toptan taranmaz. Hep en fazla 1080p iner.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

class MagazaSayfa { public List<Duvar> Liste = new List<Duvar>(); public bool Devam; }

static class MagazaVeri
{
    public static readonly string[] Adlar = { "MoeWalls", "MotionBGs", "Pixabay" };
    public static readonly Dictionary<string, string[]> Kategoriler = new Dictionary<string, string[]> {
        { "MoeWalls", new[] { "anime=Anime", "games=Oyun", "fantasy=Fantastik", "landscape=Manzara", "sci-fi=Bilim Kurgu", "movies=Film ve Dizi", "vehicle=Araçlar", "animal=Hayvanlar", "abstract=Soyut", "pixel-art=Piksel Sanatı", "lifestyle=Yaşam", "others=Diğer" } },
        { "MotionBGs", new[] { "anime=Anime", "games=Oyun", "superhero=Süper Kahramanlar", "car=Arabalar", "space=Uzay", "nature=Doğa", "fantasy=Fantastik", "animal=Hayvanlar", "cat=Kediler", "cyberpunk=Cyberpunk", "dragon=Ejderha", "football=Futbol", "dark=Karanlık" } },
        { "Pixabay", new[] { "backgrounds=Arka plan", "nature=Doğa", "animals=Hayvanlar", "places=Yerler", "travel=Gezi", "science=Bilim", "buildings=Binalar", "transportation=Araçlar", "sports=Spor", "music=Müzik", "people=İnsanlar" } } };
    const string Kimlik = "DuvarKagidi/1.0"; static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };
    static MagazaVeri() { Http.DefaultRequestHeaders.Add("User-Agent", Kimlik); GaleriVeri.Indirici.DefaultRequestHeaders.Add("User-Agent", Kimlik); }
    static string Onbellek { get { return Path.Combine(Ayar.Klasor, "magaza-onbellek"); } }
    public static string OnbellekYolu(string url) { using (var m = MD5.Create()) return Path.Combine(Onbellek, BitConverter.ToString(m.ComputeHash(Encoding.UTF8.GetBytes(url))).Replace("-", "") + ".txt"); }

    // Ayni sayfa yeniden istenmesin diye saklanir (Pixabay kurali: 24 saat). Ilk satir: yonlendirme sonrasi adres
    static async Task<string[]> Getir(string url, double saat, string anahtar)
    {
        var f = OnbellekYolu(anahtar); if (File.Exists(f) && (DateTime.Now - File.GetLastWriteTime(f)).TotalHours < saat) { var h = File.ReadAllText(f, Encoding.UTF8); int i = h.IndexOf('\n'); if (i > 0) return new[] { h.Substring(0, i), h.Substring(i + 1) }; }
        using (var r = await Http.GetAsync(url).ConfigureAwait(false))
        {
            int k = (int)r.StatusCode; if (k == 404) return new[] { url, "" }; if (k == 429) throw new IOException(L.T("Mağaza çok sık istendi, bir dakika sonra yeniden dene.")); if (k == 400 && url.Contains("pixabay")) throw new UnauthorizedAccessException(L.T("Pixabay anahtarı geçersiz.")); if (k == 403) throw new IOException(L.T("Mağaza şu an erişime izin vermiyor.")); r.EnsureSuccessStatusCode();
            var h = await r.Content.ReadAsStringAsync().ConfigureAwait(false); var son = r.RequestMessage.RequestUri.AbsoluteUri; if (url.Contains("pixabay")) son = "pixabay";
            try { Directory.CreateDirectory(Onbellek); foreach (var e in Directory.GetFiles(Onbellek)) if ((DateTime.Now - File.GetLastWriteTime(e)).TotalHours > 48) File.Delete(e); File.WriteAllText(f, son + "\n" + h, new UTF8Encoding(false)); } catch (IOException) { } return new[] { son, h };
        }
    }
    static string Coz(string s) { return WebUtility.HtmlDecode(s ?? "").Trim(); }
    static string Kirp(string s) { return Regex.Replace(Coz(s), @"\s+live wallpaper$", "", RegexOptions.IgnoreCase); }
    static string Temiz(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); s = s.Trim().TrimEnd('.'); return s.Length > 100 ? s.Substring(0, 100).Trim() : s; }
    public static string VideoYolu(Duvar d) { return Path.Combine(Ayar.VideoKlasoru, Temiz(d.m + " - " + d.n) + (d.m == Wallhaven ? DuzUzanti(d.u) : ".mp4")); }
    // ---------- duz duvar kagitlari: Wallhaven'in resmi ucretsiz API'si (anahtarsiz, yalniz SFW) ----------
    public const string Wallhaven = "Wallhaven";
    public static readonly string[] TumAdlar = { "MoeWalls", "MotionBGs", "Pixabay", Wallhaven };
    static string DuzUzanti(string u) { var e = Path.GetExtension(u ?? "").ToLowerInvariant(); return e == ".png" ? ".png" : ".jpg"; }
    static bool ResimMi(string f) { var b = new byte[4]; using (var s = File.OpenRead(f)) if (s.Length < 10000 || s.Read(b, 0, 4) < 4) return false; return (b[0] == 0xFF && b[1] == 0xD8) || (b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47); }
    static string Ilk(string s) { return string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1); }
    // kat: "" hepsi, "anime" anime kategorisi, baska her sey arama kelimesi (genel kategoride)
    static async Task<MagazaSayfa> WallhavenSayfa(string kat, string ara, int no)
    {
        var s = new MagazaSayfa(); string kategori = kat == "anime" ? "010" : kat == "" ? "110" : "100";
        var sorgu = ((kat != "" && kat != "anime" ? kat : "") + " " + (ara ?? "")).Trim();
        var p = "categories=" + kategori + "&purity=100&atleast=1920x1080&ratios=16x9,16x10&sorting=" + (sorgu != "" ? "relevance" : "favorites") + "&page=" + no + (sorgu != "" ? "&q=" + Uri.EscapeDataString(sorgu) : "");
        var r = await Getir("https://wallhaven.cc/api/v1/search?" + p, 6, "wallhaven?" + p).ConfigureAwait(false); if (r[1] == "") return s;
        var o = (Dictionary<string, object>)new JavaScriptSerializer { MaxJsonLength = 20000000 }.DeserializeObject(r[1]);
        foreach (Dictionary<string, object> h in (object[])o["data"])
        {
            if (Convert.ToString(h["purity"]) != "sfw") continue; var id = Convert.ToString(h["id"]); var cozunurluk = Convert.ToString(h["resolution"]).Replace("x", "×");
            var kucuk = (Dictionary<string, object>)h["thumbs"]; var tur = Convert.ToString(h["category"]) == "anime" ? "Anime" : L.T("Genel");
            s.Liste.Add(new Duvar { m = Wallhaven, n = id, t = (sorgu != "" ? Ilk(sorgu) : tur) + " · " + id, y = cozunurluk, u = Convert.ToString(h["path"]), c = Convert.ToString(kucuk["large"]), v = "resim" + DuzUzanti(Convert.ToString(h["path"])) });
        }
        var meta = (Dictionary<string, object>)o["meta"]; s.Devam = no < Convert.ToInt32(meta["last_page"]); return s;
    }
    public static string KapakYolu(Duvar d) { return Path.Combine(Ayar.Klasor, "kapaklar", Temiz(d.m + " - " + d.n) + ".jpg"); }
    static string Baslik(string slug) { var s = Regex.Replace(slug, "-live-wallpaper$", "").Replace('-', ' ').Trim(); return s == "" ? "Video" : char.ToUpperInvariant(s[0]) + s.Substring(1); }

    public static async Task<MagazaSayfa> Sayfa(string m, string kat, string ara, int no, string anahtar)
    {
        if (m == Wallhaven) return await WallhavenSayfa(kat, ara, no).ConfigureAwait(false);
        var s = new MagazaSayfa(); var q = Uri.EscapeDataString(ara ?? "");
        if (m == "MoeWalls")
        {
            var pg = no > 1 ? "page/" + no + "/" : ""; var r = await Al("https://moewalls.com/" + (ara != "" ? pg + "?s=" + q + "&resolutions=1920x1080" : kat != "" ? "category/" + kat + "/" + pg + "?resolutions=1920x1080" : "resolution/1920x1080/" + pg)).ConfigureAwait(false);
            foreach (Match x in Regex.Matches(r[1], "<article class=\"entry-tpl[^>]*?resolutions-1920x1080.*?</article>", RegexOptions.Singleline))
            {
                var a = Regex.Match(x.Value, "<a title=\"([^\"]*)\"[^>]*href=\"(https://moewalls\\.com/[a-z0-9-]+/([a-z0-9-]+)/)\""); var i = Regex.Match(x.Value, "<img[^>]*?\\ssrc=\"(https://moewalls\\.com/[^\"]+)\""); if (!a.Success || !i.Success) continue;
                s.Liste.Add(new Duvar { m = m, t = Kirp(a.Groups[1].Value), n = Baslik(a.Groups[3].Value), u = a.Groups[2].Value, c = Coz(i.Groups[1].Value), v = "video.mp4" });
            }
            s.Devam = r[1].Contains("/page/" + (no + 1) + "/");
        }
        else if (m == "MotionBGs")
        {
            string kok = "https://motionbgs.com/" + (kat != "" ? "tag:" + kat + "/" : ""); string[] r = null;
            if (ara != "") { r = await Al("https://motionbgs.com/search?q=" + q).ConfigureAwait(false); kok = r[0]; if (no > 1) { if (!kok.Contains("/tag:")) return s; r = null; } }
            if (r == null) r = await Al(no > 1 ? kok + no + "/" : kok).ConfigureAwait(false);
            foreach (Match x in Regex.Matches(r[1], "<a title=\"([^\"]*)\" href=/([^ >/]+)>\\s*<figure>.*?</a>", RegexOptions.Singleline))
            {
                var i = Regex.Match(x.Value, "<img[^>]*?\\ssrc=\"?(/i/[^\" >]+)"); if (!i.Success) continue; var n = Baslik(x.Groups[2].Value); if (s.Liste.Any(y => y.n == n)) continue;
                s.Liste.Add(new Duvar { m = m, t = Kirp(x.Groups[1].Value), n = n, u = "https://motionbgs.com/" + x.Groups[2].Value, c = "https://motionbgs.com" + Coz(i.Groups[1].Value), v = "video.mp4" });
            }
            var yol = kok.StartsWith("https://motionbgs.com/search") ? null : new Uri(kok).AbsolutePath; s.Devam = yol != null && Regex.IsMatch(r[1], "href=\"?" + Regex.Escape(yol + (no + 1)) + "/");
        }
        else
        {
            if (string.IsNullOrEmpty(anahtar)) throw new UnauthorizedAccessException(""); var p = "&safesearch=true&min_width=1920&per_page=24&page=" + no + (ara != "" ? "&q=" + q : "&q=" + (kat != "" ? "" : "wallpaper")) + (kat != "" ? "&category=" + kat : "");
            var r = await Getir("https://pixabay.com/api/videos/?key=" + Uri.EscapeDataString(anahtar) + p, 24, "pixabay" + p).ConfigureAwait(false); if (r[1] == "") return s; var o = (Dictionary<string, object>)new JavaScriptSerializer { MaxJsonLength = 20000000 }.DeserializeObject(r[1]);
            foreach (Dictionary<string, object> h in (object[])o["hits"])
            {
                var l = ((Dictionary<string, object>)h["videos"]).Values.OfType<Dictionary<string, object>>().Where(v => Convert.ToString(v["url"]) != "" && Convert.ToInt32(v["width"]) > 0 && Convert.ToInt32(v["width"]) <= 1920 && Convert.ToInt32(v["height"]) <= 1200).OrderByDescending(v => Convert.ToInt32(v["width"])).ToList(); if (l.Count == 0 || Convert.ToInt32(l[0]["width"]) < 1280) continue;
                object kp; var et = Regex.Replace(Convert.ToString(h["tags"]), @"\s*,\s*", ", "); var t = string.Join(", ", et.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries).Take(3)); if (t == "") t = "Video"; t = char.ToUpperInvariant(t[0]) + t.Substring(1);
                s.Liste.Add(new Duvar { m = m, t = t, n = t + " " + h["id"], y = Convert.ToString(h["user"]), u = Convert.ToString(l[0]["url"]), c = l[0].TryGetValue("thumbnail", out kp) ? Convert.ToString(kp) : "", v = "video.mp4" });
            }
            s.Devam = no * 24 < Math.Min(500, Convert.ToInt32(o["totalHits"]));
        }
        return s;
    }
    static Task<string[]> Al(string url) { return Getir(url, 1, url); }

    public static async Task Indir(Duvar d, string yol, Action<double, double> ilerle, CancellationToken iptal)
    {
        string adres = d.u;
        if (d.m == Wallhaven)
        {
            var g = yol + ".kontrol"; try { await GaleriVeri.Indir(adres, g, ilerle, iptal).ConfigureAwait(false); if (!ResimMi(g)) throw new IOException(L.T("inen dosya resim değil.")); if (File.Exists(yol)) File.Delete(yol); File.Move(g, yol); } finally { if (File.Exists(g)) try { File.Delete(g); } catch (IOException) { } }
            return;
        }
        if (d.m == "MotionBGs") { var x = Regex.Match((await Al(d.u).ConfigureAwait(false))[1], "href=\"?(/dl/hd/\\d+)"); if (!x.Success) throw new IOException(L.T("bunun 1080p sürümü yok.")); adres = "https://motionbgs.com" + x.Groups[1].Value; }
        else if (d.m == "MoeWalls") { using (var r = await Http.GetAsync(d.u, iptal).ConfigureAwait(false)) { r.EnsureSuccessStatusCode(); var x = Regex.Match(await r.Content.ReadAsStringAsync().ConfigureAwait(false), "id=\"moe-download\"[^>]*data-url=\"([^\"]+)\""); if (!x.Success) throw new IOException(L.T("indirme bağlantısı bulunamadı.")); adres = "https://go.moewalls.com/download.php?video=" + Coz(x.Groups[1].Value); } }
        iptal.ThrowIfCancellationRequested(); var gecici = yol + ".kontrol"; try { await GaleriVeri.Indir(adres, gecici, ilerle, iptal).ConfigureAwait(false); if (!Saglam(gecici)) throw new IOException(L.T("inen dosya video değil.")); if (Dash(gecici)) DashCevir(gecici, iptal); if (File.Exists(yol)) File.Delete(yol); File.Move(gecici, yol); } finally { if (File.Exists(gecici)) try { File.Delete(gecici); } catch (IOException) { } }
    }

    // MotionBGs bazi videolari parcali "DASH" MP4 olarak verir; Windows'un video motoru bunlari oynatamaz (kod 3).
    // Boyleyse ffmpeg ile, yeniden kodlamadan (kayipsiz) normal MP4'e cevrilir.
    static bool Dash(string f)
    {
        var b = new byte[64 * 1024]; int n; using (var s = File.OpenRead(f)) n = s.Read(b, 0, b.Length);
        if (n >= 12 && Encoding.ASCII.GetString(b, 8, 4) == "dash") return true;
        return Encoding.ASCII.GetString(b, 0, n).Contains("moof"); // marka farkli olsa da parcali dosya
    }
    static string FfmpegBul()
    {
        var yer = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var adaylar = new List<string> { Path.Combine(yer, @"Microsoft\WinGet\Links\ffmpeg.exe") };
        var yol = Environment.GetEnvironmentVariable("PATH") ?? ""; foreach (var p in yol.Split(';')) if (p.Trim() != "") adaylar.Add(Path.Combine(p.Trim(), "ffmpeg.exe"));
        var paket = Path.Combine(yer, @"Microsoft\WinGet\Packages"); if (Directory.Exists(paket)) foreach (var d in Directory.GetDirectories(paket, "*FFmpeg*")) try { adaylar.AddRange(Directory.GetFiles(d, "ffmpeg.exe", SearchOption.AllDirectories)); } catch (Exception) { }
        foreach (var a in adaylar) try { if (File.Exists(a)) return a; } catch (Exception) { }
        return null;
    }
    static void DashCevir(string f, CancellationToken iptal)
    {
        var ff = FfmpegBul(); if (ff == null) throw new IOException(L.T("bu video Windows'un oynatamadığı parçalı (DASH) biçimde. Çevirmek için ffmpeg gerekli: 'winget install Gyan.FFmpeg'"));
        var cikti = f + ".mp4";
        try
        {
            var bilgi = new System.Diagnostics.ProcessStartInfo(ff, "-v error -y -i \"" + f + "\" -c copy -movflags +faststart \"" + cikti + "\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
            using (var p = System.Diagnostics.Process.Start(bilgi))
            {
                var hata = p.StandardError.ReadToEndAsync();
                while (!p.WaitForExit(200)) if (iptal.IsCancellationRequested) { try { p.Kill(); } catch (Exception) { } iptal.ThrowIfCancellationRequested(); }
                if (p.ExitCode != 0 || !File.Exists(cikti) || !Saglam(cikti)) throw new IOException(L.T("DASH video çevrilemedi: ") + hata.Result.Trim());
            }
            File.Delete(f); File.Move(cikti, f);
        }
        finally { if (File.Exists(cikti)) try { File.Delete(cikti); } catch (IOException) { } }
    }
    static bool Saglam(string f) { var b = new byte[12]; using (var s = File.OpenRead(f)) if (s.Length < 10000 || s.Read(b, 0, 12) < 12) return false; return Encoding.ASCII.GetString(b, 4, 4) == "ftyp"; } // adina degil icerigine bakar
}

partial class GaleriPencere
{
    // ---------- tek galeri: yerel liste ve uc kaynak ayni sayfada, karisik sirayla ----------
    // Her satir: gorunen ad | yerel kategoriler | MoeWalls | MotionBGs | Pixabay (bos: o kaynakta bu kategori yok)
    static readonly string[][] Birlesik = {
        new[] { "Anime", "Anime", "anime", "anime", "" },
        new[] { L.T("Oyun"), "Game", "games", "games", "" },
        new[] { L.T("Fantastik"), "Fantasy,Enchanted Forests,Medieval", "fantasy", "fantasy", "" },
        new[] { L.T("Doğa ve Manzara"), "Nature,Landscape,Seasons,Sky", "landscape", "nature", "nature" },
        new[] { L.T("Uzay"), "Space,Galaxy", "", "space", "" },
        new[] { L.T("Bilim Kurgu"), "Science Fiction", "sci-fi", "cyberpunk", "" },
        new[] { L.T("Film ve Dizi"), "Film and TV", "movies", "", "" },
        new[] { L.T("Süper Kahramanlar"), "Superheroes", "", "superhero", "" },
        new[] { L.T("Araçlar"), "Vehicles", "vehicle", "car", "transportation" },
        new[] { L.T("Hayvanlar"), "Animals", "animal", "animal", "animals" },
        new[] { L.T("Soyut"), "Abstract,Geometric Patterns,Colorful", "abstract", "", "backgrounds" },
        new[] { L.T("Piksel Sanatı"), "Pixel Art", "pixel-art", "", "" },
        new[] { L.T("Spor"), "Sports", "", "football", "sports" },
        new[] { L.T("Müzik"), "Music", "", "", "music" },
        new[] { L.T("Şehirler"), "Cities and Places,Architecture and Buildings", "", "", "places" },
        new[] { L.T("Karanlık ve Korku"), "Horror,Halloween", "", "dark", "" },
        new[] { L.T("Yaşam"), "Lifestyle", "lifestyle", "", "" } };
    const int YerelSayfa = 24;

    string KatEtiket() { if (ozelFiltre != null) return ozelFiltre; return kategori.SelectedItem == null ? "" : (string)((ComboBoxItem)kategori.SelectedItem).Tag; }
    static bool YerelUyar(string etiket, Duvar d)
    {
        if (etiket == "") return true; if (etiket == "#web") return Ayar.Sayfa(d.v);
        if (etiket.StartsWith("b:")) return Birlesik[int.Parse(etiket.Substring(2))][1].Split(',').Contains(d.k);
        return etiket.StartsWith("s:") && d.k == etiket.Substring(2);
    }
    static string KaynakKat(string etiket, int kaynak) // null: bu kaynak bu kategoride aranmaz
    {
        if (etiket == "") return ""; if (!etiket.StartsWith("b:")) return null;
        var k = Birlesik[int.Parse(etiket.Substring(2))][2 + kaynak]; return k == "" ? null : k;
    }
    static async Task<MagazaSayfa> KaynakGetir(string m, string k, string q, int no, string anahtar)
    {
        try { return await Task.Run(() => MagazaVeri.Sayfa(m, k, q, no, anahtar)).ConfigureAwait(false); } catch (Exception) { return null; } // biri cokerse digerleri yine gosterilir
    }

    async Task BirlesikGoster()
    {
        bool duz = sekme == "duz";
        surum++; int s = surum; var yerel = duz ? new List<Duvar>() : Suz(); int no = sayfa + 1; var etiket = KatEtiket(); var pix = ayar.pixabay;
        var q = ara.Text.Trim(); string en; if (Sozluk.TryGetValue(q.ToLower(new System.Globalization.CultureInfo("tr-TR")), out en)) q = en;
        kartlar.Children.Clear(); kartlar.Children.Add(T(L.T("Yükleniyor…"), 15, Soluk)); sayfaYazi.Text = L.T("Sayfa ") + no; geri.IsEnabled = ileri.IsEnabled = false; if (kaydir != null) kaydir.ScrollToTop();
        var isler = new List<Task<MagazaSayfa>>();
        if (duz) isler.Add(KaynakGetir(MagazaVeri.Wallhaven, duzKat, q, no, null));
        else for (int i = 0; i < MagazaVeri.Adlar.Length; i++)
        {
            var m = MagazaVeri.Adlar[i]; var k = KaynakKat(etiket, i); if (k == null || (m == "Pixabay" && string.IsNullOrEmpty(pix))) continue;
            isler.Add(KaynakGetir(m, k, q, no, pix));
        }
        var sonuc = await Task.WhenAll(isler); if (s != surum) return;
        var listeler = new List<List<Duvar>> { yerel.Skip(sayfa * YerelSayfa).Take(YerelSayfa).ToList() }; bool devam = no * YerelSayfa < yerel.Count; int hata = 0;
        foreach (var r in sonuc) { if (r == null) { hata++; continue; } listeler.Add(r.Liste); devam |= r.Devam; }
        kartlar.Children.Clear(); int n = 0; var goruldu = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; listeler.Any(l => i < l.Count); i++) foreach (var l in listeler) if (i < l.Count && goruldu.Add(Yol(l[i]))) { kartlar.Children.Add(Kart(l[i])); n++; }
        geri.IsEnabled = sayfa > 0; ileri.IsEnabled = devam;
        if (n > 0) return;
        if (hata > 0 && hata == isler.Count && yerel.Count == 0) { var p = new StackPanel(); p.Children.Add(T(L.T("Galeriye bağlanılamadı. İnternetini kontrol et."), 15, Soluk)); var b = D(L.T("Yeniden dene"), Vurgu, Goster); b.Margin = new Thickness(0, 12, 0, 0); p.Children.Add(b); kartlar.Children.Add(p); }
        else kartlar.Children.Add(T(tumu.Count == 0 && isler.Count == 0 ? L.T("Galeri yükleniyor…") : L.T("Sonuç bulunamadı."), 15, Soluk));
    }

    // ---------- inen videolarin kapagi: Windows'un kucuk resmi ----------
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IKucukResim { [PreserveSig] int GetImage(Win.P boy, int f, out IntPtr hbm); }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SHCreateItemFromParsingName(string p, IntPtr b, [In] ref Guid g, [MarshalAs(UnmanagedType.Interface)] out IKucukResim o);
    static BitmapSource KucukResim(string f)
    {
        BitmapSource r = null; var t = new Thread(() => { try { var g = typeof(IKucukResim).GUID; IKucukResim o; SHCreateItemFromParsingName(f, IntPtr.Zero, ref g, out o); IntPtr h; if (o.GetImage(new Win.P { X = 496, Y = 280 }, 0x9, out h) == 0) { r = Imaging.CreateBitmapSourceFromHBitmap(h, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); r.Freeze(); Win.DeleteObject(h); } } catch (Exception) { } }); t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(8000); return r;
    }
    async Task YerelKapak(string f, Border hedef, int s) { await resimKapi.WaitAsync(); try { if (s != surum) return; var b = await Task.Run(() => KucukResim(f)); if (b != null && s == surum) { hedef.Background = new ImageBrush(b) { Stretch = Stretch.UniformToFill }; hedef.Child = null; } } finally { resimKapi.Release(); } }

    // ---------- deneme: --galeri --test magaza:<komut dosyasi> (ekran disinda calisir) ----------
    public async void MagazaDene(string dosya)
    {
        var g = new StringBuilder(); await Task.Delay(1500);
        foreach (var sat in File.ReadAllLines(dosya, Encoding.UTF8))
        {
            int i = sat.IndexOf(' '); string k = i < 0 ? sat : sat.Substring(0, i), v = i < 0 ? "" : sat.Substring(i + 1);
            try
            {
                if (k == "sekme") Sekme(v); else if (k == "bekle") await Task.Delay(int.Parse(v)); else if (k == "ara") ara.Text = v; else if (k == "kat") kategori.SelectedItem = kategori.Items.Cast<ComboBoxItem>().First(x => (string)x.Tag == v); else if (k == "ileri") { sayfa++; Goster(); } else if (k == "resim") Cek(v);
                else if (k == "durum") { var l = Dugmeler(kartlar).ToList(); g.AppendLine(sekme + " [ara=" + ara.Text + " kat=" + KatEtiket() + " surum=" + surum + "]: kart=" + l.Count + " kapak=" + Cocuklar<Border>(kartlar).Count(x => x.Height == 140 && x.Background is ImageBrush) + " ileri=" + ileri.IsEnabled + " " + sayfaYazi.Text + " | " + string.Join(", ", l.Take(3).Select(x => Path.GetFileName((string)x.Tag))) + (l.Count == 0 ? string.Join(" ", Cocuklar<TextBlock>(kartlar).Select(x => x.Text)) : "")); }
                else if (k == "indir") { var b = Dugmeler(kartlar).ElementAt(int.Parse(v)); var y = (string)b.Tag; var once = DateTime.Now; b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); await Task.Delay(300); while (inenler.Count > 0) await Task.Delay(200); await Task.Delay(300); g.AppendLine("indir " + Path.GetFileName(y) + " boyut=" + (File.Exists(y) ? new FileInfo(y).Length : 0) + " sure=" + (DateTime.Now - once).TotalSeconds.ToString("0.0") + " uygulandi=" + (Ayar.Oku().video == y) + " dugme=" + b.Content + " mesaj=" + durum.Text); }
            }
            catch (Exception e) { g.AppendLine("HATA " + sat + ": " + e.Message); } File.WriteAllText(dosya + ".sonuc", g.ToString(), new UTF8Encoding(true));
        }
        Close();
    }
}