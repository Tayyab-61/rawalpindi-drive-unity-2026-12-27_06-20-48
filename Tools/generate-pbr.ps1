# Generate linear normal and packed metallic/occlusion/smoothness maps from the existing albedo.
Add-Type -AssemblyName System.Drawing
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$out=Join-Path $root 'Assets/Resources/PBR'
New-Item -ItemType Directory -Force $out | Out-Null
$sourceOut=Join-Path $PSScriptRoot 'PBRSource'
New-Item -ItemType Directory -Force $sourceOut | Out-Null
foreach($name in @('asphalt_worn','concrete_pavement','building_facade','shop_shutter')){
 $src=[System.Drawing.Bitmap]::new((Join-Path $root "Assets/Resources/Textures/$name.jpg"))
 $w=$src.Width;$h=$src.Height
 $normal=[System.Drawing.Bitmap]::new($w,$h)
 $packed=[System.Drawing.Bitmap]::new($w,$h)
 $roughness=[System.Drawing.Bitmap]::new($w,$h)
 $height=[double[]]::new($w*$h)
 for($y=0;$y -lt $h;$y++){for($x=0;$x -lt $w;$x++){
  $c=$src.GetPixel($x,$y); $height[$y*$w+$x]=($c.R*0.2126+$c.G*0.7152+$c.B*0.0722)/255
 }}
 for($y=0;$y -lt $h;$y++){for($x=0;$x -lt $w;$x++){
  $v=$height[$y*$w+$x]
  $dx=$height[$y*$w+(($x+1)%$w)]-$height[$y*$w+(($x+$w-1)%$w)]
  $dy=$height[(($y+1)%$h)*$w+$x]-$height[(($y+$h-1)%$h)*$w+$x]
  $nx=-$dx*3.5;$ny=$dy*3.5;$len=[Math]::Sqrt($nx*$nx+$ny*$ny+1)
  $normal.SetPixel($x,$y,[System.Drawing.Color]::FromArgb(255,[int](127.5+127.5*$nx/$len),[int](127.5+127.5*$ny/$len),[int](127.5+127.5/$len)))
  $ao=[Math]::Clamp(0.78+$v*0.35,0.0,1.0)
  $smooth=if($name -eq 'asphalt_worn'){0.22+(1-$v)*0.17}elseif($name -eq 'shop_shutter'){0.52}else{0.23}
  $metal=if($name -eq 'shop_shutter'){0.65}else{0.02}
  $packed.SetPixel($x,$y,[System.Drawing.Color]::FromArgb([int](255*$smooth),[int](255*$metal),[int](255*$ao),0))
  $r=255-[int](255*$smooth)
  $roughness.SetPixel($x,$y,[System.Drawing.Color]::FromArgb($r,$r,$r))
 }}
 $normal.Save((Join-Path $out "${name}_normal.png"),[System.Drawing.Imaging.ImageFormat]::Png)
 $packed.Save((Join-Path $out "${name}_moc.png"),[System.Drawing.Imaging.ImageFormat]::Png)
 $roughness.Save((Join-Path $sourceOut "${name}_roughness.png"),[System.Drawing.Imaging.ImageFormat]::Png)
 $src.Dispose();$normal.Dispose();$packed.Dispose();$roughness.Dispose()
 Write-Output "Generated $name $w x $h"
}
