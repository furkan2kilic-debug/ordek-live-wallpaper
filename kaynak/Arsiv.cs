// Ördek Live Wallpaper - gorsel arsiv: indirilen her duvar kagidinin bir kopyasi masaustundeki "Görsel Arşiv" klasorune konur.
// Oynatici saniyede bir indirme klasorlerine bakar. Duvar'dan silinen arsivde kalir; arsivden silinen geri kopyalanmaz.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

static class Arsiv
{
    public static string Klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Görsel Arşiv");
    static string Liste { get { return Path.Combine(Ayar.Klasor, "arsivlenen.txt"); } }
    static int calisiyor; static string sonIz; static DateTime yeniden = DateTime.MinValue;

    static string Iz() { return string.Join("|", new[] { Ayar.VideoKlasoru, Ayar.WebKlasoru }.Select(k => Directory.Exists(k) ? Directory.GetLastWriteTimeUtc(k).Ticks.ToString() : "-")) + Directory.Exists(Klasor); }
    // Degisiklik yoksa hicbir sey yapmaz; kopyalama arka planda surer, duvar kagidini durdurmaz
    public static void Bak(Action<string> kayit)
    {
        var iz = Iz(); if (iz == sonIz && DateTime.Now < yeniden) return; if (Interlocked.Exchange(ref calisiyor, 1) == 1) return; sonIz = iz; yeniden = DateTime.MaxValue;
        ThreadPool.QueueUserWorkItem(delegate { try { if (!Calis(kayit)) yeniden = DateTime.Now.AddSeconds(30); } catch (Exception e) { yeniden = DateTime.Now.AddSeconds(60); kayit("arsiv: " + e.Message); } finally { calisiyor = 0; } });
    }
    public static int Simdi() { var s = new StringBuilder(); bool t = Calis(x => s.AppendLine(x)); File.WriteAllText(Path.Combine(Ayar.Klasor, "arsiv-deneme.txt"), s.ToString(), new UTF8Encoding(true)); return t ? 0 : 1; }
    static bool Calis(Action<string> kayit)
    {
        bool tamam = true; bool yeni = !Directory.Exists(Klasor); Directory.CreateDirectory(Klasor); var eski = new HashSet<string>(StringComparer.OrdinalIgnoreCase); if (!yeni && File.Exists(Liste)) foreach (var s in File.ReadAllLines(Liste, Encoding.UTF8)) eski.Add(s); else if (yeni && File.Exists(Liste)) File.Delete(Liste);
        foreach (var f in Ayar.Indirilenler())
        {
            bool web = f.StartsWith(Ayar.WebKlasoru + "\\", StringComparison.OrdinalIgnoreCase); var kaynak = web ? Path.Combine(Ayar.WebKlasoru, f.Substring(Ayar.WebKlasoru.Length + 1).Split('\\')[0]) : f; var ad = Path.GetFileName(kaynak); var anahtar = ad + "*" + (web ? Directory.GetLastWriteTimeUtc(kaynak).Ticks : new FileInfo(f).Length); if (eski.Contains(anahtar)) continue;
            var hedef = Path.Combine(Klasor, ad); var gecici = hedef + ".kopyalaniyor";
            try
            {
                if (web) { if (Directory.Exists(gecici)) Directory.Delete(gecici, true); KlasorKopyala(kaynak, gecici); if (Directory.Exists(hedef)) Directory.Delete(hedef, true); Directory.Move(gecici, hedef); }
                else if (!File.Exists(hedef) || new FileInfo(hedef).Length != new FileInfo(f).Length) { File.Copy(f, gecici, true); if (File.Exists(hedef)) File.Delete(hedef); File.Move(gecici, hedef); }
                File.AppendAllText(Liste, anahtar + "\r\n", new UTF8Encoding(false)); kayit("arsivlendi: " + ad);
            }
            catch (Exception e) { tamam = false; kayit("arsivlenemedi: " + ad + ": " + e.Message); try { if (File.Exists(gecici)) File.Delete(gecici); } catch (IOException) { } }
        }
        return tamam;
    }
    static void KlasorKopyala(string a, string b) { Directory.CreateDirectory(b); foreach (var f in Directory.GetFiles(a)) File.Copy(f, Path.Combine(b, Path.GetFileName(f)), true); foreach (var d in Directory.GetDirectories(a)) KlasorKopyala(d, Path.Combine(b, Path.GetFileName(d))); }
}