[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Folder,
    [switch]$Undo
)
$ErrorActionPreference = 'Stop'
$root = (Get-Item -LiteralPath $Folder).FullName
$data = Join-Path $root 'resources\data'
if (!(Test-Path -LiteralPath (Join-Path $root 'ShinraMeter.exe') -PathType Leaf) -or
    !(Test-Path -LiteralPath (Join-Path $data 'items\items-RU.tsv') -PathType Leaf)) {
    throw 'Select the extracted ShinraMeter folder.'
}
function Get-ResourceHashes {
    $paths = [Collections.Generic.Stack[string]]::new()
    $paths.Push($data)
    while ($paths.Count) {
        $path = $paths.Pop()
        foreach ($entry in Get-ChildItem -LiteralPath $path -Force) {
            if ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Link: $entry" }
            if ($entry.PSIsContainer) { $paths.Push($entry.FullName) }
            else { Get-FileHash -LiteralPath $entry.FullName -Algorithm SHA256 }
        }
    }
}
foreach ($p in @($root,(Join-Path $root 'resources'),$data)) {
    if ((Get-Item -LiteralPath $p).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Link: $p" }
}
$before = @(Get-ResourceHashes)
$mode = if ($Undo) { '/u','/exe' } else { '/c','/exe:lzx' }
$compact = Join-Path $env:SystemRoot 'System32\compact.exe'
& $compact @mode "/s:$data" /q
$status = $LASTEXITCODE
$after = @(Get-ResourceHashes)
if (Compare-Object $before $after -Property Path,Hash) { throw 'Resource checksums changed.' }
if ($status) { throw "compact.exe returned $status. Files verified, compression may be partial." }
Write-Host "Verified $($after.Count) resource files."
& $compact "/s:$root" /q
