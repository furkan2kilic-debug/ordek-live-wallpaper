# Microsoft'un WebView2 SDK DLL'lerini NuGet'ten indirir (derleme ve calistirma icin gerekli)
# Downloads Microsoft's WebView2 SDK DLLs from NuGet (needed to build and run)
param([string]$Surum = '1.0.4370.26')
$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$z = Join-Path $env:TEMP "webview2-$Surum.zip"
Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$Surum/microsoft.web.webview2.$Surum.nupkg" -OutFile $z -UseBasicParsing
Add-Type -AssemblyName System.IO.Compression.FileSystem
$a = [IO.Compression.ZipFile]::OpenRead($z)
try {
    foreach ($e in $a.Entries) {
        if ($e.FullName -eq 'lib/net462/Microsoft.Web.WebView2.Core.dll' -or $e.FullName -eq 'runtimes/win-x64/native/WebView2Loader.dll') {
            [IO.Compression.ZipFileExtensions]::ExtractToFile($e, (Join-Path $PSScriptRoot $e.Name), $true); "ok: $($e.Name)"
        }
    }
} finally { $a.Dispose(); Remove-Item $z }