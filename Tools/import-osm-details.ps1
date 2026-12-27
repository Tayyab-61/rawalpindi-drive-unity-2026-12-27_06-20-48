$ErrorActionPreference='Stop'
$xml=[System.Xml.XmlDocument]::new()
$xml.Load((Join-Path $PSScriptRoot '../MapData/rawalpindi-saddar.osm'))
$nodes=@{}
foreach($n in $xml.SelectNodes('/osm/node')){
    $nodes[$n.GetAttribute('id')]=@{lat=[double]$n.GetAttribute('lat');lon=[double]$n.GetAttribute('lon')}
}
$ways=[System.Collections.Generic.List[object]]::new()
foreach($way in $xml.SelectNodes('/osm/way')){
    $tags=@{}
    foreach($tag in $way.SelectNodes('tag')){ $tags[$tag.GetAttribute('k')]=$tag.GetAttribute('v') }
    if(!$tags.ContainsKey('highway') -and !$tags.ContainsKey('building')){continue}
    $ids=@();$geometry=@()
    foreach($nd in $way.SelectNodes('nd')){
        $id=$nd.GetAttribute('ref')
        if($nodes.ContainsKey($id)){ $ids+= [long]$id; $geometry+= $nodes[$id] }
    }
    if($geometry.Count -ge 2){
        $ways.Add(@{type='way';id=[long]$way.GetAttribute('id');nodes=$ids;geometry=$geometry;tags=$tags})
    }
}
@{elements=$ways.ToArray()} | ConvertTo-Json -Depth 12 -Compress | Set-Content -Encoding UTF8 (Join-Path $PSScriptRoot '../MapData/rawalpindi-saddar-details.json')
Write-Output "Extracted $($ways.Count) ways"
