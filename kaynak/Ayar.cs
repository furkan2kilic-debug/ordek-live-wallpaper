// Ördek Live Wallpaper - ayarlar: ayar.json dosyasinda durur, galeri ve oynatici ayni dosyayi kullanir.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

public class Ayar
{
    public string video { get; set; }
    public bool acik { get; set; }
    public bool yetiskin { get; set; }
    // performans
    public bool tamEkranDur { get; set; }
    public string odak { get; set; }          // oynat | kapla | odak | fps
    public bool pildeDur { get; set; }
    // gorunum ve oynatma
    public bool ses { get; set; }
    public int sesDuzeyi { get; set; }
    public bool tamEkranKis { get; set; }
    public string olcek { get; set; }         // doldur | sigdir | esnet | ortala
    public string ekranModu { get; set; }     // tek | ayri | yay
    public string ekran { get; set; }         // secili monitor (bos: ana monitor)
    public Dictionary<string, string> ekranVideolari { get; set; }
    public bool slayt { get; set; }
    public int slaytDk { get; set; }
    public bool slaytKarisik { get; set; }
    public string dil { get; set; }           // arayuz dili: "" Windows'un dili, "tr" ya da "en" (Dil.cs)
    public string pixabay { get; set; }       // kullanicinin kendi ucretsiz Pixabay anahtari
    public bool arsiv { get; set; }           // indirilenleri masaustundeki Gorsel Arsiv klasorune de kopyala
    public List<string> favoriler { get; set; } // yildizlanan duvar kagitlarinin adresleri

    public Ayar() { acik = true; tamEkranDur = true; odak = "kapla"; pildeDur = true; sesDuzeyi = 50; tamEkranKis = true; olcek = "doldur"; ekranModu = "tek"; slaytDk = 15; arsiv = true; ekranVideolari = new Dictionary<string, string>(); favoriler = new List<string>(); }

    public static string Klasor { get { return AppDomain.CurrentDomain.BaseDirectory; } }
    public static string Yol { get { return Path.Combine(Klasor, "ayar.json"); } }
    static Ayar OkuIc()
    {
        for (int i = 0; i < 8; i++)
        {
            try
            {
                if (!File.Exists(Yol)) return new Ayar();
                var a = new JavaScriptSerializer().Deserialize<Ayar>(File.ReadAllText(Yol, Encoding.UTF8)) ?? new Ayar();
                if (a.ekranVideolari == null) a.ekranVideolari = new Dictionary<string, string>(); if (a.favoriler == null) a.favoriler = new List<string>(); a.sesDuzeyi = Math.Max(0, Math.Min(100, a.sesDuzeyi)); a.slaytDk = Math.Max(1, a.slaytDk); return a;
            }
            catch (IOException) { Thread.Sleep(50); }
            catch (ArgumentException) { break; }
            catch (InvalidOperationException) { break; }
        }
        return new Ayar();
    }
    static T Kilitli<T>(Func<T> f)
    {
        using (var m = new Mutex(false, "OrdekWallpaperAyar"))
        {
            bool al; try { al = m.WaitOne(3000); } catch (AbandonedMutexException) { al = true; }
            try { return f(); } finally { if (al) m.ReleaseMutex(); }
        }
    }
    public static Ayar Oku() { return Kilitli(() => OkuIc()); }
    // Dosyayi yeniden okuyup yalnizca istenen ayari degistirir: iki program birbirinin ayarini ezmez
    public static Ayar Degistir(Action<Ayar> f)
    {
        return Kilitli(() =>
        {
            var a = OkuIc(); f(a); var t = Yol + ".yeni"; File.WriteAllText(t, new JavaScriptSerializer().Serialize(a), new UTF8Encoding(false));
            if (File.Exists(Yol)) File.Replace(t, Yol, null); else File.Move(t, Yol); return a;
        });
    }
    public bool Kullaniliyor(string yol) { return acik && (Ayni(video, yol) || (ekranModu == "ayri" && ekranVideolari.Values.Any(v => Ayni(v, yol)))); }
    static bool Ayni(string a, string b) { return a != null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

    // ---------- dosya turleri ----------
    static bool Tur(string f, params string[] t) { return f != null && t.Contains(Path.GetExtension(f).ToLowerInvariant()); }
    public static bool Resim(string f) { return Tur(f, ".jpg", ".jpeg", ".png", ".bmp"); }
    public static bool Sayfa(string f) { return Tur(f, ".html", ".htm"); }
    public static bool WebMotoru(string f) { return Sayfa(f) || Tur(f, ".webm", ".gif"); }

    // ---------- indirilenler ----------
    public static string VideoKlasoru { get { return Path.Combine(Klasor, "videolar"); } }
    public static string WebKlasoru { get { return Path.Combine(Klasor, "weblar"); } }
    public static List<string> Indirilenler()
    {
        var l = new List<string>();
        if (Directory.Exists(VideoKlasoru)) l.AddRange(new DirectoryInfo(VideoKlasoru).GetFiles().Where(f => Tur(f.Name, ".mp4", ".webm", ".gif", ".m4v", ".mov", ".wmv", ".jpg", ".jpeg", ".png")).OrderByDescending(f => f.LastWriteTime).Select(f => f.FullName));
        if (Directory.Exists(WebKlasoru)) foreach (var d in Directory.GetDirectories(WebKlasoru)) { var a = Path.Combine(d, "_ana.txt"); if (!File.Exists(a)) continue; var y = Path.Combine(d, Path.GetFileName(File.ReadAllText(a).Trim())); if (File.Exists(y)) l.Add(y); }
        return l;
    }

    // ---------- Windows ile baslat ----------
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run", EskiAd = "FurkanDuvar"; // eski surumun baslangic kaydi da taninir ve kaldirilir
    public static bool Baslangic
    {
        get { using (var k = Registry.CurrentUser.OpenSubKey(Run)) return k != null && (k.GetValue("OrdekWallpaper") != null || k.GetValue(EskiAd) != null); }
        set { using (var k = Registry.CurrentUser.CreateSubKey(Run)) { k.DeleteValue(EskiAd, false); if (value) k.SetValue("OrdekWallpaper", "\"" + Path.Combine(Klasor, "OrdekWallpaper.exe") + "\" --gizli"); else k.DeleteValue("OrdekWallpaper", false); } }
    }
}
