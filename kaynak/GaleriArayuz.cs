using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

partial class GaleriPencere : Window
{
    const int Sayfa = 24;
    static readonly Dictionary<string, string> Kat = new Dictionary<string, string> {
        {"Abstract",L.T("Soyut")},{"Ambience","Ambiyans"},{"Animals",L.T("Hayvanlar")},{"Animation","Animasyon"},{"Anime","Anime"},{"Architecture and Buildings","Mimari"},{"Artworks","Sanat"},{"Black and White","Siyah Beyaz"},{"Brands","Markalar"},{"Cartoon and Comics","Çizgi Film ve Çizgi Roman"},{"Cities and Places",L.T("Şehirler")},{"Colorful","Renkli"},{"Cute","Sevimli"},{"Dynamic","Dinamik"},{"Enchanted Forests","Büyülü Ormanlar"},{"Fantasy",L.T("Fantastik")},{"Fashion","Moda"},{"Film and TV",L.T("Film ve Dizi")},{"Food and Drinks","Yiyecek ve İçecek"},{"Galaxy","Galaksi"},{"Game",L.T("Oyun")},{"Geometric Patterns","Geometrik Desenler"},{"Halloween","Cadılar Bayramı"},{"Holidays","Bayram ve Tatil"},{"Horror","Korku"},{"Kids and Cartoon","Çocuk"},{"Landscape","Manzara"},{"Lifestyle",L.T("Yaşam")},{"Love","Aşk"},{"Medieval","Orta Çağ"},{"Minimalist","Sade"},{"Music",L.T("Müzik")},{"Nature","Doğa"},{"Persons","İnsanlar"},{"Pixel Art",L.T("Piksel Sanatı")},{"Retro","Retro"},{"Science","Bilim"},{"Science Fiction",L.T("Bilim Kurgu")},{"Seasons","Mevsimler"},{"Sky","Gökyüzü"},{"Software","Yazılım"},{"Space",L.T("Uzay")},{"Sports",L.T("Spor")},{"Superheroes",L.T("Süper Kahramanlar")},{"System",L.T("Sistem")},{"Tavern","Taverna"},{"Technology","Teknoloji"},{"Temple","Tapınak"},{"Time","Zaman"},{"Underwater and Marine","Su Altı ve Deniz"},{"Vehicles",L.T("Araçlar")},{"War","Savaş"} };
    static readonly Dictionary<string, string> Sozluk = new Dictionary<string, string> {
        {"araba","car"},{"kedi","cat"},{"köpek","dog"},{"kurt","wolf"},{"aslan","lion"},{"kaplan","tiger"},{"ejderha","dragon"},{"kuş","bird"},{"balık","fish"},{"kar","snow"},{"kış","winter"},{"yaz","summer"},{"sonbahar","autumn"},{"bahar","spring"},{"yağmur","rain"},{"deniz","sea"},{"okyanus","ocean"},{"göl","lake"},{"nehir","river"},{"şelale","waterfall"},{"orman","forest"},{"dağ","mountain"},{"gece","night"},{"ay","moon"},{"güneş","sun"},{"gün batımı","sunset"},{"yıldız","star"},{"gökyüzü","sky"},{"uzay","space"},{"galaksi","galaxy"},{"gezegen","planet"},{"astronot","astronaut"},{"şehir","city"},{"sokak","street"},{"tren","train"},{"uçak","jet"},{"gemi","ship"},{"motor","motorcycle"},{"çiçek","flower"},{"ağaç","tree"},{"ateş","fire"},{"savaşçı","warrior"},{"samuray","samurai"},{"şövalye","knight"},{"robot","robot"},{"örümcek adam","spider"},{"demir adam","iron man"},{"kız","girl"},{"erkek","boy"},{"oda","room"},{"kahve","coffee"},{"saat","clock"},{"müzik","music"},{"plaj","beach"},{"ada","island"},{"bulut","cloud"},{"fırtına","storm"},{"şimşek","lightning"} };

    List<Duvar> tumu = GaleriVeri.Oku(); Ayar ayar = Ayar.Oku(); int sayfa; string sekme = "galeri"; int surum; string ozelFiltre;
    readonly WrapPanel kartlar = new WrapPanel { Margin = new Thickness(30, 6, 20, 12) }; ScrollViewer kaydir; ComboBox kategori; TextBox ara; TextBlock sayfaYazi, durum, baslik, altBaslik; Button geri, ileri, bG, bD, bI, bA, yenile, katDugme; StackPanel sayfalar, katListe; WrapPanel cipler; Popup katPopup; Panel suzgec;
    Border onizlemePanel, onizlemeKapak; TextBlock onizlemeBaslik, onizlemeAlt; Button onizlemeUygula, onizlemeFavori; Duvar onizlemeDuvar; ColumnDefinition onizlemeKolon;
    readonly SemaphoreSlim resimKapi = new SemaphoreSlim(6); readonly Dictionary<string, CancellationTokenSource> inenler = new Dictionary<string, CancellationTokenSource>(); readonly Dictionary<string, double> yuzdeler = new Dictionary<string, double>(); string sonSecim;

    static Brush B(string c) { var b = (Brush)new BrushConverter().ConvertFromString(c); b.Freeze(); return b; }
    // iOS benzeri koyu cam: pencerenin arkasi Windows 11 Acrylic ile bulanik, paneller yari saydam beyaz
    static readonly Brush Zemin = B("#1C1C1E"), CamOrtu = B("#6E141418"), Zemin2 = B("#12FFFFFF"), Kutu = B("#17FFFFFF"), Kutu2 = B("#26FFFFFF"), Vurgu = B("#0A84FF"), Vurgu2 = B("#64B5FF"), Soluk = B("#A8EBEBF5"), Yesil = B("#30D158"), Kenar = B("#1FFFFFFF"), Tehlike = B("#59FF453A"), Kagit = B("#F5F5F7"), Murekkep = B("#FFFFFF"), Acilir = B("#F0262629");
    static readonly FontFamily Serif = new FontFamily("Segoe UI Variable Display Semibold, Segoe UI Semibold"), Sans = new FontFamily("Segoe UI Variable Text, Segoe UI"), Mono = new FontFamily("Segoe UI Variable Text Semibold, Segoe UI Semibold");

    static TextBlock T(string s, double b, Brush r, FontFamily f = null, FontWeight? w = null)
    {
        var t = new TextBlock { Text = s, FontSize = b, Foreground = r, VerticalAlignment = VerticalAlignment.Center };
        if (f != null) t.FontFamily = f; if (w != null) t.FontWeight = w.Value; return t;
    }
    static ControlTemplate Kabuk(double r)
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(r));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.SnapsToDevicePixelsProperty, true);
        var p = new FrameworkElementFactory(typeof(ContentPresenter)); p.SetValue(HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty)); p.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center); border.AppendChild(p);
        return new ControlTemplate(typeof(Button)) { VisualTree = border };
    }
    static Button D(string s, Brush zemin, Action a)
    {
        var b = new Button { Content = s, Background = zemin, Foreground = Kagit, FontSize = 13, Padding = new Thickness(15, 8, 15, 9), Margin = new Thickness(0, 0, 8, 0), Cursor = Cursors.Hand, BorderBrush = Kenar, BorderThickness = new Thickness(1), HorizontalContentAlignment = HorizontalAlignment.Center, Template = Kabuk(8) };
        b.MouseEnter += delegate { b.Opacity = .9; }; b.MouseLeave += delegate { b.Opacity = b.IsEnabled ? 1 : .45; }; b.IsEnabledChanged += delegate { b.Opacity = b.IsEnabled ? 1 : .45; }; b.Click += delegate { a(); }; return b;
    }
    static Button Cip(string s, bool secili)
    {
        return new Button { Content = s, FontSize = 12, Padding = new Thickness(12, 6, 12, 7), Margin = new Thickness(0, 0, 8, 0), Cursor = Cursors.Hand, BorderThickness = new Thickness(1), BorderBrush = secili ? Vurgu : Kenar, Background = secili ? Kutu2 : Zemin2, Foreground = secili ? Vurgu : Kagit, HorizontalContentAlignment = HorizontalAlignment.Center, Template = Kabuk(15) };
    }
    static Button KatSatir(string s, Action a)
    {
        var b = new Button { Content = s, FontSize = 12.5, Padding = new Thickness(12, 8, 12, 9), Margin = new Thickness(0, 0, 0, 2), Background = Brushes.Transparent, Foreground = Kagit, BorderThickness = new Thickness(0), BorderBrush = Brushes.Transparent, HorizontalContentAlignment = HorizontalAlignment.Left, Cursor = Cursors.Hand, Template = Kabuk(7) };
        b.MouseEnter += delegate { b.Background = Kutu2; }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
        b.Click += delegate { a(); }; return b;
    }
    static Style KaydirmaStili()
    {
        string xaml = @"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type ScrollBar}'>
  <Setter Property='Width' Value='10'/>
  <Setter Property='Background' Value='Transparent'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='{x:Type ScrollBar}'>
        <Grid Background='Transparent'>
          <Track x:Name='PART_Track' IsDirectionReversed='true'>
            <Track.DecreaseRepeatButton>
              <RepeatButton Command='{x:Static ScrollBar.PageUpCommand}' Opacity='0' Focusable='False'/>
            </Track.DecreaseRepeatButton>
            <Track.Thumb>
              <Thumb MinHeight='24'>
                <Thumb.Template>
                  <ControlTemplate TargetType='{x:Type Thumb}'>
                    <Border Background='#55FFFFFF' CornerRadius='3' Margin='2'/>
                  </ControlTemplate>
                </Thumb.Template>
              </Thumb>
            </Track.Thumb>
            <Track.IncreaseRepeatButton>
              <RepeatButton Command='{x:Static ScrollBar.PageDownCommand}' Opacity='0' Focusable='False'/>
            </Track.IncreaseRepeatButton>
          </Track>
        </Grid>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>";
        return (Style)System.Windows.Markup.XamlReader.Parse(xaml);
    }
    static readonly FontFamily Simgeler = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
    static Button Nav(string simge, string s, Action a)
    {
        var icerik = new StackPanel { Orientation = Orientation.Horizontal };
        var ik = new TextBlock { Text = simge, FontFamily = Simgeler, FontSize = 15, Width = 22, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 10, 0) };
        icerik.Children.Add(ik); icerik.Children.Add(new TextBlock { Text = s, FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center });
        var b = Nav(icerik, a); b.ToolTip = null; return b;
    }
    static Button Nav(object s, Action a)
    {
        var grid = new FrameworkElementFactory(typeof(Grid));
        var bg = new FrameworkElementFactory(typeof(Border));
        bg.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
        bg.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid.AppendChild(bg);
        var bar = new FrameworkElementFactory(typeof(System.Windows.Shapes.Rectangle));
        bar.SetValue(System.Windows.Shapes.Rectangle.WidthProperty, 3.0);
        bar.SetValue(System.Windows.Shapes.Rectangle.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        bar.SetValue(System.Windows.Shapes.Rectangle.FillProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        bar.SetValue(System.Windows.Shapes.Rectangle.RadiusXProperty, 1.5);
        bar.SetValue(System.Windows.Shapes.Rectangle.RadiusYProperty, 1.5);
        bar.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 8, 0, 8));
        grid.AppendChild(bar);
        var cp = new FrameworkElementFactory(typeof(ContentPresenter));
        cp.SetValue(ContentPresenter.MarginProperty, new Thickness(14, 0, 0, 0));
        cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid.AppendChild(cp);
        var b = new Button { Content = s, Template = new ControlTemplate(typeof(Button)) { VisualTree = grid }, Background = Brushes.Transparent, Foreground = Soluk, BorderBrush = Brushes.Transparent, BorderThickness = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Left, Height = 38, Margin = new Thickness(0, 0, 0, 2), Cursor = Cursors.Hand, FontSize = 13.5 };
        b.MouseEnter += delegate { if (b.Background == Brushes.Transparent) { b.Foreground = Kagit; b.Background = Kutu; } };
        b.MouseLeave += delegate { if (b.Background == Kutu) { b.Foreground = Soluk; b.Background = Brushes.Transparent; } };
        b.Click += delegate { a(); }; return b;
    }
    // Ordek'in kendi simgesi (gozluklu piksel ordek), kose yuvarlatilmis
    static FrameworkElement Logo(double boy)
    {
        ImageSource kaynak = null;
        try { using (var s = typeof(GaleriPencere).Assembly.GetManifestResourceStream("simge.ico")) { var d = new IconBitmapDecoder(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); kaynak = d.Frames.OrderByDescending(f => f.PixelWidth).First(); } } catch (Exception) { }
        var r = new Border { Width = boy, Height = boy, CornerRadius = new CornerRadius(boy * .24), ClipToBounds = true, Background = kaynak != null ? (Brush)new ImageBrush(kaynak) { Stretch = Stretch.UniformToFill } : Vurgu };
        RenderOptions.SetBitmapScalingMode(r, BitmapScalingMode.NearestNeighbor);
        return r;
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    struct Kenarlar { public int Sol, Sag, Ust, Alt; }
    [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr h, ref Kenarlar m);

    public GaleriPencere()
    {
        var alan = SystemParameters.WorkArea;
        Title = "Ördek Live Wallpaper"; Width = Math.Min(1360, alan.Width * .92); Height = Math.Min(880, alan.Height * .92); MinWidth = Math.Min(980, alan.Width * .9); MinHeight = Math.Min(600, alan.Height * .9); WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = Zemin; FontFamily = Sans;
        Icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(Oynatici.Simge(32).Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
        SourceInitialized += delegate
        {
            try
            {
                var h = new System.Windows.Interop.WindowInteropHelper(this).Handle; int v = 1; DwmSetWindowAttribute(h, 20, ref v, 4); DwmSetWindowAttribute(h, 19, ref v, 4);
                // Windows 11: buzlu cam (Acrylic) arka plan; desteklenmezse duz koyu zemin kalir
                if (Environment.OSVersion.Version.Build >= 22621)
                {
                    var m = new Kenarlar { Sol = -1, Sag = -1, Ust = -1, Alt = -1 }; DwmExtendFrameIntoClientArea(h, ref m);
                    int tip = 3; if (DwmSetWindowAttribute(h, 38, ref tip, 4) == 0) { System.Windows.Interop.HwndSource.FromHwnd(h).CompositionTarget.BackgroundColor = Colors.Transparent; Background = CamOrtu; }
                }
            }
            catch (Exception) { }
        };

        var kok = new Grid(); Content = kok;
        kok.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(204) });
        kok.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        onizlemeKolon = new ColumnDefinition { Width = new GridLength(312) };
        kok.ColumnDefinitions.Add(onizlemeKolon);

        var yan = new Border { Background = Zemin2, BorderBrush = Kenar, BorderThickness = new Thickness(0, 0, 1, 0) };
        Grid.SetColumn(yan, 0); kok.Children.Add(yan);
        var yanDock = new DockPanel { LastChildFill = false, Margin = new Thickness(18, 24, 14, 18) }; yan.Child = yanDock;
        var dip = new StackPanel(); DockPanel.SetDock(dip, Dock.Bottom); yanDock.Children.Add(dip);
        dip.Children.Add(new Border { Height = 1, Background = Kenar, Margin = new Thickness(2, 0, 2, 12) });
        var kaynak = T(L.T("Kaynaklar ⓘ"), 10.5, Soluk); kaynak.ToolTip = L.T("Videolar: Sucrose Store (github.com/Taiizor/Store), MoeWalls, MotionBGs ve Pixabay (pixabay.com). Resimler: Wallhaven (wallhaven.cc)"); kaynak.Margin = new Thickness(2, 0, 0, 4); dip.Children.Add(kaynak);
        var surumNo = typeof(GaleriPencere).Assembly.GetName().Version;
        dip.Children.Add(T("v" + surumNo.Major + "." + surumNo.Minor + "." + surumNo.Build, 10.5, Soluk, Mono));
        var ust = new StackPanel(); DockPanel.SetDock(ust, Dock.Top); yanDock.Children.Add(ust);
        var marka = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 0, 0, 30) };
        marka.Children.Add(Logo(40));
        var markaY = new StackPanel { Margin = new Thickness(11, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        markaY.Children.Add(T("Ördek", 21, Kagit, Serif, FontWeights.SemiBold));
        var pro = T("LIVE WALLPAPER", 9, Vurgu, Mono); pro.Margin = new Thickness(1, 1, 0, 0); markaY.Children.Add(pro);
        marka.Children.Add(markaY); ust.Children.Add(marka);
        var menuBas = T(L.T("KÜTÜPHANE"), 9.5, Soluk, Mono); menuBas.Margin = new Thickness(4, 0, 0, 6); menuBas.Opacity = .7; ust.Children.Add(menuBas);
        bG = Nav("", L.T("Hareketli"), delegate { Sekme("galeri"); }); bD = Nav("", L.T("Düz"), delegate { Sekme("duz"); }); bI = Nav("", L.T("İndirilenler"), delegate { Sekme("inen"); }); bA = Nav("", L.T("Ayarlar"), delegate { Sekme("ayarlar"); });
        ust.Children.Add(bG); ust.Children.Add(bD); ust.Children.Add(bI); ust.Children.Add(bA);
        var islemBas = T(L.T("İŞLEMLER"), 9.5, Soluk, Mono); islemBas.Margin = new Thickness(4, 22, 0, 6); islemBas.Opacity = .7; ust.Children.Add(islemBas);
        var ekle = Nav("", L.T("Bilgisayardan ekle…"), KendiVideo); ust.Children.Add(ekle);
        var kapat = Nav("", L.T("Duvar kağıdını kapat"), delegate { Kaydet(a => { a.acik = false; }); Yaz(L.T("Hareketli duvar kağıdı kapatıldı. Yeniden açmak için bir duvar kağıdı seç.")); Goster(); SimdiYaz(); }); ust.Children.Add(kapat);

        var ana = new Grid(); Grid.SetColumn(ana, 1); kok.Children.Add(ana);
        ana.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        ana.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        ana.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        ana.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var bas = new Grid { Margin = new Thickness(30, 24, 30, 2) };
        bas.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bas.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var basSol = new StackPanel();
        baslik = T(L.T("Hareketli duvar kağıtları"), 30, Kagit, Serif); basSol.Children.Add(baslik);
        altBaslik = T("", 12, Soluk); altBaslik.Margin = new Thickness(1, 3, 0, 0); basSol.Children.Add(altBaslik);
        bas.Children.Add(basSol);
        basSag = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom };
        var araKutu = new Border { Width = 260, Height = 36, CornerRadius = new CornerRadius(8), Background = Kutu, BorderBrush = Kenar, BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 10, 0) };
        var araIc = new Grid(); araKutu.Child = araIc;
        araIc.Children.Add(new TextBlock { Text = "", FontFamily = Simgeler, FontSize = 13, Foreground = Soluk, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 1, 0, 0), IsHitTestVisible = false });
        var araIpucu = T(L.T("Ara… (araba, kedi, uzay)"), 12.5, Soluk); araIpucu.Margin = new Thickness(36, 0, 10, 1); araIpucu.IsHitTestVisible = false; araIpucu.Opacity = .75; araIc.Children.Add(araIpucu);
        ara = new TextBox { VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(0), Margin = new Thickness(33, 0, 10, 0), Background = Brushes.Transparent, Foreground = Kagit, BorderThickness = new Thickness(0), CaretBrush = Vurgu, FontSize = 12.5, ToolTip = L.T("Ara (örnek: araba, kedi, uzay)") };
        araIc.Children.Add(ara);
        ara.GotKeyboardFocus += delegate { araKutu.BorderBrush = Vurgu; }; ara.LostKeyboardFocus += delegate { araKutu.BorderBrush = Kenar; };
        var bekle = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(500) }; bekle.Tick += delegate { bekle.Stop(); sayfa = 0; Goster(); }; ara.TextChanged += delegate { araIpucu.Visibility = ara.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; bekle.Stop(); bekle.Start(); };
        basSag.Children.Add(araKutu);
        yenile = D("↻  " + L.T("Yenile"), Kutu, delegate { var t = Yenile(); }); yenile.VerticalAlignment = VerticalAlignment.Center; yenile.Height = 36; yenile.Padding = new Thickness(14, 0, 14, 1); yenile.ToolTip = L.T("Galeriyi yenile"); basSag.Children.Add(yenile);
        var yet = new CheckBox { Content = "18+", Foreground = Kagit, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0), ToolTip = L.T("Yetişkin içeriği göster"), IsChecked = ayar.yetiskin };
        yet.Click += delegate
        {
            if (yet.IsChecked == true && MessageBox.Show(L.T("Yetişkinlere yönelik duvar kağıtları da gösterilecek. 18 yaşından büyük müsün?"), "Ördek Live Wallpaper", MessageBoxButton.YesNo) != MessageBoxResult.Yes) { yet.IsChecked = false; return; }
            bool ac = yet.IsChecked == true; Kaydet(a => { a.yetiskin = ac; }); sayfa = 0; Kategoriler(); Goster();
        };
        basSag.Children.Add(yet);
        Grid.SetColumn(basSag, 1); bas.Children.Add(basSag);
        Grid.SetRow(bas, 0); ana.Children.Add(bas);

        suzgec = new Grid { Margin = new Thickness(30, 12, 30, 4) };
        cipler = new WrapPanel { Orientation = Orientation.Horizontal };
        ((Grid)suzgec).Children.Add(cipler);
        kategori = new ComboBox { Visibility = Visibility.Collapsed, Width = 0, Height = 0 };
        ((Grid)suzgec).Children.Add(kategori);
        katListe = new StackPanel { Margin = new Thickness(6) };
        var katScroll = new ScrollViewer { Content = katListe, MaxHeight = 380, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        katScroll.Resources.Add(typeof(ScrollBar), KaydirmaStili());
        katPopup = new Popup { Placement = PlacementMode.Bottom, StaysOpen = false, AllowsTransparency = true, Child = new Border { Background = Acilir, BorderBrush = Kenar, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Child = katScroll } };
        ((Grid)suzgec).Children.Add(katPopup);
        katDugme = new Button { Content = "▾ " + L.T("Kategoriler"), FontSize = 12, Padding = new Thickness(12, 6, 12, 7), Margin = new Thickness(4, 0, 8, 0), Cursor = Cursors.Hand, BorderThickness = new Thickness(1), BorderBrush = Kenar, Background = Zemin2, Foreground = Kagit, HorizontalContentAlignment = HorizontalAlignment.Center, Template = Kabuk(15) };
        katPopup.PlacementTarget = katDugme; katDugme.Click += delegate { katPopup.IsOpen = !katPopup.IsOpen; };
        Grid.SetRow(suzgec, 1); ana.Children.Add(suzgec);

        kaydir = new ScrollViewer { Content = kartlar, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        kaydir.Resources.Add(typeof(ScrollBar), KaydirmaStili());
        kaydir.ScrollChanged += delegate(object o, ScrollChangedEventArgs e) { if (e.ViewportWidthChange != 0) KartBoyutla(); };
        Grid.SetRow(kaydir, 2); ana.Children.Add(kaydir);

        var alt = new Grid { Margin = new Thickness(30, 8, 30, 16) };
        alt.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        alt.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        durum = T("", 12, Soluk); durum.TextTrimming = TextTrimming.CharacterEllipsis; alt.Children.Add(durum);
        var sag = new StackPanel { Orientation = Orientation.Horizontal }; sayfalar = sag; DockPanel.SetDock(sag, Dock.Right);
        geri = D(L.T("‹ Önceki"), Kutu, delegate { sayfa--; Goster(); }); sayfaYazi = T("", 12, Soluk, Mono); sayfaYazi.Margin = new Thickness(4, 0, 12, 0); ileri = D(L.T("Sonraki ›"), Kutu, delegate { sayfa++; Goster(); });
        sag.Children.Add(geri); sag.Children.Add(sayfaYazi); sag.Children.Add(ileri);
        Grid.SetColumn(sag, 1); alt.Children.Add(sag);
        Grid.SetRow(alt, 3); ana.Children.Add(alt);

        onizlemePanel = new Border { Background = Zemin2, BorderBrush = Kenar, BorderThickness = new Thickness(1, 0, 0, 0) };
        Grid.SetColumn(onizlemePanel, 2); kok.Children.Add(onizlemePanel);
        var ps = new StackPanel { Margin = new Thickness(22, 26, 22, 18) }; onizlemePanel.Child = ps;
        ps.Children.Add(T(L.T("ÖNİZLEME"), 10, Vurgu, Mono));
        onizlemeKapak = new Border { Height = 150, CornerRadius = new CornerRadius(8), Background = Kutu, BorderBrush = Kenar, BorderThickness = new Thickness(1), Margin = new Thickness(0, 12, 0, 16), ClipToBounds = true };
        onizlemeKapak.Child = T(L.T("Bir duvar kağıdı seç"), 12, Soluk);
        ps.Children.Add(onizlemeKapak);
        onizlemeBaslik = T(L.T("Bir duvar kağıdı seç"), 19, Kagit, Serif); onizlemeBaslik.TextWrapping = TextWrapping.Wrap; onizlemeBaslik.VerticalAlignment = VerticalAlignment.Top; ps.Children.Add(onizlemeBaslik);
        onizlemeAlt = T(L.T("Kartların üzerinde gezin"), 12, Soluk); onizlemeAlt.TextWrapping = TextWrapping.Wrap; onizlemeAlt.Margin = new Thickness(0, 6, 0, 0); onizlemeAlt.VerticalAlignment = VerticalAlignment.Top; ps.Children.Add(onizlemeAlt);
        ps.Children.Add(new Border { Height = 1, Background = Kenar, Margin = new Thickness(0, 18, 0, 16) });
        onizlemeUygula = D(L.T("Uygula"), Vurgu, delegate { if (onizlemeDuvar != null) { var t = Sec(onizlemeDuvar, null); } });
        onizlemeUygula.Foreground = Murekkep; onizlemeUygula.FontWeight = FontWeights.SemiBold; onizlemeUygula.IsEnabled = false; onizlemeUygula.HorizontalAlignment = HorizontalAlignment.Stretch; onizlemeUygula.Margin = new Thickness(0, 0, 0, 8); ps.Children.Add(onizlemeUygula);
        onizlemeFavori = D("☆ " + L.T("Favori"), Kutu, delegate { if (onizlemeDuvar != null) FavoriTikla(onizlemeDuvar, null); });
        onizlemeFavori.HorizontalAlignment = HorizontalAlignment.Stretch; onizlemeFavori.Margin = new Thickness(0); ps.Children.Add(onizlemeFavori);
        var ipucu = T(L.T("İpucu: bir karta tıklayınca indirilip uygulanır. Yıldızla favorilere ekle."), 11, Soluk); ipucu.TextWrapping = TextWrapping.Wrap; ipucu.Margin = new Thickness(0, 16, 0, 0); ipucu.VerticalAlignment = VerticalAlignment.Top; ps.Children.Add(ipucu);
        // altta: su an masaustunde olan duvar kagidi
        var simdiKutu = new Border { Background = Kutu, BorderBrush = Kenar, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 12, 14, 12), Margin = new Thickness(0, 22, 0, 0) };
        var simdiSp = new StackPanel(); simdiKutu.Child = simdiSp;
        var simdiBas = new StackPanel { Orientation = Orientation.Horizontal };
        simdiNokta = new System.Windows.Shapes.Ellipse { Width = 7, Height = 7, Fill = Yesil, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        simdiBas.Children.Add(simdiNokta); simdiBas.Children.Add(T(L.T("MASAÜSTÜNDE"), 9.5, Soluk, Mono)); simdiSp.Children.Add(simdiBas);
        simdiAd = T("", 13, Kagit); simdiAd.TextTrimming = TextTrimming.CharacterEllipsis; simdiAd.Margin = new Thickness(0, 6, 0, 0); simdiSp.Children.Add(simdiAd);
        ps.Children.Add(simdiKutu); SimdiYaz();

        Kategoriler();
        kategori.SelectionChanged += delegate { ozelFiltre = null; sayfa = 0; KatListesiDoldur(); CipleriKur(); Goster(); };
        Closing += delegate(object s, System.ComponentModel.CancelEventArgs e) { if (inenler.Count > 0 && MessageBox.Show(L.T("İndirme sürüyor. Pencereyi kapatırsan iptal olur. Kapatılsın mı?"), "Ördek Live Wallpaper", MessageBoxButton.YesNo) != MessageBoxResult.Yes) e.Cancel = true; else foreach (var c in inenler.Values.ToList()) c.Cancel(); };
        Loaded += delegate { NavDurum(); Goster(); if (tumu.Count == 0) { var t = Yenile(); } OynaticiBaslat(); };
        Activated += delegate { ayar = Ayar.Oku(); if (sekme != "ayarlar") Isaretle(); };
    }

    void NavDurum()
    {
        Action<Button, string> f = delegate(Button b, string s) { bool on = sekme == s; b.Background = on ? Kutu2 : Brushes.Transparent; b.Foreground = on ? Kagit : Soluk; b.BorderBrush = on ? Vurgu : Brushes.Transparent; };
        f(bG, "galeri"); f(bD, "duz"); f(bI, "inen"); f(bA, "ayarlar");
    }
    void Yaz(string s) { durum.Text = s; }
    System.Windows.Shapes.Ellipse simdiNokta; TextBlock simdiAd; StackPanel basSag;
    void SimdiYaz()
    {
        if (simdiAd == null) return; var y = ayar.video;
        bool acik = ayar.acik && !string.IsNullOrEmpty(y);
        string ad = null; if (acik) { var d = tumu.FirstOrDefault(x => x.v != null && string.Equals(Yol(x), y, StringComparison.OrdinalIgnoreCase)); ad = d != null ? d.t : Path.GetFileNameWithoutExtension(y); var mag = MagazaVeri.TumAdlar.FirstOrDefault(x => ad.StartsWith(x + " - ")); if (mag != null) ad = ad.Substring(mag.Length + 3); }
        simdiAd.Text = acik ? ad : L.T("Hareketli duvar kağıdı kapalı"); simdiAd.ToolTip = acik ? ad : null; simdiAd.Foreground = acik ? Kagit : Soluk;
        simdiNokta.Fill = acik ? Yesil : Soluk;
    }
    static string Tr(string k) { if (k == null) return ""; string t; return !L.Ingilizce && Kat.TryGetValue(k, out t) ? t : k; }

    void Kategoriler()
    {
        var secili = kategori.SelectedItem as ComboBoxItem; var eski = secili == null ? "" : (string)secili.Tag; kategori.Items.Clear(); var v = tumu.Where(d => d.v != null && (ayar.yetiskin || !d.a)).ToList(); var tr = StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), true);
        kategori.Items.Add(new ComboBoxItem { Content = L.T("Tüm kategoriler"), Tag = "" });
        kategori.Items.Add(new ComboBoxItem { Content = L.T("İnteraktif web"), Tag = "#web" });
        var ortak = new HashSet<string>(Birlesik.SelectMany(b => b[1].Split(',')));
        var liste = Birlesik.Select((b, i) => new ComboBoxItem { Content = b[0], Tag = "b:" + i }).Concat(v.Select(d => d.k).Where(k => k != null && !ortak.Contains(k)).Distinct().Select(k => new ComboBoxItem { Content = Tr(k), Tag = "s:" + k }));
        foreach (var i in liste.OrderBy(i => (string)i.Content, tr)) kategori.Items.Add(i);
        kategori.SelectedItem = kategori.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == eski) ?? kategori.Items[0];
        KatListesiDoldur();
        CipleriKur();
    }
    void KatListesiDoldur()
    {
        if (katListe == null) return; katListe.Children.Clear(); string secili = ozelFiltre ?? (kategori.SelectedItem as ComboBoxItem != null ? (string)((ComboBoxItem)kategori.SelectedItem).Tag : "");
        foreach (var it in kategori.Items.Cast<ComboBoxItem>())
        {
            var itK = it; var b = KatSatir((string)itK.Content, delegate { ozelFiltre = null; if (ReferenceEquals(kategori.SelectedItem, itK)) { sayfa = 0; KatListesiDoldur(); CipleriKur(); Goster(); } else kategori.SelectedItem = itK; katPopup.IsOpen = false; });
            if ((string)itK.Tag == secili) { b.Foreground = Vurgu; b.Background = Kutu2; b.MouseLeave += delegate { b.Background = (string)itK.Tag == (ozelFiltre ?? (kategori.SelectedItem as ComboBoxItem != null ? (string)((ComboBoxItem)kategori.SelectedItem).Tag : "")) ? Kutu2 : Brushes.Transparent; }; }
            katListe.Children.Add(b);
        }
    }
    string duzKat = "";
    static readonly string[][] DuzCipler = { new[] { "Tümü", "" }, new[] { "Anime", "anime" }, new[] { "Manzara", "landscape" }, new[] { "Uzay", "space" }, new[] { "Arabalar", "cars" }, new[] { "Oyun", "video games" }, new[] { "Karanlık", "dark" }, new[] { "Sade", "minimalism" }, new[] { "Şehir", "city" } };
    void CipleriKur()
    {
        if (cipler == null) return; cipler.Children.Clear();
        if (sekme == "duz") { foreach (var c in DuzCipler) { var tag = c[1]; var b = Cip(L.T(c[0]), tag == duzKat); b.Click += delegate { duzKat = tag; sayfa = 0; CipleriKur(); Goster(); }; cipler.Children.Add(b); } return; }
        string secili = KatEtiket();
        Action<string, string> ekle = delegate(string ad, string tag)
        {
            var b = Cip(ad, tag == secili);
            b.Click += delegate
            {
                if (tag == "#favoriler") { ozelFiltre = "#favoriler"; sayfa = 0; KatListesiDoldur(); CipleriKur(); Goster(); return; }
                ozelFiltre = null;
                var it = kategori.Items.Cast<ComboBoxItem>().FirstOrDefault(x => (string)x.Tag == tag); if (it == null) return;
                if (ReferenceEquals(kategori.SelectedItem, it)) { sayfa = 0; CipleriKur(); Goster(); } else kategori.SelectedItem = it;
            };
            cipler.Children.Add(b);
        };
        ekle(L.T("Tümü"), "");
        ekle("★ " + L.T("Favoriler"), "#favoriler");
        ekle(L.T("Sakin"), "b:3");
        ekle(L.T("Enerjik"), "b:1");
        ekle(L.T("Karanlık"), "b:15");
        ekle(L.T("Uzay"), "b:4");
        cipler.Children.Add(new Border { Width = 1, Height = 22, Background = Kenar, Margin = new Thickness(4, 4, 8, 4) });
        string katAdi = L.T("Kategoriler");
        if (secili == "#favoriler") katAdi = L.T("Favoriler");
        else if (secili != "" && kategori.Items.Cast<ComboBoxItem>().Any(x => (string)x.Tag == secili)) katAdi = (string)kategori.Items.Cast<ComboBoxItem>().First(x => (string)x.Tag == secili).Content;
        katDugme.Content = "▾ " + katAdi; katDugme.Foreground = (secili != "" && secili != "#favoriler") ? Vurgu : Kagit;
        cipler.Children.Add(katDugme);
    }

    void Sekme(string s)
    {
        sekme = s; sayfa = 0; ozelFiltre = null; NavDurum(); CipleriKur();
        suzgec.Visibility = s == "galeri" || s == "duz" ? Visibility.Visible : Visibility.Collapsed;
        basSag.Visibility = s == "galeri" || s == "duz" ? Visibility.Visible : Visibility.Collapsed;
        sayfalar.Visibility = s == "ayarlar" ? Visibility.Collapsed : Visibility.Visible;
        onizlemeKolon.Width = s == "ayarlar" ? new GridLength(0) : new GridLength(312);
        onizlemePanel.Visibility = s == "ayarlar" ? Visibility.Collapsed : Visibility.Visible;
        baslik.Text = s == "galeri" ? L.T("Hareketli duvar kağıtları") : s == "duz" ? L.T("Düz duvar kağıtları") : s == "inen" ? L.T("İndirilenler") : L.T("Ayarlar");
        altBaslik.Text = s == "galeri" ? L.T("kişisel koleksiyon") : s == "duz" ? L.T("Wallhaven · yüksek çözünürlüklü resimler") : s == "inen" ? L.T("indirilen duvar kağıtları") : L.T("görünüm ve sistem");
        Yaz("");
        if (s == "ayarlar") { ayar = Ayar.Oku(); kaydir.Content = AyarSayfasi(); kaydir.ScrollToTop(); }
        else { kaydir.Content = kartlar; Goster(); }
    }

    List<Duvar> Suz()
    {
        if (sekme == "inen")
        {
            var bilinen = new Dictionary<string, Duvar>(StringComparer.OrdinalIgnoreCase); foreach (var d in tumu.Where(d => d.v != null)) bilinen[GaleriVeri.VideoYolu(d)] = d;
            return Ayar.Indirilenler().Select(f => { Duvar d; return bilinen.TryGetValue(f, out d) ? d : new Duvar { t = Path.GetFileNameWithoutExtension(f), n = f }; }).ToList();
        }
        var k = KatEtiket(); var tr = new System.Globalization.CultureInfo("tr-TR"); var q = ara.Text.Trim().ToLower(tr); string en; if (!Sozluk.TryGetValue(q, out en)) en = null;
        Func<Duvar, bool> araUy = d => q == "" || Bul(d.t, q, false) || Bul(d.n, q, false) || (en != null && Bul(d.t, en, en.Length < 5)) || Tr(d.k).ToLower(tr).Contains(q);
        if (k == "#favoriler")
        {
            var fav = tumu.Where(d => d.v != null && (ayar.yetiskin || !d.a) && Favori(GaleriVeri.VideoYolu(d))).ToList();
            var bilinen = new HashSet<string>(tumu.Where(d => d.v != null).Select(d => GaleriVeri.VideoYolu(d)), StringComparer.OrdinalIgnoreCase);
            foreach (var f in Ayar.Indirilenler()) if (Favori(f) && !bilinen.Contains(f)) fav.Add(new Duvar { t = Path.GetFileNameWithoutExtension(f), n = f });
            return fav.Where(araUy).ToList();
        }
        return tumu.Where(d => d.v != null && (ayar.yetiskin || !d.a) && YerelUyar(k, d) && araUy(d)).ToList();
    }
    static bool Bul(string s, string q, bool tamKelime) { if (s == null) return false; return tamKelime ? s.Split(' ', '-', ',').Any(x => x.Equals(q, StringComparison.OrdinalIgnoreCase) || x.Equals(q + "s", StringComparison.OrdinalIgnoreCase)) : s.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0; }
    static string Yol(Duvar d) { return d.k == null && d.m == null ? d.n : GaleriVeri.VideoYolu(d); }

    void Goster()
    {
        if (durum == null || kaydir == null && kartlar == null) return;
        if (sekme == "galeri") { altBaslik.Text = tumu.Count(d => d.v != null) + " " + L.T("duvar kağıdı") + " · " + L.T("kişisel koleksiyon"); var bg = BirlesikGoster(); return; }
        if (sekme == "duz") { altBaslik.Text = L.T("Wallhaven · yüksek çözünürlüklü resimler"); var bd = BirlesikGoster(); return; }
        surum++; var l = Suz(); int son = Math.Max(0, (l.Count - 1) / Sayfa); sayfa = Math.Max(0, Math.Min(sayfa, son)); kartlar.Children.Clear();
        foreach (var d in l.Skip(sayfa * Sayfa).Take(Sayfa)) kartlar.Children.Add(Kart(d));
        if (l.Count == 0) kartlar.Children.Add(T(sekme == "inen" ? L.T("Henüz indirilmiş duvar kağıdı yok.") : tumu.Count == 0 ? L.T("Galeri yükleniyor…") : L.T("Sonuç bulunamadı."), 15, Soluk));
        altBaslik.Text = l.Count + " " + L.T("duvar kağıdı") + " · " + L.T("indirilen duvar kağıtları");
        sayfaYazi.Text = (sayfa + 1) + " / " + (son + 1); geri.IsEnabled = sayfa > 0; ileri.IsEnabled = sayfa < son; if (kaydir != null) kaydir.ScrollToTop();
    }

    UIElement Kart(Duvar d)
    {
        var yol = Yol(d);
        var kok = new Border { Width = kartEn, Margin = new Thickness(0, 0, KartAra, KartAra), CornerRadius = new CornerRadius(10), Background = Kutu, BorderBrush = Kenar, BorderThickness = new Thickness(1) };
        var sp = new StackPanel(); kok.Child = sp;
        var resimKutu = new Grid();
        var resim = new Border { Height = Math.Round((kartEn - 2) * 9 / 16), CornerRadius = new CornerRadius(9, 9, 0, 0), Background = Kutu2, ClipToBounds = true }; resimKutu.Children.Add(resim); kok.Tag = resim;
        var yildiz = new Button { Content = Favori(yol) ? "★" : "☆", FontSize = 15, Foreground = Favori(yol) ? Vurgu : Kagit, Background = B("#73000000"), BorderThickness = new Thickness(0), Width = 28, Height = 28, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 6, 6, 0), Cursor = Cursors.Hand, ToolTip = L.T("Favori"), Template = Kabuk(14) };
        yildiz.Click += delegate { FavoriTikla(d, yildiz); };
        resimKutu.Children.Add(yildiz); sp.Children.Add(resimKutu);
        var ad = T(d.t, 13.5, Kagit, Serif, FontWeights.SemiBold); ad.TextTrimming = TextTrimming.CharacterEllipsis; ad.Margin = new Thickness(12, 9, 12, 0); ad.ToolTip = d.t; sp.Children.Add(ad);
        var mag = d.m ?? (d.k == null ? MagazaVeri.Adlar.FirstOrDefault(x => d.t.StartsWith(x + " - ")) : null);
        var yazar = d.y; if (yazar != null && (yazar.IndexOf("Sucrose", StringComparison.OrdinalIgnoreCase) >= 0 || MagazaVeri.Adlar.Any(x => yazar.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0))) yazar = null;
        var alt = T(mag != null ? (d.m == MagazaVeri.Wallhaven ? L.T("Resim") : L.T("Video")) + (string.IsNullOrEmpty(yazar) ? "" : " · " + yazar) : d.k == null ? L.T("Kendi videon") : (Ayar.Sayfa(d.v) ? "Web · " : "") + Tr(d.k) + (string.IsNullOrEmpty(yazar) ? "" : " · " + yazar), 11, Soluk);
        alt.TextTrimming = TextTrimming.CharacterEllipsis; alt.Margin = new Thickness(12, 3, 12, 10); sp.Children.Add(alt);
        Button b = null; b = D("", Vurgu, delegate { var t = Sec(d, b); });
        b.Margin = new Thickness(12, 0, 12, 12); Durumla(d, b);
        if (sekme == "inen")
        {
            var iki = new DockPanel { Margin = new Thickness(12, 0, 12, 12) }; b.Margin = new Thickness(0);
            var sil = D(L.T("Sil"), Tehlike, delegate { Sil(d); }); sil.Margin = new Thickness(8, 0, 0, 0); DockPanel.SetDock(sil, Dock.Right);
            iki.Children.Add(sil); iki.Children.Add(b); sp.Children.Add(iki);
        }
        else sp.Children.Add(b);
        if (d.k != null || d.m != null) { var t = Kapak(d, resim, surum); }
        else { var t2 = YerelKapak(yol, resim, surum); resim.Child = new TextBlock { Text = "▶", FontSize = 30, Foreground = Soluk, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; }
        kok.MouseEnter += delegate { kok.BorderBrush = Vurgu; Boya(b, true); Onizle(d); };
        kok.MouseLeave += delegate { kok.BorderBrush = Kenar; Boya(b, false); };
        return kok;
    }
    // kartlar orta alani tam doldursun: sutun sayisi pencere genisligine gore
    const double KartAra = 16, KartMin = 210; double kartEn = 212;
    void KartBoyutla()
    {
        if (kaydir == null) return; double alan = kaydir.ViewportWidth - kartlar.Margin.Left - kartlar.Margin.Right; if (alan <= 0) return;
        int sutun = Math.Max(1, (int)((alan + KartAra) / (KartMin + KartAra))); double en = Math.Floor(alan / sutun - KartAra) - 1;
        if (Math.Abs(en - kartEn) < .5) return; kartEn = en;
        foreach (var k in kartlar.Children.OfType<Border>()) { k.Width = en; var r = k.Tag as Border; if (r != null) r.Height = Math.Round((en - 2) * 9 / 16); }
    }
    static readonly Brush YesilZemin = B("#2630D158");
    void Durumla(Duvar d, Button b) { b.Tag = Yol(d); Boya(b, false); }
    // dugme rengi: indiriliyor / kullaniliyor / normal (sade), fare kartin uzerindeyse dolu turuncu
    void Boya(Button b, bool uzerinde)
    {
        var yol = b.Tag as string; if (yol == null) return; double y;
        b.FontWeight = FontWeights.SemiBold;
        if (yuzdeler.TryGetValue(yol, out y)) { b.Content = L.T("İndiriliyor") + " " + L.Yuzde((int)y) + " " + L.T("(iptal)"); b.Background = Kutu2; b.Foreground = Kagit; b.BorderBrush = Kenar; }
        else if (ayar.Kullaniliyor(yol)) { b.Content = L.T("Kullanılıyor ✓"); b.Background = YesilZemin; b.Foreground = Yesil; b.BorderBrush = Yesil; }
        else { b.Content = File.Exists(yol) ? L.T("Kullan") : L.T("İndir ve kullan"); b.Background = uzerinde ? Vurgu : Kutu2; b.Foreground = uzerinde ? Murekkep : Vurgu2; b.BorderBrush = uzerinde ? Vurgu : Kenar; }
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
            if (sonSecim != yol) { Yaz(d.t + L.T(" indirildi.")); Tazele(d); return; }
        }
        Uygula(yol, d.t);
    }
    void Uygula(string yol, string ad)
    {
        sonSecim = yol; var ana = System.Windows.Forms.Screen.PrimaryScreen.DeviceName;
        Kaydet(a => { a.acik = true; if (a.ekranModu == "ayri") { a.ekranVideolari[System.Windows.Forms.Screen.AllScreens.Any(e => e.DeviceName == a.ekran) ? a.ekran : ana] = yol; if (string.IsNullOrEmpty(a.video)) a.video = yol; } else a.video = yol; });
        OynaticiBaslat(); Yaz(L.T("Duvar kağıdı ayarlandı: ") + ad); Isaretle();
    }
    void Isaretle() { foreach (var b in Dugmeler(kartlar).ToList()) { if (yuzdeler.ContainsKey((string)b.Tag)) continue; Boya(b, b.IsMouseOver || (b.Parent is FrameworkElement && ((FrameworkElement)b.Parent).IsMouseOver)); } SimdiYaz(); }
    void Kaydet(Action<Ayar> f) { try { ayar = Ayar.Degistir(f); } catch (Exception e) { Yaz(L.T("Ayar kaydedilemedi: ") + e.Message); } }
    public static bool Denemede;
    void YenidenBaslat()
    {
        if (Denemede) return; var exe = Process.GetCurrentProcess().MainModule.FileName; int ben = Process.GetCurrentProcess().Id;
        foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe))) if (p.Id != ben) try { p.Kill(); p.WaitForExit(3000); } catch (Exception) { }
        Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -WindowStyle Hidden -Command \"Start-Sleep 2; Start-Process -FilePath '" + exe.Replace("'", "''") + "'\"") { UseShellExecute = false, CreateNoWindow = true });
        Close();
    }
    static void OynaticiBaslat() { if (Denemede) return; Process.Start(Process.GetCurrentProcess().MainModule.FileName, "--gizli"); }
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
    void Cek(string f) { var g = (FrameworkElement)Content; var r = new RenderTargetBitmap((int)g.ActualWidth, (int)g.ActualHeight, 96, 96, PixelFormats.Pbgra32); var v = new DrawingVisual(); using (var c = v.RenderOpen()) { var k = new Rect(0, 0, g.ActualWidth, g.ActualHeight); c.DrawRectangle(Zemin, null, k); c.DrawRectangle(new VisualBrush(g), null, k); } r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var s = File.Create(f)) e.Save(s); }
    static IEnumerable<T> Cocuklar<T>(DependencyObject o) where T : DependencyObject { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); if (c is T) yield return (T)c; foreach (var x in Cocuklar<T>(c)) yield return x; } }

    void Onizle(Duvar d)
    {
        if (d == null) return; onizlemeDuvar = d; var yol = Yol(d);
        onizlemeBaslik.Text = d.t; onizlemeAlt.Text = (d.m ?? (d.k == null ? L.T("Kendi videon") : Tr(d.k))) + (string.IsNullOrEmpty(d.y) ? "" : " · " + d.y);
        onizlemeUygula.IsEnabled = true; onizlemeKapak.Child = null;
        bool f = Favori(yol); onizlemeFavori.Content = (f ? "★ " : "☆ ") + L.T("Favori"); onizlemeFavori.Foreground = f ? Vurgu : Kagit;
        if (d.k != null || d.m != null) { var t = Kapak(d, onizlemeKapak, surum); } else { var t = YerelKapak(yol, onizlemeKapak, surum); }
    }
    bool Favori(string yol) { return ayar.favoriler != null && ayar.favoriler.Any(x => string.Equals(x, yol, StringComparison.OrdinalIgnoreCase)); }
    void FavoriTikla(Duvar d, Button yildiz)
    {
        var yol = Yol(d); bool simdi = !Favori(yol);
        Kaydet(a => { if (a.favoriler == null) a.favoriler = new List<string>(); a.favoriler.RemoveAll(x => string.Equals(x, yol, StringComparison.OrdinalIgnoreCase)); if (simdi) a.favoriler.Add(yol); });
        if (yildiz != null) { yildiz.Content = simdi ? "★" : "☆"; yildiz.Foreground = simdi ? Vurgu : Kagit; }
        if (onizlemeDuvar != null && string.Equals(Yol(onizlemeDuvar), yol, StringComparison.OrdinalIgnoreCase)) { onizlemeFavori.Content = (simdi ? "★ " : "☆ ") + L.T("Favori"); onizlemeFavori.Foreground = simdi ? Vurgu : Kagit; }
        if (KatEtiket() == "#favoriler") Goster();
    }

    public async void Fotograf(string yol)
    {
        try
        {
            await Task.Delay(1200);
            var it = kategori.Items.Cast<ComboBoxItem>().FirstOrDefault(x => (string)x.Tag == "s:Cute") ?? kategori.Items.Cast<ComboBoxItem>().FirstOrDefault();
            if (it != null) kategori.SelectedItem = it;
            await Task.Delay(1600); Cek(yol);
            // README icin: Duz sekmesi (manzara) ve Ayarlar
            var on = Path.Combine(Path.GetDirectoryName(yol), Path.GetFileNameWithoutExtension(yol));
            Sekme("duz"); duzKat = "landscape"; CipleriKur(); Goster(); await Task.Delay(6000); Cek(on + "-duz.png");
            Sekme("ayarlar"); await Task.Delay(1200); Cek(on + "-ayarlar.png");
        }
        catch (Exception) { }
        Close();
    }

    public async void Dene(string on)
    {
        await Task.Delay(9000); Cek(on + "1.png"); var s = new StringBuilder("toplam=" + tumu.Count(d => d.v != null) + " kategori=" + (kategori.Items.Count - 1));
        foreach (var q in new[] { "araba", "kedi", "uzay", "asdfgh" }) { ara.Text = q; s.Append(" | " + q + "=" + Suz().Count); }
        ara.Text = "uzay"; await Task.Delay(7000); Cek(on + "2.png"); Sekme("inen"); await Task.Delay(1500); Cek(on + "3.png"); Sekme("ayarlar"); await Task.Delay(1500); Cek(on + "4.png"); kaydir.ScrollToEnd(); await Task.Delay(500); Cek(on + "5.png");
        Sekme("galeri"); foreach (var ad in new[] { "High Sky-1", "Flip Clock-1" })
        {
            var d = tumu.First(x => x.n == ad && x.v != null); var once = DateTime.Now; await Sec(d, null); var y = Yol(d); await Task.Delay(6000);
            s.Append("\r\nindir " + ad + ": var=" + File.Exists(y) + " boyut=" + (File.Exists(y) ? new FileInfo(y).Length : 0) + " uygulandi=" + (Ayar.Oku().video == y) + " sure=" + (DateTime.Now - once).TotalSeconds.ToString("0.0") + " mesaj=" + durum.Text);
        }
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
