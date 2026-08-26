param(
    [string]$Configuration = "Release"
)

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpfLib = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$refs = "PresentationFramework.dll,PresentationCore.dll,WindowsBase.dll,System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Xaml.dll,Microsoft.VisualBasic.dll"
$src = "C:\Users\ADMIN\.gemini\antigravity\scratch\QuickJPG\QuickJPG.cs"
$asm = "C:\Users\ADMIN\.gemini\antigravity\scratch\QuickJPG\AssemblyInfo.cs"
$ico = "C:\Users\ADMIN\.gemini\antigravity\scratch\QuickJPG\app.ico"

if ($Configuration -eq "Release") {
    $outDir = "C:\Users\ADMIN\.gemini\antigravity\scratch\QuickJPG\Release"
    if (!(Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir -Force }
    $out = Join-Path $outDir "QuickJPG.exe"
    
    Write-Host "Building Optimized Release binary: $out" -ForegroundColor Cyan
    & $csc /target:winexe /optimize+ /debug- /win32icon:$ico /lib:$wpfLib /reference:$refs /out:$out $src $asm
} else {
    $out = "C:\Users\ADMIN\.gemini\antigravity\scratch\QuickJPG\QuickJPG.exe"
    Write-Host "Building Debug binary: $out" -ForegroundColor Cyan
    & $csc /target:winexe /lib:$wpfLib /reference:$refs /out:$out $src
}

if ($LASTEXITCODE -eq 0) {
    Write-Host "Build Succeeded -> $out" -ForegroundColor Green
} else {
    Write-Host "Build Failed" -ForegroundColor Red
}
