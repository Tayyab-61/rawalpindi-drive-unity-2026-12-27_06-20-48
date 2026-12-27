$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$files=@(
    'Assets/Editor/BuiltinShaderAssets.cs',
    'Assets/Editor/GraphicsValidation.cs',
    'Assets/Editor/PbrTextureImporter.cs',
    'Assets/Scripts/Bootstrap.cs',
    'Assets/Scripts/CinematicRenderer.cs',
    'Assets/Scripts/GameManager.cs',
    'Assets/Scripts/GraphicsControls.cs',
    'Assets/Scripts/HUD.cs',
    'Assets/Scripts/OsmCityBuilder.cs',
    'Assets/Scripts/PlanarRoadReflection.cs',
    'Assets/Scripts/RoadsideInstances.cs',
    'Assets/Scripts/StreetLightPool.cs',
    'Assets/Scripts/TargetBeacon.cs',
    'Assets/Scripts/TrafficAI.cs',
    'Assets/Scripts/TrafficInstanceRenderer.cs',
    'Assets/Scripts/VehicleFactory.cs',
    'Assets/Scripts/VehicleLighting.cs',
    'Assets/Resources/Rendering/Cinematic.shader',
    'Assets/Resources/Rendering/FogBeam.shader',
    'Assets/Resources/Rendering/WetReflection.shader',
    'Tools/generate-pbr.ps1',
    'Tools/validate-d3d-shaders.ps1',
    'Tools/export-graphics-source.ps1'
)
$doc=[System.Text.StringBuilder]::new()
[void]$doc.AppendLine('# Graphics upgrade source')
[void]$doc.AppendLine()
[void]$doc.AppendLine('Complete source files as exported from the project. Unity materials, textures, metadata and player settings are stored in their native asset formats.')
foreach($file in $files){
    $language=if($file.EndsWith('.cs')){'csharp'}elseif($file.EndsWith('.shader')){'hlsl'}else{'powershell'}
    [void]$doc.AppendLine()
    [void]$doc.AppendLine("## $file")
    [void]$doc.AppendLine()
    [void]$doc.AppendLine("~~~$language")
    [void]$doc.AppendLine([System.IO.File]::ReadAllText((Join-Path $root $file)).TrimEnd())
    [void]$doc.AppendLine('~~~')
}
[System.IO.File]::WriteAllText((Join-Path $root 'GRAPHICS-CHANGED-SOURCE.md'),$doc.ToString(),[System.Text.UTF8Encoding]::new($false))
