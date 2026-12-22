$ErrorActionPreference='Stop'
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf=Join-Path $framework 'WPF'
$buildArgs=@('/nologo','/codepage:65001','/target:winexe','/platform:x64','/optimize+',('/out:'+(Join-Path $PSScriptRoot 'Abyssal-Souls-Installer-V4.1.exe')),('/win32icon:'+(Join-Path $PSScriptRoot 'app.ico')),('/win32manifest:'+(Join-Path $PSScriptRoot 'app.manifest')))
foreach($dll in @('PresentationCore','PresentationFramework','WindowsBase')){$buildArgs+=('/r:'+(Join-Path $wpf ($dll+'.dll')))}
foreach($dll in @('System.Management','System.Xaml','System.Web.Extensions','System.Windows.Forms','System.Drawing','System.IO.Compression','System.IO.Compression.FileSystem')){$buildArgs+=('/r:'+ $dll+'.dll')}
foreach($resource in @('catalog.json','mmc.json','public.xml','View.xaml','banner.png','veil.png','glyphs.png','bootstrap.json','release.as')){$buildArgs+=('/resource:'+(Join-Path $PSScriptRoot $resource)+','+$resource)}
$buildArgs+=(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'Souls') -Filter '*.cs' -Exclude MainWin.cs,MainWinCompletion.cs,LowSpec.cs).FullName
$buildArgs+=(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'Properties') -Filter '*.cs' -Exclude MainWin.cs,MainWinCompletion.cs,LowSpec.cs).FullName
& (Join-Path $framework 'csc.exe') @buildArgs
if($LASTEXITCODE -ne 0){throw 'A compilação falhou.'}
Write-Output 'Compilação concluída.'
