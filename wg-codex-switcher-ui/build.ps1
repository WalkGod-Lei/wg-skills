$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$dist = Join-Path $root 'dist'
$uiDist = Join-Path $dist 'ui'
$vendor = Join-Path $root 'vendor\webview2'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (!(Test-Path $csc)) {
    throw "未找到 .NET Framework 4.x 编译器 ($csc)，请确认当前为 64 位 Windows 系统。"
}

# Auto-download official Microsoft.Web.WebView2 assemblies if not present locally
$reqDlls = @(
    'Microsoft.Web.WebView2.Core.dll',
    'Microsoft.Web.WebView2.WinForms.dll',
    'WebView2Loader.dll'
)
$missing = $reqDlls | Where-Object { !(Test-Path (Join-Path $vendor $_)) }
if ($missing.Count -gt 0) {
    Write-Host "[1/3] 正在从官方 NuGet 下载 Microsoft.Web.WebView2 依赖..." -ForegroundColor Cyan
    New-Item -ItemType Directory -Force -Path $vendor | Out-Null
    $nupkgUrl = 'https://www.nuget.org/api/v2/package/Microsoft.Web.WebView2/1.0.2903.40'
    $tmpZip = Join-Path ([System.IO.Path]::GetTempPath()) ("webview2-" + [Guid]::NewGuid().ToString('N') + ".zip")
    $tmpExtract = Join-Path ([System.IO.Path]::GetTempPath()) ("webview2-ext-" + [Guid]::NewGuid().ToString('N'))
    try {
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -Uri $nupkgUrl -OutFile $tmpZip -UseBasicParsing
        Expand-Archive -Path $tmpZip -DestinationPath $tmpExtract -Force
        Copy-Item (Join-Path $tmpExtract 'lib\net462\Microsoft.Web.WebView2.Core.dll') $vendor -Force
        Copy-Item (Join-Path $tmpExtract 'lib\net462\Microsoft.Web.WebView2.WinForms.dll') $vendor -Force
        Copy-Item (Join-Path $tmpExtract 'runtimes\win-x64\native\WebView2Loader.dll') $vendor -Force
    } finally {
        Remove-Item $tmpZip -Force -ErrorAction SilentlyContinue
        Remove-Item $tmpExtract -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Write-Host "[2/3] 正在准备输出目录与 UI 资源..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $dist | Out-Null
New-Item -ItemType Directory -Force -Path $uiDist | Out-Null

foreach ($dll in $reqDlls) {
    Copy-Item (Join-Path $vendor $dll) $dist -Force
}
Copy-Item (Join-Path $root 'ui\index.html') (Join-Path $uiDist 'index.html') -Force

Write-Host "[3/3] 正在编译原生 64 位 CodexSwitcherUI.exe..." -ForegroundColor Cyan
$outExe = Join-Path $dist 'CodexSwitcherUI.exe'
$srcFile = Join-Path $root 'src\Program.cs'

& $csc /nologo /target:winexe /platform:x64 /optimize+ `
  /out:$outExe `
  /r:System.dll `
  /r:System.Core.dll `
  /r:System.Drawing.dll `
  /r:System.Windows.Forms.dll `
  /r:System.Web.Extensions.dll `
  /r:"$dist\Microsoft.Web.WebView2.Core.dll" `
  /r:"$dist\Microsoft.Web.WebView2.WinForms.dll" `
  $srcFile

if ($LASTEXITCODE -ne 0) { throw "编译失败，退出码：$LASTEXITCODE" }
Write-Host "BUILD OK -> $outExe" -ForegroundColor Green
Get-Item $outExe | Select-Object FullName, Length, LastWriteTime
