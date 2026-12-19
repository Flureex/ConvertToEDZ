$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$fw = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"

if (-not (Test-Path "$root\app_edzo.ico")) { & "$root\CreateEdzoIcon.ps1" }

& "$fw\csc.exe" /nologo /optimize+ /target:winexe `
  /out:"$root\ConvertToEDZO.exe" `
  /win32icon:"$root\app_edzo.ico" `
  "/resource:$root\app_edzo.ico,ConvertToEDZO.app_edzo.ico" `
  /r:"$fw\WPF\PresentationFramework.dll" /r:"$fw\WPF\PresentationCore.dll" /r:"$fw\WPF\WindowsBase.dll" /r:"$fw\System.Xaml.dll" `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:Microsoft.CSharp.dll /r:System.Core.dll `
  "$root\Models\MediaTaskItem.cs" "$root\Services\MediaConverterService.cs" "$root\Program.cs"

if ($LASTEXITCODE -ne 0) { throw "Derleme başarısız." }
Get-Item "$root\ConvertToEDZO.exe" | Select-Object Name, Length
