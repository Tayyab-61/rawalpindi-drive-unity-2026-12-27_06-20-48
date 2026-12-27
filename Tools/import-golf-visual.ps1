param([Parameter(Mandatory=$true)][string]$DemoPackage)
# Imports only the visual dependencies of the BxB Studio demo's empty Golf prefab.
# The input is dev.bxbstudio.mvc.getting-started-demo.unitypackage, nested in MVC.
$ErrorActionPreference='Stop'
$file=(Resolve-Path -LiteralPath $DemoPackage).Path
$root=Split-Path $PSScriptRoot -Parent
function Open-Archive([string]$path) {
    $stream=[IO.File]::OpenRead($path)
    $gzip=[IO.Compression.GZipStream]::new($stream,[IO.Compression.CompressionMode]::Decompress)
    return [System.Formats.Tar.TarReader]::new($gzip)
}
$paths=@{}
$reader=Open-Archive $file
try {
    while($entry=$reader.GetNextEntry()){
        if($entry.Name -match '^([0-9a-f]{32})/pathname$'){
            $id=$Matches[1]; $text=[IO.StreamReader]::new($entry.DataStream).ReadToEnd()
            $paths[$id]=($text -replace '[\r\n]00$','').Trim()
        }
    }
} finally { $reader.Dispose() }
$rootId=($paths.GetEnumerator() | Where-Object {$_.Value -like '*/2019 VW Golf MK7 GTI - Empty.prefab'}).Key
if(!$rootId){ throw 'Golf visual prefab was not found in the demo package.' }
$textIds=@{}
foreach($pair in $paths.GetEnumerator()){
    if($pair.Value -match '[.](prefab|mat)$'){ $textIds[$pair.Key]=$true }
}
$texts=@{}
$reader=Open-Archive $file
try {
    while($entry=$reader.GetNextEntry()){
        if($entry.Name -match '^([0-9a-f]{32})/asset$'){
            $id=$Matches[1]
            if($textIds.ContainsKey($id)){ $texts[$id]=[IO.StreamReader]::new($entry.DataStream).ReadToEnd() }
        }
    }
} finally { $reader.Dispose() }
$needed=@{}; $queue=[Collections.Generic.Queue[string]]::new(); $queue.Enqueue($rootId)
while($queue.Count){
    $id=$queue.Dequeue()
    if($needed.ContainsKey($id)){ continue }
    $needed[$id]=$true
    if(!$texts.ContainsKey($id)){ continue }
    foreach($match in [regex]::Matches($texts[$id],'guid: ([0-9a-f]{32})')){
        $dep=$match.Groups[1].Value
        if($paths.ContainsKey($dep) -and $paths[$dep] -match '[.](prefab|mesh|fbx|mat|png|jpg|jpeg|tga|psd|exr|asset)$'){
            $queue.Enqueue($dep)
        }
    }
}
$destinations=@{}
foreach($id in $needed.Keys){
    $original=$paths[$id]
    if($id -eq $rootId){ $relative='Assets/Resources/VehicleVisuals/VW Golf MK7 GTI.prefab' }
    else {
        $prefix='Assets/BxB Studio/MVC Getting Started/'
        if(!$original.StartsWith($prefix)){ throw "Unexpected asset path $original" }
        $relative='Assets/ImportedCars/MVC/'+$original.Substring($prefix.Length)
    }
    $dest=[IO.Path]::GetFullPath((Join-Path $root $relative))
    if(!$dest.StartsWith((Join-Path $root 'Assets')+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){
        throw "Invalid destination $dest"
    }
    if((Test-Path -LiteralPath $dest) -or (Test-Path -LiteralPath "$dest.meta")){
        throw "Destination already exists: $dest"
    }
    $destinations[$id]=$dest
}
$written=@{}
$reader=Open-Archive $file
try {
    while($entry=$reader.GetNextEntry()){
        if($entry.Name -notmatch '^([0-9a-f]{32})/(asset|asset.meta)$'){ continue }
        $id=$Matches[1]; $kind=$Matches[2]
        if(!$destinations.ContainsKey($id)){ continue }
        $dest=$destinations[$id]+$(if($kind -eq 'asset.meta'){'.meta'}else{''})
        [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($dest)) | Out-Null
        $output=[IO.File]::Create($dest)
        try { $entry.DataStream.CopyTo($output) } finally { $output.Dispose() }
        $written["$id/$kind"]=$true
    }
} finally { $reader.Dispose() }
foreach($id in $needed.Keys){
    if(!$written.ContainsKey("$id/asset") -or !$written.ContainsKey("$id/asset.meta")){
        throw "Incomplete archive entry $id"
    }
    if($destinations[$id].EndsWith('.mat') -or $destinations[$id].EndsWith('.prefab')){
        # Remove the old render-pipeline inspector subasset, which references
        # an editor script that is not part of this Built-in project.
        $path=$destinations[$id]
        $yaml=[IO.File]::ReadAllText($path)
        if($destinations[$id].EndsWith('.mat')){
            $yaml=[regex]::Replace($yaml,'(?ms)^--- !u!114 &-?\d+.*?(?=^--- !u!|\z)','')
        }
        $yaml=[regex]::Replace($yaml,'(?m)(m_(?:Texture|Material): )\{fileID: \d+, guid: ([0-9a-f]{32}), type: \d+\}',{
            param($match)
            $guid=$match.Groups[2].Value
            if(!$needed.ContainsKey($guid) -and !$guid.StartsWith('0000000000000000')){
                return $match.Groups[1].Value+'{fileID: 0}'
            }
            return $match.Value
        })
        [IO.File]::WriteAllText($path,$yaml,[Text.UTF8Encoding]::new($false))
    }
}
Write-Output "Imported $($needed.Count) visual assets for VW Golf MK7 GTI."
