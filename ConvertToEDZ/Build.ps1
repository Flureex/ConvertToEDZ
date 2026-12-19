$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$fw  = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wm  = "C:\Windows\System32\WinMetadata"
$fac = "C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8\Facades"

if (-not (Test-Path "$root\app.ico")) { & "$root\CreateIcon.ps1" }

& "$fw\csc.exe" /nologo /optimize+ /nowarn:1701 /target:winexe `
  /out:"$root\ConvertToEDZ.exe" `
  /win32icon:"$root\app.ico" `
  "/resource:$root\app.ico,ConvertToEDZ.app.ico" `
  /r:"$fw\WPF\PresentationFramework.dll" /r:"$fw\WPF\PresentationCore.dll" /r:"$fw\WPF\WindowsBase.dll" /r:"$fw\System.Xaml.dll" `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll /r:System.Core.dll `
  /r:"$wm\Windows.Data.winmd" /r:"$wm\Windows.Storage.winmd" /r:"$wm\Windows.Foundation.winmd" /r:"$fac\System.Runtime.dll" `
  "$root\Models\FileItem.cs" "$root\Services\PdfRenderer.cs" "$root\Services\DocumentConverterService.cs" "$root\Program.cs"

if ($LASTEXITCODE -ne 0) { throw "Derleme başarısız." }
Get-Item "$root\ConvertToEDZ.exe" | Select-Object Name, Length
