<p align="center">
  <img src="docs/logo.png" width="128" alt="Ördek Live Wallpaper logosu">
</p>

<h1 align="center">Ördek Live Wallpaper</h1>

<p align="center">
  Windows 10/11'de masaüstü simgelerinin arkasında video, web ve resim duvar kağıtları, cam görünümlü bir galeriyle
</p>

<p align="center">
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6?logo=windows&logoColor=white" alt="Platform">
  <img src="https://img.shields.io/badge/.NET%20Framework-4.8-512BD4" alt=".NET Framework 4.8">
  <img src="https://img.shields.io/badge/lisans-MIT-2ea44f" alt="MIT lisansı">
  <img src="https://img.shields.io/badge/diller-T%C3%BCrk%C3%A7e%20%7C%20English-orange" alt="Türkçe | English">
</p>

<p align="center">
  <a href="README.md">🇬🇧 English</a> · <b>Türkçe</b>
</p>

---

## Ekran görüntüleri

<p align="center">
  <img src="docs/gallery.png" alt="Hareketli duvar kağıtları"><br>
  <sub>Hareketli duvar kağıtları: bütün video kaynakları tek galeride; ortak kategoriler, arama, favoriler ve önizleme paneli</sub>
</p>

<p align="center">
  <img src="docs/static.png" alt="Düz duvar kağıtları"><br>
  <sub>Wallhaven'dan düz duvar kağıtları, hızlı filtrelerle</sub>
</p>

<p align="center">
  <img src="docs/settings.png" width="720" alt="Ayarlar"><br>
  <sub>Ayarlar</sub>
</p>

<sub>Görüntüler programın İngilizce arayüzünden alındı; Türkçe arayüz aynı düzende.</sub>

## Özellikler

**🎬 Oynatma**
- Videolar donanım hızlandırmalı olarak Windows Media Foundation ile oynar
- Web duvar kağıtları (HTML, `.webm`, `.gif`) ve resimler WebView2 ile çalışır; WebView2 yalnızca gerektiğinde açılır
- Parçalı "DASH" MP4'ler, [ffmpeg](https://ffmpeg.org) kuruluysa kayıpsız dönüştürülür (`winget install Gyan.FFmpeg`)

**🖼️ Galeri**
- Windows 11'de cam görünümlü pencere (Acrylic), yan menü, pencereye göre dolan kart ızgarası ve masaüstünde ne olduğunu da gösteren önizleme paneli
- Birden çok ücretsiz video kaynağını tek listede birleştiren **Hareketli** sekmesi: ortak kategoriler ve tek arama kutusu (Türkçe aramalar İngilizceye çevrilir)
- Videolar en fazla 1080p
- [Wallhaven](https://wallhaven.cc)'dan yüksek çözünürlüklü resimlerle **Düz** sekmesi (yalnızca güvenli içerik, en az 1920×1080, 16:9 ve 16:10); Anime, Manzara, Uzay, Arabalar gibi hızlı filtreler
- Beğendiğin duvar kağıdını yıldızla **Favoriler**'e ekle
- İsteğe bağlı: Ayarlar'a kendi ücretsiz Pixabay anahtarını girersen Pixabay videoları da eklenir
- **İndirilenler** sekmesi; silinen dosyalar Geri Dönüşüm Kutusu'na gider
- Kendi video, resim, GIF ya da HTML sayfan için **Bilgisayardan ekle…**

**⚙️ Ayarlar**
- Tam ekranda duraklat (oyun modu): oynatıcı 4 saniye sonra bellekten çıkar
- Pencereler masaüstünü örtünce: oynamaya devam et, örtülünce duraklat, başka pencere öndeyken duraklat ya da FPS'yi düşür (web duvar kağıtları)
- Pildeyken duraklat
- Ölçekleme: doldur, sığdır, uzat, ortala
- Duvar kağıdı sesi ve ses düzeyi, tam ekranda sesi kıs
- Birden çok monitör: seçili tek monitör, her monitöre ayrı duvar kağıdı ya da hepsine yayılan tek duvar kağıdı
- İndirilenler arasında slayt gösterisi (5 dakikadan 1 güne, istersen karışık)
- Windows ile başlat (yalnızca tepside)
- İndirilen her duvar kağıdının masaüstündeki "Görsel Arşiv" klasörüne kopyası (isteğe bağlı)

**🧭 Tepsi menüsü**: aç, duraklat/devam et, sesi kapat/aç, sonraki duvar kağıdı, çıkış.

**📱 PhoneBox ile telefon eşleme (isteğe bağlı)**: [aşağıya](#phonebox-eşleme) bak.

## Kurulum

1. [Son sürümden](https://github.com/furkan2kilic-debug/ordek-live-wallpaper/releases/latest) **`OrdekLiveWallpaper-v1.1.0-win-x64.zip`** dosyasını indir.
2. İstediğin bir klasöre çıkar (örneğin `Belgeler\Ordek Live Wallpaper`). İki WebView2 DLL'i exe'nin yanında kalmalı. Ayarlar ve indirilen duvar kağıtları bu klasöre kaydedilir.
3. `OrdekWallpaper.exe`'yi çalıştır: galeri açılır, bir duvar kağıdı seçip **İndir ve kullan**'a bas.

Windows 10 ya da 11 gerekir (.NET Framework 4.8 Windows'ta zaten var). Exe dijital olarak imzalı olmadığı için Windows SmartScreen ilk açılışta uyarabilir: **Ek bilgi → Yine de çalıştır**'a tıkla.

Web duvar kağıtları için [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) gerekir; Windows 11'de zaten yüklüdür.

## Kaynaktan derleme

C# 5 (.NET Framework 4.8, WinForms + WPF) ile yazıldı ve Windows'la gelen derleyiciyle (`csc.exe`) derlenir. Visual Studio ya da SDK gerekmez.

```powershell
git clone https://github.com/furkan2kilic-debug/ordek-live-wallpaper.git
cd ordek-live-wallpaper
# 1. Microsoft'un WebView2 SDK DLL'lerini NuGet'ten indir
powershell -ExecutionPolicy Bypass -File webview2-indir.ps1
# 2. OrdekWallpaper.exe'yi repo klasörüne derle
powershell -ExecutionPolicy Bypass -File kaynak\derle.ps1
.\OrdekWallpaper.exe
```

## Kullanım

- `OrdekWallpaper.exe` oynatıcıyı başlatır ve galeriyi açar.
- `OrdekWallpaper.exe --gizli` yalnızca oynatıcıyı tepside başlatır ("Windows ile başlat" bunu kullanır).
- Galeride bir duvar kağıdı seç ve **İndir ve kullan**'a bas.

## PhoneBox eşleme

Ördek Live Wallpaper, telefonu bilgisayara ek ekran yapan **PhoneBox** ile birlikte çalışır. [`phonebox/esle.js`](phonebox/esle.js) o anki duvar kağıdını PhoneBox'ın telefon ekranına gönderir; telefon masaüstüyle aynı görünür:

- Önce ilk kare hemen gider, ardından sessiz, hareketli bir WebP döngüsü gelir (en fazla ilk 14 saniye, 960×540, 4 MB'tan küçük).
- Resimler ve GIF'ler olduğu gibi gider; web duvar kağıtlarının o anki karesi durağan resim olarak gönderilir.
- Dönüştürülenler önbellekte tutulur, aynı duvar kağıdına dönünce anında gider.
- Yalnızca PhoneBox'ın `127.0.0.1:8765` adresindeki yerel API'siyle konuşur. Bilgisayarın dışına hiçbir şey çıkmaz.

[Node.js](https://nodejs.org) ve Google Chrome gerekir (video, görünmez bir Chrome ile çözülür). [Ördek Dock](https://github.com/furkan2kilic-debug/ordek-dock), duvar kağıdı her değiştiğinde bunu kendiliğinden çalıştırır (Ayarlar → PhoneBox). İstersen elle de çalıştırabilirsin:

```powershell
node phonebox\esle.js
```

Ayarları repo klasöründeki `ayar.json`'dan okur; başka bir yol için `ORDEK_AYAR` ortam değişkenini kullan.

## Dil

Türkçe ve İngilizce hazır gelir. **Ayarlar → Dil** bölümünden değiştirebilirsin; **Otomatik** Windows'un dilini izler. Uygulamak için **Şimdi yeniden başlat**'a bas.

Kaynakta arayüz metinleri Türkçe yazılır ve `L.T("...")` ile sarılır. Çeviriler [`kaynak/sozluk.tsv`](kaynak/sozluk.tsv) dosyasında, her metin için bir `Türkçe<TAB>English` satırı olarak durur.

## Gizlilik

- Telemetri, hesap ya da reklam yok.
- Ağ istekleri yalnızca gezdiğin ve indirdiğin duvar kağıdı kaynaklarına ve galeri dizini için GitHub API'sine gider.
- Ayarların (isteğe bağlı Pixabay anahtarı dahil) exe'nin yanındaki `ayar.json` dosyasında kalır.

## Teşekkürler

Teşekkürler:

- Duvar kağıdının eşlendiği **PhoneBox**'a: bu düzenin telefon tarafı onun sayesinde var.
- Galerinin büyük kısmını oluşturan [Sucrose](https://github.com/Taiizor/Sucrose) ve [duvar kağıdı mağazasına](https://github.com/Taiizor/Store).
- Ücretsiz duvar kağıtları, videoları ve resimleri için [MoeWalls](https://moewalls.com), [MotionBGs](https://motionbgs.com), [Pixabay](https://pixabay.com) ve [Wallhaven](https://wallhaven.cc)'a. Pixabay API koşulları gereği galeride bir **Kaynaklar** notu gösterilir.
- Microsoft [WebView2](https://developer.microsoft.com/microsoft-edge/webview2/) ve [FFmpeg](https://ffmpeg.org)'e.

## Yasal uyarı

Ördek Live Wallpaper hiçbir duvar kağıdını barındırmaz ya da yeniden dağıtmaz. Duvar kağıtlarını sen üçüncü taraf sitelerden indirirsin; bunlar yaratıcılarının ve hak sahiplerinin malıdır, her kaynağın koşullarına uymak senin sorumluluğundadır. Bu proje bu sitelerle ya da PhoneBox'la bağlantılı değildir. Yetişkin içerik varsayılan olarak gizlidir.

## Lisans

[MIT](LICENSE)
