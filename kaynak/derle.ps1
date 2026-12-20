# Oynatici.cs + Galeri.cs dosyalarini OrdekWallpaper.exe olarak derler (Windows'un kendi derleyicisiyle)
param([string]$Cikti = "$PSScriptRoot\..\OrdekWallpaper.exe")
& "$PSScriptRoot\dil-uret.ps1" -Sozluk "$PSScriptRoot\sozluk.tsv" -Cikti "$PSScriptRoot\Dil.cs" -AyarDosyasi ayar.json | Out-Null
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$refs = "$fw\WPF\PresentationFramework.dll", "$fw\WPF\PresentationCore.dll", "$fw\WPF\WindowsBase.dll", 'System.Xaml.dll', 'System.Net.Http.dll', 'System.Web.Extensions.dll', 'System.Core.dll', 'Microsoft.CSharp.dll', 'Microsoft.VisualBasic.dll', 'System.Windows.Forms.dll', 'System.Drawing.dll', "$PSScriptRoot\..\Microsoft.Web.WebView2.Core.dll"
& "$fw\csc.exe" /nologo /codepage:65001 /optimize+ /target:winexe /platform:x64 "/out:$Cikti" "/win32icon:$PSScriptRoot\simge.ico" "/resource:$PSScriptRoot\simge.ico,simge.ico" "/win32manifest:$PSScriptRoot\OrdekWallpaper.manifest" /nowarn:1690 ($refs | ForEach-Object { "/r:$_" }) "$PSScriptRoot\Bilgi.cs" "$PSScriptRoot\Ayar.cs" "$PSScriptRoot\Motor.cs" "$PSScriptRoot\Web.cs" "$PSScriptRoot\Oynatici.cs" "$PSScriptRoot\Galeri.cs" "$PSScriptRoot\GaleriArayuz.cs" "$PSScriptRoot\Ayarlar.cs" "$PSScriptRoot\Arsiv.cs" "$PSScriptRoot\Magaza.cs" "$PSScriptRoot\Dil.cs"
exit $LASTEXITCODE
