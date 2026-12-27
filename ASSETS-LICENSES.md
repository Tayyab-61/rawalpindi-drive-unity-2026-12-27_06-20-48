# Assets & Licenses — Rawalpindi Drive (Saddar slice)

## Is package mein actually included assets
| Asset | Source | License | Attribution |
|---|---|---|---|
| `Assets/Resources/Textures/asphalt_worn.jpg` | Locally generated procedural texture (Python/PIL, is project ke liye banayi gayi) | Project ki apni asset, free use | Nahi chahiye |
| `Assets/Resources/Textures/concrete_pavement.jpg` | Locally generated procedural | Project ki apni asset | Nahi chahiye |
| `Assets/Resources/Textures/building_facade.jpg` | Locally generated procedural | Project ki apni asset | Nahi chahiye |
| `Assets/Resources/Textures/shop_shutter.jpg` | Locally generated procedural | Project ki apni asset | Nahi chahiye |
| Map data `Assets/Resources/rawalpindi_osm.json` + `MapData/rawalpindi-*.json` extracts | OpenStreetMap (Overpass API extracts: roads, building footprints, POI names/positions, place names) | ODbL | Game credits + map screen: "Map data © OpenStreetMap contributors" |
| Saaray 3D models (vehicles, buildings, rickshaw, props) | Code se procedural (VehicleFactory.cs, SaddarSlice.cs) | Project ka apna code | Nahi chahiye |
| Shop names | Kuch fictional naam; asal jagah ke naam (Rania Mall, Gakhar Plaza waghera) OpenStreetMap POI data se, koi real logo nahi | ODbL (naam/position) | Upar wali OSM attribution |

## Kyun downloaded textures nahi lagayi gayin
ambientCG aur Poly Haven dono CC0 hain (commercial use allowed, attribution
optional), lekin is build environment mein un ke direct file download links
page par exposed nahi thay aur login/paywall bypass karna allowed nahi tha.
Is liye license-safe procedural textures generate kar ke lagayi gayin. Tum
khud browser se CC0 textures download kar ke **same file naam** se replace
kar sakte ho, code khud utha lega:
- Poly Haven "Asphalt 01" (CC0, worn dirty road) — polyhaven.com par search karo, 1K JPG diffuse lo, naam `asphalt_worn.jpg` rakho.
- ambientCG asphalt/concrete materials (CC0) — ambientcg.com, 1K JPG, footpath ke liye `concrete_pavement.jpg`.
- Mobile ke liye 1K (1024px) kaafi hai; 2K sirf high-end tier par.

## Buildings / vehicles — agla step (abhi included NAHI)
- Unity Asset Store / Sketchfab: sirf wohi model lo jis ka license game use
  (commercial) clearly allow kare. Sketchfab par har model ka license alag
  hota hai (CC-BY par attribution lazmi, kuch par commercial use mana hai).
  Paid models scrape/bypass karna allowed nahi.
- CD70 / Mehran ke achay free models mushkil miltay hain. Exact realism ke
  liye proper 3D model khareedna ya Blender artist se banwana parega.
  Abhi ke Alto/CD70 code-built placeholders hain (behtar proportions, glass,
  lights, rider legs), photorealistic nahi.
- Mixamo (mixamo.com): free character animations, lekin download ke liye
  Adobe account login chahiye — is liye yahan included nahi. Bike sitting
  animation ko rider rig par adjust karna parega.
- freesound.org: har sound ka license alag hai. Sirf CC0 ya CC-BY (attribution
  ke saath) horn/engine/traffic sounds lo; account ke baghair direct download
  aksar nahi milta, is liye yahan koi sound file included nahi. Har sound ka
  naam, author, license is file mein add karna jab download karo.
