param([string]$Sozluk, [string]$Cikti, [string]$AyarDosyasi)
# sozluk.tsv (Turkce<TAB>English) dosyasindan Dil.cs uretir.
$satirlar = [IO.File]::ReadAllLines($Sozluk, [Text.Encoding]::UTF8) | Where-Object { $_ -match "`t" }
# kenar bosluklari Turkce metinle ayni olsun (birlestirilen parcalar icin)
$girdi = foreach ($s in $satirlar) { $p = $s.Split("`t"); if ($p[0].EndsWith(' ') -and -not $p[1].EndsWith(' ')) { $p[1] += ' ' }; if ($p[0].StartsWith(' ') -and -not $p[1].StartsWith(' ')) { $p[1] = ' ' + $p[1] }; '        { "' + $p[0] + '", "' + $p[1] + '" },' }
$kod = @"
// Arayuz dili. Kaynak metinler Turkce yazilir; L.T("...") secilen dil Ingilizceyse karsiligini verir.
// Secim ayar dosyasindaki "dil" alanindadir ("tr" ya da "en"); bossa Windows'un dili kullanilir.
// Bu dosya sozluk.tsv dosyasindan uretilir: yeni metin eklemek icin oraya bir satir ekle.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

static class L
{
    const string AyarDosyasi = "$AyarDosyasi";
    static string dil; static CultureInfo kultur;
    public static string Dil { get { if (dil == null) dil = Oku(); return dil; } }
    public static bool Ingilizce { get { return Dil == "en"; } }
    public static CultureInfo Kultur { get { if (kultur == null) kultur = new CultureInfo(Ingilizce ? "en-US" : "tr-TR"); return kultur; } }
    static string Oku()
    {
        try
        {
            var f = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AyarDosyasi);
            if (File.Exists(f)) { var m = Regex.Match(File.ReadAllText(f, Encoding.UTF8), "\"dil\"\\s*:\\s*\"(tr|en)\""); if (m.Success) return m.Groups[1].Value; }
        }
        catch (Exception) { }
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" ? "tr" : "en";
    }
    public static string Yuzde(int v) { return Ingilizce ? v + "%" : "%" + v; } // Turkcede yuzde isareti one gelir
    public static string T(string s) { string r; return s != null && Ingilizce && En.TryGetValue(s, out r) ? r : s; }

    static readonly Dictionary<string, string> En = new Dictionary<string, string> {
$($girdi -join "`r`n")
    };
}
"@
[IO.File]::WriteAllText($Cikti, $kod, (New-Object Text.UTF8Encoding $true)); "$($satirlar.Count) satir -> $Cikti"
