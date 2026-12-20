// Ördek Live Wallpaper - "Ayarlar" sekmesi
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

partial class GaleriPencere
{
    static Border Bolum(string baslik, params UIElement[] satirlar)
    {
        var sp = new StackPanel(); var b = T(baslik, 18, Kagit, Serif); b.FontWeight = FontWeights.SemiBold; b.Margin = new Thickness(0, 0, 0, 10); sp.Children.Add(b);
        for (int i = 0; i < satirlar.Length; i++) { if (i > 0) sp.Children.Add(new Border { Height = 1, Background = Kenar }); sp.Children.Add(satirlar[i]); }
        return new Border { Child = sp, Background = Kutu, CornerRadius = new CornerRadius(6), Padding = new Thickness(22, 18, 22, 12), Margin = new Thickness(0, 0, 0, 16), BorderBrush = Kenar, BorderThickness = new Thickness(1) };
    }
    static FrameworkElement Satir(string baslik, string aciklama, FrameworkElement sag, bool altta = false)
    {
        var yazi = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; yazi.Children.Add(T(baslik, 13.5, Kagit));
        if (aciklama != null) { var a = T(aciklama, 11.5, Soluk); a.TextWrapping = TextWrapping.Wrap; a.Margin = new Thickness(0, 2, 16, 0); yazi.Children.Add(a); }
        if (altta) { var s = new StackPanel { Margin = new Thickness(0, 11, 0, 11) }; sag.Margin = new Thickness(0, 9, 0, 0); s.Children.Add(yazi); s.Children.Add(sag); return s; }
        var d = new DockPanel { Margin = new Thickness(0, 11, 0, 11) }; DockPanel.SetDock(sag, Dock.Right); sag.VerticalAlignment = VerticalAlignment.Center; d.Children.Add(sag); d.Children.Add(yazi); return d;
    }
    static FrameworkElement Anahtar(bool acik, Func<bool, bool> degisti)
    {
        var top = new Ellipse { Width = 18, Height = 18, Fill = Brushes.White, Margin = new Thickness(3) }; var b = new Border { Width = 46, Height = 24, CornerRadius = new CornerRadius(12), Child = top, Cursor = Cursors.Hand, Focusable = true };
        Action ciz = delegate { b.Background = acik ? Vurgu : B("#3DFFFFFF"); top.HorizontalAlignment = acik ? HorizontalAlignment.Right : HorizontalAlignment.Left; }; ciz();
        Action cevir = delegate { if (degisti(!acik)) { acik = !acik; ciz(); } }; b.MouseLeftButtonUp += delegate { cevir(); }; b.KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Space) cevir(); }; return b;
    }
    static FrameworkElement Secenek(string[] degerler, string[] adlar, string secili, Action<string> sec)
    {
        var w = new WrapPanel(); var l = new List<Button>();
        for (int i = 0; i < degerler.Length; i++)
        {
            var d = degerler[i]; Button b = null; b = D(adlar[i], d == secili ? Vurgu : B("#26FFFFFF"), delegate { foreach (var x in l) { x.Background = x == b ? Vurgu : B("#26FFFFFF"); x.Foreground = x == b ? Murekkep : Kagit; } sec(d); }); b.Foreground = d == secili ? Murekkep : Kagit; b.FontSize = 12.5; b.Margin = new Thickness(0, 0, 6, 4); l.Add(b); w.Children.Add(b);
        }
        return w;
    }
    Func<bool, bool> Yazar(Action<Ayar, bool> f) { return v => { Kaydet(a => f(a, v)); return true; }; }

    UIElement AyarSayfasi()
    {
        var sp = new StackPanel { MaxWidth = 980, Margin = new Thickness(24, 10, 24, 20) };
        sp.Children.Add(Bolum(L.T("Performans ve pil"),
            Satir(L.T("Tam ekranda duraklat"), L.T("Oyun ya da tam ekran uygulama açılınca durur, 4 saniye sonra bellekten de atılır."), Anahtar(ayar.tamEkranDur, Yazar((a, v) => { a.tamEkranDur = v; }))),
            Satir(L.T("Masaüstü görünmüyorken"), L.T("FPS düşürme yalnızca web duvar kağıtlarında olur; videolar o durumda duraklar."), Secenek(new[] { "oynat", "kapla", "odak", "fps" }, new[] { L.T("Oynatmaya devam et"), L.T("Pencere ekranı kaplayınca duraklat"), L.T("Başka pencere öndeyken duraklat"), L.T("Başka pencere öndeyken FPS'i düşür") }, ayar.odak, d => Kaydet(a => { a.odak = d; })), true),
            Satir(L.T("Pildeyken duraklat"), L.T("Bilgisayar prize takılı değilken durur."), Anahtar(ayar.pildeDur, Yazar((a, v) => { a.pildeDur = v; })))));

        var yuzde = T(ayar.sesDuzeyi + "%", 13, Kagit); yuzde.Width = 44; yuzde.TextAlignment = TextAlignment.Right; var kay = new Slider { Minimum = 0, Maximum = 100, Value = ayar.sesDuzeyi, Width = 260, IsMoveToPointEnabled = true, SmallChange = 1, LargeChange = 10, VerticalAlignment = VerticalAlignment.Center };
        var yaz = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) }; yaz.Tick += delegate { yaz.Stop(); int n = (int)Math.Round(kay.Value); Kaydet(a => { a.sesDuzeyi = n; }); }; kay.ValueChanged += delegate { yuzde.Text = (int)Math.Round(kay.Value) + "%"; yaz.Stop(); yaz.Start(); };
        var sesKutu = new StackPanel { Orientation = Orientation.Horizontal }; sesKutu.Children.Add(kay); sesKutu.Children.Add(yuzde);
        sp.Children.Add(Bolum(L.T("Görünüm"),
            Satir(L.T("Ölçeklendirme"), L.T("Duvar kağıdı ekranla aynı oranda değilse ne olacağını belirler. Web sayfaları hep tüm ekranı kullanır."), Secenek(new[] { "doldur", "sigdir", "esnet", "ortala" }, new[] { L.T("Doldur"), L.T("Sığdır"), L.T("Esnet"), L.T("Ortala") }, ayar.olcek, d => Kaydet(a => { a.olcek = d; })), true),
            Satir(L.T("Duvar kağıdı sesi"), null, Anahtar(ayar.ses, Yazar((a, v) => { a.ses = v; }))),
            Satir(L.T("Ses seviyesi"), null, sesKutu),
            Satir(L.T("Tam ekranda sesi kıs"), L.T("Tam ekran uygulama açıkken ses beşte birine iner (tam ekranda duraklatma kapalıysa)."), Anahtar(ayar.tamEkranKis, Yazar((a, v) => { a.tamEkranKis = v; })))));

        var ek = System.Windows.Forms.Screen.AllScreens; var ana = System.Windows.Forms.Screen.PrimaryScreen.DeviceName; var secili = ek.Any(e => e.DeviceName == ayar.ekran) ? ayar.ekran : ana;
        sp.Children.Add(Bolum(L.T("Monitörler"),
            Satir(L.T("Kullanım"), L.T("“Ayrı ayrı” seçiliyken galeriden seçtiğin duvar kağıdı aşağıdaki monitöre uygulanır."), Secenek(new[] { "tek", "ayri", "yay" }, new[] { L.T("Seçili monitör"), L.T("Tüm monitörlere ayrı ayrı"), L.T("Tüm monitörlere yay") }, ayar.ekranModu, d => Kaydet(a => { a.ekranModu = d; })), true),
            Satir(L.T("Monitör"), ek.Length == 1 ? L.T("Şu an tek monitör bağlı.") : null, Secenek(ek.Select(e => e.DeviceName).ToArray(), ek.Select((e, i) => L.T("Monitör ") + (i + 1) + (e.DeviceName == ana ? " (ana)" : "") + " · " + e.Bounds.Width + "×" + e.Bounds.Height).ToArray(), secili, d => Kaydet(a => { a.ekran = d; })), true)));

        var dk = new[] { "5", "15", "30", "60", "180", "1440" };
        sp.Children.Add(Bolum(L.T("Slayt gösterisi"),
            Satir(L.T("İndirilenler arasında otomatik geç"), L.T("En az iki indirilmiş duvar kağıdı gerekir."), Anahtar(ayar.slayt, Yazar((a, v) => { a.slayt = v; }))),
            Satir(L.T("Geçiş süresi"), null, Secenek(dk, new[] { "5 dk", "15 dk", "30 dk", "1 saat", "3 saat", L.T("1 gün") }, ayar.slaytDk.ToString(), d => Kaydet(a => { a.slaytDk = int.Parse(d); })), true),
            Satir(L.T("Karışık sırayla"), null, Anahtar(ayar.slaytKarisik, Yazar((a, v) => { a.slaytKarisik = v; })))));

        var boyut = T(L.T("Boyut hesaplanıyor…"), 12, Soluk); var yol = new TextBox { Text = Ayar.Klasor.TrimEnd('\\'), IsReadOnly = true, Background = B("#33000000"), Foreground = Kagit, BorderBrush = Kenar, BorderThickness = new Thickness(1), Padding = new Thickness(8, 6, 8, 6), FontSize = 12.5 };
        var dugme = new WrapPanel { Margin = new Thickness(0, 8, 0, 4) }; dugme.Children.Add(D(L.T("Klasörü aç"), B("#26FFFFFF"), delegate { Directory.CreateDirectory(Ayar.VideoKlasoru); Process.Start("explorer.exe", "\"" + Ayar.VideoKlasoru + "\""); })); dugme.Children.Add(D(L.T("Önbelleği temizle"), B("#26FFFFFF"), delegate { var t = OnbellekTemizle(boyut); }));
        var depo = new StackPanel(); depo.Children.Add(yol); depo.Children.Add(dugme); depo.Children.Add(boyut);
        var pk = new PasswordBox { Password = ayar.pixabay ?? "", Width = 240, Height = 30, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(6, 0, 6, 0), Background = B("#33000000"), Foreground = Kagit, BorderBrush = Kenar, BorderThickness = new Thickness(1), CaretBrush = Vurgu }; pk.LostFocus += delegate { var v = pk.Password.Trim(); if (v != (ayar.pixabay ?? "")) Kaydet(a => { a.pixabay = v; }); };
        sp.Children.Add(Bolum(L.T("Galeri"),
            Satir(L.T("Pixabay anahtarı"), L.T("İsteğe bağlı. Girersen galeriye Pixabay videoları da eklenir. Ücretsiz anahtar: pixabay.com/api/docs"), pk)));
        var dilKutu = new StackPanel(); dilKutu.Children.Add(Secenek(new[] { "", "tr", "en" }, new[] { L.T("Otomatik"), "Türkçe", "English" }, ayar.dil ?? "", d => Kaydet(a => { a.dil = d; })));
        var yb = D(L.T("Şimdi yeniden başlat"), B("#26FFFFFF"), YenidenBaslat); yb.HorizontalAlignment = HorizontalAlignment.Left; yb.FontSize = 12.5; yb.Margin = new Thickness(0, 4, 0, 0); dilKutu.Children.Add(yb);
        sp.Children.Add(Bolum(L.T("Dil"), Satir("Dil / Language", L.T("Dil değişikliği program yeniden başlayınca uygulanır."), dilKutu, true)));
        sp.Children.Add(Bolum(L.T("Sistem"),
            Satir(L.T("Windows ile başlat"), L.T("Bilgisayar açılınca pencere göstermeden tepside başlar."), Anahtar(BaslangicOku(), v => { try { Ayar.Baslangic = v; return true; } catch (Exception e) { Yaz(L.T("Değiştirilemedi: ") + e.Message); return false; } })),
            Satir(L.T("Görsel arşiv"), L.T("İndirilen her duvar kağıdını masaüstündeki “Görsel Arşiv” klasörüne de kopyalar. Buradan silsen de arşivde kalır."), Anahtar(ayar.arsiv, Yazar((a, v) => { a.arsiv = v; }))),
            Satir(L.T("İndirme klasörü"), L.T("Videolar “videolar”, web duvar kağıtları “weblar” klasöründe durur. Önbelleği temizlemek bunları silmez."), depo, true)));
        var b2 = BoyutYaz(boyut); return sp;
    }
    static bool BaslangicOku() { try { return Ayar.Baslangic; } catch (Exception) { return false; } }
    static long Boyut(string k) { return Directory.Exists(k) ? new DirectoryInfo(k).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length) : 0; }
    static string Kapaklar { get { return System.IO.Path.Combine(Ayar.Klasor, "kapaklar"); } }
    async Task BoyutYaz(TextBlock t)
    {
        try { var s = await Task.Run(() => new[] { Boyut(Ayar.VideoKlasoru) + Boyut(Ayar.WebKlasoru), Boyut(Kapaklar) }); t.Text = L.T("İndirilenler: ") + (s[0] / 1048576.0).ToString("0.0") + L.T(" MB · Önbellek: ") + (s[1] / 1048576.0).ToString("0.0") + " MB"; } catch (Exception) { t.Text = L.T("Boyut okunamadı."); }
    }
    async Task OnbellekTemizle(TextBlock t)
    {
        int kalan = await Task.Run(() => { int k = 0; if (Directory.Exists(Kapaklar)) foreach (var f in Directory.GetFiles(Kapaklar)) try { File.Delete(f); } catch (IOException) { k++; } return k; });
        Yaz(kalan == 0 ? L.T("Önbellek temizlendi. Kapak resimleri gerektikçe yeniden indirilecek.") : kalan + L.T(" dosya kullanımda olduğu için silinemedi.")); await BoyutYaz(t);
    }
}
