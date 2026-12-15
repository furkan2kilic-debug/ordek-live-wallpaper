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
            GaleriPencere.Denemede = test != null; var p = new GaleriPencere(); if (test != null && test.StartsWith("magaza:")) { p.ShowActivated = p.ShowInTaskbar = false; p.WindowStartupLocation = WindowStartupLocation.Manual; p.Left = -6000; p.Loaded += delegate { p.MagazaDene(test.Substring(7)); }; } else if (test != null) p.Loaded += delegate { p.Dene(test); };
            new Application().Run(p);
        }
    }
}

partial class GaleriPencere : Window
{
    const int Sayfa = 24;
    static readonly Dictionary<string, string> Kat = new Dictionary<string, string> {
        {"Abstract",L.T("Soyut")},{"Ambience","Ambiyans"},{"Animals",L.T("Hayvanlar")},{"Animation","Animasyon"},{"Anime","Anime"},{"Architecture and Buildings","Mimari"},{"Artworks","Sanat"},{"Black and White","Siyah Beyaz"},{"Brands","Markalar"},{"Cartoon and Comics","Çizgi Film ve Çizgi Roman"},{"Cities and Places",L.T("Şehirler")},{"Colorful","Renkli"},{"Cute","Sevimli"},{"Dynamic","Dinamik"},{"Enchanted Forests","Büyülü Ormanlar"},{"Fantasy",L.T("Fantastik")},{"Fashion","Moda"},{"Film and TV",L.T("Film ve Dizi")},{"Food and Drinks","Yiyecek ve İçecek"},{"Galaxy","Galaksi"},{"Game",L.T("Oyun")},{"Geometric Patterns","Geometrik Desenler"},{"Halloween","Cadılar Bayramı"},{"Holidays","Bayram ve Tatil"},{"Horror","Korku"},{"Kids and Cartoon","Çocuk"},{"Landscape","Manzara"},{"Lifestyle",L.T("Yaşam")},{"Love","Aşk"},{"Medieval","Orta Çağ"},{"Minimalist","Sade"},{"Music",L.T("Müzik")},{"Nature","Doğa"},{"Persons","İnsanlar"},{"Pixel Art",L.T("Piksel Sanatı")},{"Retro","Retro"},{"Science","Bilim"},{"Science Fiction",L.T("Bilim Kurgu")},{"Seasons","Mevsimler"},{"Sky","Gökyüzü"},{"Software","Yazılım"},{"Space",L.T("Uzay")},{"Sports",L.T("Spor")},{"Superheroes",L.T("Süper Kahramanlar")},{"System",L.T("Sistem")},{"Tavern","Taverna"},{"Technology","Teknoloji"},{"Temple","Tapınak"},{"Time","Zaman"},{"Underwater and Marine","Su Altı ve Deniz"},{"Vehicles",L.T("Araçlar")},{"War","Savaş"} };
    // Basliklar Ingilizce; Turkce arama yapilabilsin diye
    static readonly Dictionary<string, string> Sozluk = new Dictionary<string, string> {
        {"araba","car"},{"kedi","cat"},{"köpek","dog"},{"kurt","wolf"},{"aslan","lion"},{"kaplan","tiger"},{"ejderha","dragon"},{"kuş","bird"},{"balık","fish"},{"kar","snow"},{"kış","winter"},{"yaz","summer"},{"sonbahar","autumn"},{"bahar","spring"},{"yağmur","rain"},{"deniz","sea"},{"okyanus","ocean"},{"göl","lake"},{"nehir","river"},{"şelale","waterfall"},{"orman","forest"},{"dağ","mountain"},{"gece","night"},{"ay","moon"},{"güneş","sun"},{"gün batımı","sunset"},{"yıldız","star"},{"gökyüzü","sky"},{"uzay","space"},{"galaksi","galaxy"},{"gezegen","planet"},{"astronot","astronaut"},{"şehir","city"},{"sokak","street"},{"tren","train"},{"uçak","jet"},{"gemi","ship"},{"motor","motorcycle"},{"çiçek","flower"},{"ağaç","tree"},{"ateş","fire"},{"savaşçı","warrior"},{"samuray","samurai"},{"şövalye","knight"},{"robot","robot"},{"örümcek adam","spider"},{"demir adam","iron man"},{"kız","girl"},{"erkek","boy"},{"oda","room"},{"kahve","coffee"},{"saat","clock"},{"müzik","music"},{"plaj","beach"},{"ada","island"},{"bulut","cloud"},{"fırtına","storm"},{"şimşek","lightning"} };

    List<Duvar> tumu = GaleriVeri.Oku(); Ayar ayar = Ayar.Oku(); int sayfa; string sekme = "galeri"; int surum;
    readonly WrapPanel kartlar = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(12, 4, 12, 12) }; ScrollViewer kaydir; ComboBox kategori; TextBox ara; TextBlock sayfaYazi, durum; Button geri, ileri, bG, bI, bA, yenile; StackPanel sayfalar; Panel suzgec;
    readonly SemaphoreSlim resimKapi = new SemaphoreSlim(6); readonly Dictionary<string, CancellationTokenSource> inenler = new Dictionary<string, CancellationTokenSource>(); readonly Dictionary<string, double> yuzdeler = new Dictionary<string, double>(); string sonSecim;

    static Brush B(string c) { var b = (Brush)new BrushConverter().ConvertFromString(c); b.Freeze(); return b; }
    static readonly Brush Zemin = B("#0F1420"), Kutu = B("#1A2233"), Vurgu = B("#7C5CFF"), Soluk = B("#9AA7BD"), Yesil = B("#22A06B");
    static TextBlock T(string s, double b, Brush r) { return new TextBlock { Text = s, FontSize = b, Foreground = r, VerticalAlignment = VerticalAlignment.Center }; }
    static Button D(string s, Brush zemin, Action a)
    {
        var f = new FrameworkElementFactory(typeof(Border)); f.SetValue(Border.CornerRadiusProperty, new CornerRadius(8)); f.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty)); f.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var p = new FrameworkElementFactory(typeof(ContentPresenter)); p.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center); p.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center); f.AppendChild(p);
        var b = new Button { Content = s, Background = zemin, Foreground = Brushes.White, FontSize = 13, Padding = new Thickness(14, 7, 14, 8), Margin = new Thickness(0, 0, 8, 0), Cursor = Cursors.Hand, Template = new ControlTemplate(typeof(Button)) { VisualTree = f } };
        b.MouseEnter += delegate { b.Opacity = .82; }; b.MouseLeave += delegate { b.Opacity = b.IsEnabled ? 1 : .4; }; b.IsEnabledChanged += delegate { b.Opacity = b.IsEnabled ? 1 : .4; }; b.Click += delegate { a(); }; return b;
    }

    public GaleriPencere()
    {
        Title = "Ördek Live Wallpaper"; Width = 1120; Height = 740; MinWidth = 620; MinHeight = 420; WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = Zemin; FontFamily = new FontFamily("Segoe UI");
        Icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(Oynatici.Simge(32).Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
        var ana = new DockPanel(); Content = ana;
        var ust = new WrapPanel { Margin = new Thickness(20, 16, 12, 8) }; DockPanel.SetDock(ust, Dock.Top); ana.Children.Add(ust);
        bG = D(L.T("Galeri"), Vurgu, delegate { Sekme("galeri"); }); bI = D(L.T("İndirilenler"), Kutu, delegate { Sekme("inen"); }); bA = D(L.T("Ayarlar"), Kutu, delegate { Sekme("ayarlar"); }); ust.Children.Add(bG); ust.Children.Add(bI); ust.Children.Add(bA);
        ust.Children.Add(D(L.T("Bilgisayardan ekle…"), Kutu, KendiVideo)); ust.Children.Add(D(L.T("Duvar kağıdını kapat"), Kutu, delegate { Kaydet(a => { a.acik = false; }); Yaz(L.T("Hareketli duvar kağıdı kapatıldı. Yeniden açmak için bir duvar kağıdı seç.")); Goster(); }));

        var sz = new WrapPanel { Margin = new Thickness(20, 0, 12, 10) }; DockPanel.SetDock(sz, Dock.Top); ana.Children.Add(sz); suzgec = sz;
        kategori = new ComboBox { Width = 210, Height = 30, Margin = new Thickness(0, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center }; Kategoriler(); kategori.SelectionChanged += delegate { sayfa = 0; Goster(); }; sz.Children.Add(kategori);
        ara = new TextBox { Width = 240, Height = 30, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(6, 0, 6, 0), Margin = new Thickness(0, 0, 8, 0), ToolTip = L.T("Ara (örnek: araba, kedi, uzay)") };
        // yazmayi bitirince ara (siteler her harfte istenmesin); Normal oncelik: kapaklar yuklenirken de sirasi gelsin
        var bekle = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(700) }; bekle.Tick += delegate { bekle.Stop(); sayfa = 0; Goster(); }; ara.TextChanged += delegate { bekle.Stop(); bekle.Start(); };
        var araYazi = T(L.T("Ara:"), 13, Soluk); araYazi.Margin = new Thickness(6, 0, 6, 0); sz.Children.Add(araYazi); sz.Children.Add(ara);
        yenile = D(L.T("Galeriyi yenile"), Kutu, delegate { var t = Yenile(); }); sz.Children.Add(yenile);
        var yet = new CheckBox { Content = L.T("Yetişkin içeriği göster"), IsChecked = ayar.yetiskin, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        yet.Click += delegate
        {
            if (yet.IsChecked == true && MessageBox.Show(L.T("Yetişkinlere yönelik duvar kağıtları da gösterilecek. 18 yaşından büyük müsün?"), "Ördek Live Wallpaper", MessageBoxButton.YesNo) != MessageBoxResult.Yes) { yet.IsChecked = false; return; }
            bool ac = yet.IsChecked == true; Kaydet(a => { a.yetiskin = ac; }); sayfa = 0; Kategoriler(); Goster();
        };
        sz.Children.Add(yet);

        var alt = new DockPanel { Margin = new Thickness(20, 8, 12, 12) }; DockPanel.SetDock(alt, Dock.Bottom); ana.Children.Add(alt);
        var sag = new StackPanel { Orientation = Orientation.Horizontal }; sayfalar = sag; DockPanel.SetDock(sag, Dock.Right); alt.Children.Add(sag);
        geri = D(L.T("‹ Önceki"), Kutu, delegate { sayfa--; Goster(); }); ileri = D(L.T("Sonraki ›"), Kutu, delegate { sayfa++; Goster(); }); sayfaYazi = T("", 13, Soluk); sayfaYazi.Margin = new Thickness(4, 0, 12, 0); sag.Children.Add(geri); sag.Children.Add(sayfaYazi); sag.Children.Add(ileri);
        // Kaynak belirtmek Pixabay ve Sucrose kosuludur; sekmelerde ve kartlarda ad gecmez, yalnizca burada kucuk yazilir
        var kaynak = T(L.T("Kaynaklar ⓘ"), 11.5, Soluk); kaynak.Margin = new Thickness(0, 0, 16, 0); kaynak.ToolTip = L.T("Videolar: Sucrose Store (github.com/Taiizor/Store), MoeWalls, MotionBGs ve Pixabay (pixabay.com)"); DockPanel.SetDock(kaynak, Dock.Left); alt.Children.Add(kaynak);
        durum = T("", 12.5, Brushes.White); durum.TextTrimming = TextTrimming.CharacterEllipsis; alt.Children.Add(durum);
        kaydir = new ScrollViewer { Content = kartlar, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; ana.Children.Add(kaydir);
        Closing += delegate(object s, System.ComponentModel.CancelEventArgs e) { if (inenler.Count > 0 && MessageBox.Show(L.T("İndirme sürüyor. Pencereyi kapatırsan iptal olur. Kapatılsın mı?"), "Ördek Live Wallpaper", MessageBoxButton.YesNo) != MessageBoxResult.Yes) e.Cancel = true; else foreach (var c in inenler.Values.ToList()) c.Cancel(); };
        Loaded += delegate { Goster(); if (tumu.Count == 0) { var t = Yenile(); } OynaticiBaslat(); };
        Activated += delegate { ayar = Ayar.Oku(); if (sekme != "ayarlar") Isaretle(); }; // slayt gosterisi ya da tepsi degistirmis olabilir
    }
    void Yaz(string s) { durum.Text = s; }
    static string Tr(string k) { string t; return !L.Ingilizce && Kat.TryGetValue(k, out t) ? t : k; } // kategori anahtarlari zaten Ingilizce
    void Kategoriler()
    {
        // Tum kaynaklarin ortak kategorileri, ardindan yalnizca yerel listede olanlar
        var secili = kategori.SelectedItem as ComboBoxItem; var eski = secili == null ? "" : (string)secili.Tag; kategori.Items.Clear(); var v = tumu.Where(d => d.v != null && (ayar.yetiskin || !d.a)).ToList(); var tr = StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), true);
        kategori.Items.Add(new ComboBoxItem { Content = L.T("Tüm kategoriler"), Tag = "" });
        kategori.Items.Add(new ComboBoxItem { Content = L.T("İnteraktif web"), Tag = "#web" });
        var ortak = new HashSet<string>(Birlesik.SelectMany(b => b[1].Split(',')));
        var liste = Birlesik.Select((b, i) => new ComboBoxItem { Content = b[0], Tag = "b:" + i }).Concat(v.Select(d => d.k).Where(k => k != null && !ortak.Contains(k)).Distinct().Select(k => new ComboBoxItem { Content = Tr(k), Tag = "s:" + k }));
        foreach (var i in liste.OrderBy(i => (string)i.Content, tr)) kategori.Items.Add(i);
        kategori.SelectedItem = kategori.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == eski) ?? kategori.Items[0];
    }
    void Sekme(string s) { sekme = s; sayfa = 0; bG.Background = s == "galeri" ? Vurgu : Kutu; bI.Background = s == "inen" ? Vurgu : Kutu; bA.Background = s == "ayarlar" ? Vurgu : Kutu; suzgec.Visibility = s == "galeri" ? Visibility.Visible : Visibility.Collapsed; sayfalar.Visibility = s == "ayarlar" ? Visibility.Collapsed : Visibility.Visible; Yaz(""); if (s == "ayarlar") { ayar = Ayar.Oku(); kaydir.Content = AyarSayfasi(); kaydir.ScrollToTop(); } else { kaydir.Content = kartlar; Goster(); } }

    List<Duvar> Suz()
    {
        if (sekme == "inen")
        {
            var bilinen = new Dictionary<string, Duvar>(StringComparer.OrdinalIgnoreCase); foreach (var d in tumu.Where(d => d.v != null)) bilinen[GaleriVeri.VideoYolu(d)] = d;
            return Ayar.Indirilenler().Select(f => { Duvar d; return bilinen.TryGetValue(f, out d) ? d : new Duvar { t = Path.GetFileNameWithoutExtension(f), n = f }; }).ToList();
        }
        var k = KatEtiket(); var tr = new System.Globalization.CultureInfo("tr-TR"); var q = ara.Text.Trim().ToLower(tr); string en; if (!Sozluk.TryGetValue(q, out en)) en = null;
        return tumu.Where(d => d.v != null && (ayar.yetiskin || !d.a) && YerelUyar(k, d) && (q == "" || Bul(d.t, q, false) || Bul(d.n, q, false) || (en != null && Bul(d.t, en, en.Length < 5)) || Tr(d.k).ToLower(tr).Contains(q))).ToList();
    }
    static bool Bul(string s, string q, bool tamKelime) { if (s == null) return false; return tamKelime ? s.Split(' ', '-', ',').Any(x => x.Equals(q, StringComparison.OrdinalIgnoreCase) || x.Equals(q + "s", StringComparison.OrdinalIgnoreCase)) : s.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0; }
    static string Yol(Duvar d) { return d.k == null && d.m == null ? d.n : GaleriVeri.VideoYolu(d); }

    void Goster()
    {
        if (durum == null || kaydir == null && kartlar == null) return; if (sekme == "galeri") { var bg = BirlesikGoster(); return; }
        surum++; var l = Suz(); int son = Math.Max(0, (l.Count - 1) / Sayfa); sayfa = Math.Max(0, Math.Min(sayfa, son)); kartlar.Children.Clear();
        foreach (var d in l.Skip(sayfa * Sayfa).Take(Sayfa)) kartlar.Children.Add(Kart(d));
        if (l.Count == 0) kartlar.Children.Add(T(sekme == "inen" ? L.T("Henüz indirilmiş duvar kağıdı yok.") : tumu.Count == 0 ? L.T("Galeri yükleniyor…") : L.T("Sonuç bulunamadı."), 15, Soluk));
        sayfaYazi.Text = (sayfa + 1) + " / " + (son + 1); geri.IsEnabled = sayfa > 0; ileri.IsEnabled = sayfa < son; if (kaydir != null) kaydir.ScrollToTop();
    }

    UIElement Kart(Duvar d)
    {
        var yol = Yol(d); var sp = new StackPanel { Width = 248 }; var resim = new Border { Height = 140, CornerRadius = new CornerRadius(10, 10, 0, 0), Background = B("#242E44") }; sp.Children.Add(resim);
        var mag = d.m ?? (d.k == null ? MagazaVeri.Adlar.FirstOrDefault(x => d.t.StartsWith(x + " - ")) : null); var ad = T(d.m == null && mag != null ? d.t.Substring(mag.Length + 3) : d.t, 13.5, Brushes.White); ad.FontWeight = FontWeights.SemiBold; ad.TextTrimming = TextTrimming.CharacterEllipsis; ad.Margin = new Thickness(12, 9, 12, 0); ad.ToolTip = d.t; sp.Children.Add(ad);
        var yazar = d.y; if (yazar != null && (yazar.IndexOf("Sucrose", StringComparison.OrdinalIgnoreCase) >= 0 || MagazaVeri.Adlar.Any(x => yazar.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0))) yazar = null; // kaynak adi kartta gorunmesin
        var alt = T(mag != null ? "Video" + (string.IsNullOrEmpty(yazar) ? "" : " · " + yazar) : d.k == null ? L.T("Kendi videon") : (Ayar.Sayfa(d.v) ? "Web · " : "") + Tr(d.k) + (string.IsNullOrEmpty(yazar) ? "" : " · " + yazar), 11.5, Soluk); alt.TextTrimming = TextTrimming.CharacterEllipsis; alt.Margin = new Thickness(12, 2, 12, 8); sp.Children.Add(alt);
        Button b = null; b = D("", Vurgu, delegate { var t = Sec(d, b); }); b.Margin = new Thickness(12, 0, 12, 12); Durumla(d, b);
        if (sekme == "inen")
        {
            var iki = new DockPanel { Margin = new Thickness(12, 0, 12, 12) }; b.Margin = new Thickness(0); var sil = D(L.T("Sil"), Kutu, delegate { Sil(d); }); sil.Background = B("#3A2430"); sil.Margin = new Thickness(8, 0, 0, 0); DockPanel.SetDock(sil, Dock.Right); iki.Children.Add(sil); iki.Children.Add(b); sp.Children.Add(iki);
        }
        else sp.Children.Add(b);
        if (d.k != null || d.m != null) { var t = Kapak(d, resim, surum); } else { var t2 = YerelKapak(yol, resim, surum); resim.Child = new TextBlock { Text = "▶", FontSize = 34, Foreground = Soluk, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; }
        return new Border { Child = sp, Background = Kutu, CornerRadius = new CornerRadius(10), Margin = new Thickness(8) };
    }
    void Durumla(Duvar d, Button b)
    {
        var yol = Yol(d); b.Tag = yol; double y;
        if (yuzdeler.TryGetValue(yol, out y)) { b.Content = L.T("İndiriliyor") + " " + L.Yuzde((int)y) + " " + L.T("(iptal)"); b.Background = Kutu; }
        else if (ayar.Kullaniliyor(yol)) { b.Content = L.T("Kullanılıyor ✓"); b.Background = Yesil; }
        else { b.Content = File.Exists(yol) ? L.T("Kullan") : L.T("İndir ve kullan"); b.Background = Vurgu; }
    }
    static IEnumerable<Button> Dugmeler(DependencyObject o) { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); var b = c as Button; if (b != null && b.Tag is string) yield return b; foreach (var x in Dugmeler(c)) yield return x; } }
    void Tazele(Duvar d) { foreach (var b in Dugmeler(kartlar).ToList()) if ((string)b.Tag == Yol(d)) Durumla(d, b); }

    async Task Kapak(Duvar d, Border hedef, int s)
    {
        await resimKapi.WaitAsync();
        try
        {
            if (s != surum) return; var f = GaleriVeri.KapakYolu(d);
            if (!File.Exists(f)) await GaleriVeri.Indir(GaleriVeri.Adres(d, d.c), f, null, new CancellationTokenSource(20000).Token);
            var b = await Task.Run(() => { var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.DecodePixelWidth = 320; i.UriSource = new Uri(f); i.EndInit(); i.Freeze(); return i; });
            hedef.Background = new ImageBrush(b) { Stretch = Stretch.UniformToFill };
        }
        catch (Exception) { if (hedef.Child == null) hedef.Child = new TextBlock { Text = L.T("Resim yüklenemedi"), Foreground = Soluk, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; }
        finally { resimKapi.Release(); }
    }

    async Task Sec(Duvar d, Button b)
    {
        var yol = Yol(d); CancellationTokenSource c;
        if (inenler.TryGetValue(yol, out c)) { c.Cancel(); return; }
        if (!File.Exists(yol))
        {
            c = new CancellationTokenSource(); inenler[yol] = c; yuzdeler[yol] = 0; sonSecim = yol; Tazele(d); string hata = null; var son = DateTime.MinValue;
            try
            {
                Action<double, double> ilerle = delegate(double al, double top)
                {
                    if ((DateTime.Now - son).TotalMilliseconds < 200) return; son = DateTime.Now;
                    Dispatcher.BeginInvoke(new Action(delegate { if (!yuzdeler.ContainsKey(yol)) return; yuzdeler[yol] = top > 0 ? al * 100 / top : 0; Tazele(d); Yaz(d.t + L.T(" indiriliyor: ") + (al / 1048576).ToString("0") + (top > 0 ? " / " + (top / 1048576).ToString("0") : "") + " MB"); }));
                };
                if (d.m != null) { Directory.CreateDirectory(Ayar.VideoKlasoru); await MagazaVeri.Indir(d, yol, ilerle, c.Token); } else if (Ayar.Sayfa(d.v)) await GaleriVeri.IndirWeb(d, ilerle, c.Token); else await GaleriVeri.Indir(GaleriVeri.Adres(d, d.v), yol, ilerle, c.Token);
            }
            catch (OperationCanceledException) { hata = L.T("İndirme iptal edildi."); }
            catch (Exception e) { hata = L.T("İndirilemedi: ") + e.Message; }
            inenler.Remove(yol); yuzdeler.Remove(yol); if (hata != null) { Yaz(hata); Tazele(d); return; }
            if (sonSecim != yol) { Yaz(d.t + L.T(" indirildi.")); Tazele(d); return; } // bu arada baska bir sey secildi
        }
        Uygula(yol, d.t);
    }
    void Uygula(string yol, string ad)
    {
        sonSecim = yol; var ana = System.Windows.Forms.Screen.PrimaryScreen.DeviceName;
        Kaydet(a => { a.acik = true; if (a.ekranModu == "ayri") { a.ekranVideolari[System.Windows.Forms.Screen.AllScreens.Any(e => e.DeviceName == a.ekran) ? a.ekran : ana] = yol; if (string.IsNullOrEmpty(a.video)) a.video = yol; } else a.video = yol; });
        OynaticiBaslat(); Yaz(L.T("Duvar kağıdı ayarlandı: ") + ad); Isaretle();
    }
    void Isaretle() { foreach (var b in Dugmeler(kartlar).ToList()) { var y = (string)b.Tag; if (yuzdeler.ContainsKey(y)) continue; bool bu = ayar.Kullaniliyor(y); b.Content = bu ? L.T("Kullanılıyor ✓") : File.Exists(y) ? L.T("Kullan") : L.T("İndir ve kullan"); b.Background = bu ? Yesil : Vurgu; } }
    void Kaydet(Action<Ayar> f) { try { ayar = Ayar.Degistir(f); } catch (Exception e) { Yaz(L.T("Ayar kaydedilemedi: ") + e.Message); } }
    public static bool Denemede; // deneme calismasi gercek oynaticiyi baslatmaz
    // Dil degisince: oynatici kapatilir, galeri 2 sn sonra yeniden acilir (oynaticiyi o baslatir; ayni anda iki galeri olamaz)
    void YenidenBaslat()
    {
        if (Denemede) return; var exe = Process.GetCurrentProcess().MainModule.FileName; int ben = Process.GetCurrentProcess().Id;
        foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe))) if (p.Id != ben) try { p.Kill(); p.WaitForExit(3000); } catch (Exception) { }
        Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -WindowStyle Hidden -Command \"Start-Sleep 2; Start-Process -FilePath '" + exe.Replace("'", "''") + "'\"") { UseShellExecute = false, CreateNoWindow = true });
        Close();
    }
    static void OynaticiBaslat() { if (Denemede) return; Process.Start(Process.GetCurrentProcess().MainModule.FileName, "--gizli"); } // zaten aciksa ikincisi kendini kapatir
    void KendiVideo()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = L.T("Duvar kağıdı olacak videoyu veya resmi seç"), Filter = L.T("Video ve resim|*.mp4;*.webm;*.m4v;*.mov;*.wmv;*.gif;*.jpg;*.jpeg;*.png;*.bmp|Web sayfası|*.html;*.htm") };
        if (d.ShowDialog(this) != true) return;
        if (Ayar.Sayfa(d.FileName) && MessageBox.Show(L.T("Bu sayfanın kodu çalışacak ve bulunduğu klasördeki dosyaları okuyabilecek. Yalnızca güvendiğin bir sayfaysa devam et. Devam edilsin mi?"), "Ördek Live Wallpaper", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        Uygula(d.FileName, Path.GetFileNameWithoutExtension(d.FileName));
    }
    void Sil(Duvar d)
    {
        var yol = Yol(d); ayar = Ayar.Oku(); if (ayar.Kullaniliyor(yol)) { Yaz(L.T("Bu duvar kağıdı kullanılıyor. Önce başka birini seç.")); return; }
        if (MessageBox.Show(L.Ingilizce ? "Move “" + d.t + "” to the Recycle Bin?" : "“" + d.t + "” Geri Dönüşüm Kutusu'na taşınsın mı?", "Ördek Live Wallpaper", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        try { if (yol.StartsWith(Ayar.WebKlasoru + "\\", StringComparison.OrdinalIgnoreCase)) Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(Path.GetDirectoryName(yol), Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin); else Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(yol, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin); Goster(); } catch (Exception e) { Yaz(L.T("Silinemedi: ") + e.Message); }
    }
    async Task Yenile()
    {
        yenile.IsEnabled = false; Yaz(L.T("Galeri denetleniyor…")); string h = null; int yeni = 0;
        try { yeni = await GaleriVeri.Yenile(delegate(int a, int b) { if (a % 20 == 0) Dispatcher.BeginInvoke(new Action(delegate { Yaz(L.T("Galeri yenileniyor… ") + a + " / " + Math.Max(a, b)); })); }); } catch (Exception e) { h = e.Message; }
        if (h == null) { tumu = GaleriVeri.Oku(); Kategoriler(); Goster(); Yaz(yeni > 0 ? yeni + L.T(" yeni duvar kağıdı eklendi.") : L.T("Galeri güncel.")); } else Yaz(L.T("Galeri yenilenemedi: ") + h);
        yenile.IsEnabled = true;
    }
    // ---------- deneme ----------
    void Cek(string f) { var g = (FrameworkElement)Content; var r = new RenderTargetBitmap((int)g.ActualWidth, (int)g.ActualHeight, 96, 96, PixelFormats.Pbgra32); var v = new DrawingVisual(); using (var c = v.RenderOpen()) { var k = new Rect(0, 0, g.ActualWidth, g.ActualHeight); c.DrawRectangle(Zemin, null, k); c.DrawRectangle(new VisualBrush(g), null, k); } r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var s = File.Create(f)) e.Save(s); }
    static IEnumerable<T> Cocuklar<T>(DependencyObject o) where T : DependencyObject { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); if (c is T) yield return (T)c; foreach (var x in Cocuklar<T>(c)) yield return x; } }
    public async void Dene(string on)
    {
        await Task.Delay(9000); Cek(on + "1.png"); var s = new StringBuilder("toplam=" + tumu.Count(d => d.v != null) + " kategori=" + (kategori.Items.Count - 1));
        foreach (var q in new[] { "araba", "kedi", "uzay", "asdfgh" }) { ara.Text = q; s.Append(" | " + q + "=" + Suz().Count); }
        ara.Text = "uzay"; await Task.Delay(7000); Cek(on + "2.png"); Sekme("inen"); await Task.Delay(1500); Cek(on + "3.png"); Sekme("ayarlar"); await Task.Delay(1500); Cek(on + "4.png"); kaydir.ScrollToEnd(); await Task.Delay(500); Cek(on + "5.png");
        // gercek indirme: en kucuk video ve bir web duvar kagidi, dugmeye basilmis gibi
        Sekme("galeri"); foreach (var ad in new[] { "High Sky-1", "Flip Clock-1" })
        {
            var d = tumu.First(x => x.n == ad && x.v != null); var once = DateTime.Now; await Sec(d, null); var y = Yol(d); await Task.Delay(6000);
            s.Append("\r\nindir " + ad + ": var=" + File.Exists(y) + " boyut=" + (File.Exists(y) ? new FileInfo(y).Length : 0) + " uygulandi=" + (Ayar.Oku().video == y) + " sure=" + (DateTime.Now - once).TotalSeconds.ToString("0.0") + " mesaj=" + durum.Text);
        }
        // ayarlar: her dugmeye ve anahtara basilir, dosyadaki degisiklik okunur; anahtarlar ikinci basista eski haline doner
        Sekme("ayarlar"); await Task.Delay(800); int anahtar = 0, calisan = 0; var json = new JavaScriptSerializer(); Func<string> oku = () => json.Serialize(Ayar.Oku()) + Ayar.Baslangic;
        foreach (var an in Cocuklar<Border>((DependencyObject)kaydir.Content).Where(x => x.Width == 46 && x.Child is System.Windows.Shapes.Ellipse).ToList())
        {
            anahtar++; var o1 = oku(); Action bas = () => an.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent }); bas(); var o2 = oku(); bas(); if (o1 != o2 && oku() == o1) calisan++;
        }
        s.Append("\r\nanahtar: " + calisan + "/" + anahtar); var gorulen = new List<string>();
        foreach (var b in Cocuklar<Button>((DependencyObject)kaydir.Content).Where(x => (string)x.Content != L.T("Klasörü aç") && (string)x.Content != L.T("Önbelleği temizle")).ToList()) { b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); var z = Ayar.Oku(); gorulen.Add(b.Content + "=" + z.odak + "/" + z.olcek + "/" + z.ekranModu + "/" + z.slaytDk); await Task.Delay(150); }
        s.Append("\r\n" + string.Join("\r\n", gorulen)); var sl = Cocuklar<Slider>((DependencyObject)kaydir.Content).First(); sl.Value = 73; await Task.Delay(700); s.Append("\r\nses duzeyi=" + Ayar.Oku().sesDuzeyi);
        s.Append("\r\nonbellek once=" + Boyut(Kapaklar)); await OnbellekTemizle(new TextBlock()); s.Append(" sonra=" + Boyut(Kapaklar) + " | " + durum.Text);
        await Yenile(); s.Append("\r\nyenile: " + durum.Text); Sekme("inen"); await Task.Delay(1500); Cek(on + "3.png"); File.WriteAllText(on + ".txt", s.ToString()); Close();
    }
}
