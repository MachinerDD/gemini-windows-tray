$ErrorActionPreference = 'Stop'
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "未找到 .NET Framework 4.8 C# 编译器: $csc"
}

$src = Join-Path $PSScriptRoot "GeminiWindowsTray.cs"
$out = Join-Path $PSScriptRoot "GeminiWindowsTray.exe"

& $csc /nologo /target:winexe /optimize+ /platform:x64 `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    /out:$out $src

if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码: $LASTEXITCODE"
}

$item = Get-Item -LiteralPath $out
Write-Output ("编译成功: {0} ({1:N1} KB)" -f $item.FullName, ($item.Length / 1KB))
