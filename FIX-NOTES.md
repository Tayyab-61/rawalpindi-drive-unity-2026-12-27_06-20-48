# FIX-NOTES — Unity 6.7 (6000.7.1f1) fixed version

Tayyab, purani file Unity 2022.3 ke hisab se thi, is liye tumhare Unity 6.7
editor mein boht errors aye. Is version mein wo sab fix kar diye hain.

## Kya errors thay aur kya fix hua
1. **Editor version mismatch:** ProjectVersion 2022.3.40f1 tha, Hub missing
   version bolta tha. Ab **6000.7.1f1** hai, seedha khulega.
2. **Packages purane thay:** ugui 1.0.0 Unity 6 mein resolve error deta tha,
   ab **ugui 2.0.0** hai. URP/TextMeshPro package hai hi nahi (code legacy
   Text use karta hai), is liye un ka error bhi nahi ayega.
3. **Missing modules:** ParticleSystem aur WheelCollider walay modules
   (particlesystem, vehicles) manifest mein nahi thay, ye compile errors ki
   bari wajah thay. Ab saaray zaroori modules shamil hain.
4. **Purani physics APIs:** `rb.velocity`, `rb.drag`, `rb.angularDrag`
   Unity 6 mein obsolete hain. Ab `linearVelocity`, `linearDamping`,
   `angularDamping` use hote hain.
5. **FindObjectOfType** obsolete tha, ab `FindFirstObjectByType` hai.
6. **Font:** Unity 6 mein `Arial.ttf` builtin font hata diya gaya hai, ab
   `LegacyRuntime.ttf` use hota hai (UI text nazar ayega).
7. **Legacy Input:** Unity 6 mein default sirf naya Input System hota hai,
   jis se keyboard/touch input runtime par fail hota tha. Ab Setup Scene
   menu khud Active Input Handling ko **Both** par set kar deta hai.
8. **Android settings APIs:** purane BuildTargetGroup walay tareeqay aur
   API 24 (Unity 6 support nahi karta) hata diye. Ab NamedBuildTarget aur
   min SDK 26 hai.
9. **Shader fallback:** Standard shader na mile to URP Lit fallback hai,
   pink materials ka risk kam ho gaya.

## Ab tumhein kya karna hai (exact steps)
1. Purana extracted folder **delete** kar do (purani files mix na hon).
2. Nayi zip extract karo.
3. Unity Hub > Import projects > extracted folder select karo
   (wo folder jis ke andar `Assets` hai).
4. Editor version **6000.7.1f1 LTS** select kar ke project Open karo.
   Pehli dafa import mein kuch minute lag sakte hain.
5. Editor khul jaye to upar menu: **RawalpindiDrive > Setup Scene**.
6. **Play** dabao. Vehicle select karo, WASD se drive karo, Space handbrake.
7. Agar Play par keyboard input na chale to Editor band kar ke dobara kholo
   (input setting restart par apply hoti hai), phir Play dabao.

## Agar phir bhi error aye
Console window (Window > General > Console) kholo, **sab se pehle red error**
ki photo bhej do. Pehla error fix ho to baqi aksar khud khatam ho jate hain.
Note: ye fix code audit par based hai, mere paas Unity Editor nahi hai is
liye compile yahan test nahi ho saka — tumhara Console screenshot hi final
confirmation hoga.


## Dobara audit (27 Dec 2026) — mazeed fixes
Tayyab ke kehne par poora project dobara check kiya gaya. Upar walay fixes ke
ilawa ye mile aur fix hue:
10. **Shop/area sign boards invisible ho sakte thay:** CityGenerator ke
    TextMesh signs par font assign nahi tha. Unity 6 mein font na ho to text
    nazar hi nahi aata. Ab LegacyRuntime font assign hota hai.
11. **Input setting save nahi hoti thi:** Setup Scene ab AssetDatabase.SaveAssets
    karta hai, aur agar setting abhi change hui ho to dialog saaf bolta hai ke
    Editor restart kar ke Main.unity kholo, phir Play dabao.
12. **Null-reference guards:** PassengerSystem/CityGenerator mein road data ya
    areas missing hon to crash ki jagah safe return hai.
13. **Traffic cars ke compound colliders** hata diye (sirf root collider),
    aur zero-direction par LookRotation error ka guard lagaya.
14. **Marker material** par `_Surface` property sirf tab set hoti hai jab
    shader mein mojood ho (Built-in Standard mein nahi hoti).
15. **README mein min SDK 24 ghalat likha tha**, ab 26 hai (code se match).
16. Project folder ke andar pari **purani zip hata di** taake confusion na ho.
17. **New Project / Universal 3D wali ghalti** README ke sab se upar warning
    mein likh di: Add project from disk se `rawalpindi-drive-unity` folder
    select karna hai.

Checks: saari 19 C# files manual parhi gayin, duplicate type names nahi,
obsolete APIs (velocity/drag/FindObjectOfType/Arial) nahi, JSON valid
(15 roads, 11 areas, fields code se match), 4 textures mojood aur sahi
Resources paths par referenced, manifest JSON valid, ProjectVersion
6000.7.1f1. Unity Editor is machine par nahi hai, is liye compile/Play
test yahan nahi ho saka — final confirmation tumhare PC par Play dabane
se hogi. Error aye to Console ke sab se pehle red error ki photo bhej do.

## Play screenshot fixes + har angle audit (27 Dec 2026, fixed2)
Tayyab ki asal Play screenshot dekh kar fix kiya: roads/shop panels bright
pink thay, gaari building ke saath phansi spawn hoti thi, sign/plate text
ulta tha, HUD overlap tha. Phir har system ka code-audit playtest kiya.
**Sach baat:** ye code-audit verification hai, asal Unity Play test nahi
(is machine par Unity nahi). Final confirmation Tayyab ke PC par Play se hogi.

### Screenshot walay fixes
1. **Pink/magenta materials:** MatHelper ab render pipeline dekh kar shader
   chunta hai — URP project mein pehle `Universal Render Pipeline/Lit`,
   Built-in mein `Standard`, phir Unlit/Sprites fallback. Pehle Standard
   pehle try hota tha jo URP mein pink deta hai. Texture dono properties
   par set hoti hai (URP `_BaseMap`, Built-in `_MainTex`) scale ke saath,
   is liye asphalt/shutter/facade textures asal mein lagti hain. Sign board/
   headlight emissive ab Unlit shader par hai (keyword strip se pink nahi).
   Passenger marker transparent Sprites material par hai. Saaray material
   creation sites ek hi helper se guzarte hain (grep se verify).
2. **Spawn phansa hua:** purana fixed spawn Mall Road centre se 15.4m side
   par tha, yani building ke andar. Ab spawn Mall Road segment ki left lane
   mein candidate points physics-check kar ke chunta hai jahan building/
   parked car/prop collider na ho, speed breaker se door, road ki direction
   mein munh. Camera default **Chase** hai (Front nahi), spawn par snap
   hota hai, aur deewar raycast se camera building mein clip nahi hota.
3. **Ulta text:** TextMesh -Z side se readable hota hai. Shop sign boards
   (City + Saddar), area billboard aur front number plate ki rotation fix
   ki, ab road se seedha parha jayega.
4. **HUD overlap:** HANDBRAKE do lines mein, speedometer us ke upar alag
   jagah, steering wheel 420 se 320 size, buttons chhote/tidy, CanvasScaler
   match 0.5 taake 16:9, 16:10 aur mobile aspect sab par fit ho.
5. **RESET CAR button:** screen par orange RESET CAR button (HORN ke saath)
   + R key. Gaari seedhi kar ke qareeb tareen road ki left lane centre par,
   velocity zero, road direction mein munh. Bike/car dono par, active ride
   cancel nahi hoti.

### Har angle audit — test area aur result (code-audit)
- **Vehicle select (4 bikes + 4 cars):** buttons 16:10 par fit, locked
  price/cash check, unlock save. PASS (code).
- **Spawn/camera har vehicle:** lane spawn + chase snap + collision pull-in;
  Front/Hood/Cockpit C key aur CAM button se. PASS (code).
- **Keyboard controls:** WASD/arrows, Space, R reset, C camera, H horn;
  legacy Input Both setting Setup Scene set karta hai. PASS (code).
- **Touch controls:** GAS/BRAKE/HAND BRAKE hold buttons, steering wheel
  drag + spring return, BUTTONS/TILT scheme save. PASS (code).
- **GO ONLINE ride flow:** offer ab player ke qareeb (pickup 140-420m,
  destination 260-750m, road segment par interpolated point — pehle random
  waypoint 684m+ padta tha), Counter +20%, Accept, yellow pickup marker,
  passenger collider hataya taake gaari phanse na, green destination,
  earnings/XP/rating save, marker dobara show hota hai. PASS (code).
- **Traffic AI:** ab road segments par left lane mein chalte hain, player
  saamne ho to slow, segment end par mudte/naya segment lete hain. Pehle
  random point ki taraf buildings ke andar se guzarte thay. PASS (code).
- **Speed breakers/potholes:** Saddar striped breakers collider ke saath,
  suspension travel lambi; pothole sirf visual hai (physics bump nahi). PASS.
- **Bike physics:** FreezeRotationZ world-axis bug hataya (heading par ghalat
  axis rokta tha), upright torque balance lagaya. Gear shift cooldown lagaya
  taake gear upar-neeche oscillate na kare (car + bike). PASS (code).
- **Save/load:** cash/XP/rating (default rating ab 4.5)/unlocks/control
  scheme PlayerPrefs. PASS (code).
- **Day/night:** ambient trilight sahi update hota hai, raat ko bhi minimum
  roshni rehti hai taake game andheri na ho. PASS (code).
- **Sound:** tone clips cache (har beep par allocation band). PASS (code).
- **Performance:** material cache (har box ka alag material band), detail
  parts shadow cast nahi karte, city density thodi kam (dashes/buildings/
  kerb segments), shadow distance 160 + 2 cascades. Sheher takreeban
  5-7 hazaar objects hai — PC theek, kamzor phone par Quality kam karna
  par sakta hai. PARTIAL — asal FPS phone par test hoga.
- **Android settings:** menu se package name, IL2CPP, ARM64, min SDK 26,
  AAB, landscape lock. Keystore Tayyab ko khud banana hai. PASS (code).

### Retest steps (exact)
1. Unity band karo. Purana extract kiya hua `rawalpindi-drive-unity`
   folder **delete** karo (warna purani files mix hongi).
2. `rawalpindi-drive-unity-fixed2.zip` extract karo.
3. Unity Hub > Projects > **Add project from disk** > naya
   `rawalpindi-drive-unity` folder select karo.
4. Agar Unity purana Library cache use kare aur pink phir bhi aye, to
   project band kar ke us folder ke andar **`Library` folder delete** karo,
   phir project dobara kholo (Unity dobara import karega, kuch minute lagenge).
5. Menu **RawalpindiDrive > Setup Scene**, zaroorat paray to Editor restart,
   `Assets/Scenes/Main.unity` kholo, **Play** dabao.

## Real Rawalpindi map upgrade (27 Dec 2026)
Tayyab ki request: roads bilkul real Rawalpindi jaisi, side buildings, road
names aur distances real, speed breakers realistic, real physics, traffic
zyada aur realistic, aur gaari/bike road se bahar na ja sakay (virtual
barrier). Best method jo bade driving games (GTA / Bus Simulator Indonesia)
use karte hain wohi lagaya: invisible boundary colliders + OSM road graph.

1. **Virtual barriers (gaari road se bahar nahi jayegi):** har road ke dono
   kinaron ke bilkul bahar invisible colliders hain. 163 km roads par 11,824
   barrier chunks pehle se calculate hote hain, lekin sirf player ke 230 m
   ke andar walay 440 pooled colliders active hote hain (mobile FPS ke liye).
   Junctions par crossing road ki width jitni opening chhodi hai taake turn
   hamesha ho sakay, aur jo chunk kisi doosri road ko cross kare wo skip ho
   jata hai. Barrier apni physics layer par hai: player takrata hai, traffic
   AI aur ride markers ignore karte hain. Agar physics glitch se gaari phir
   bhi road se door chali jaye to safety net khud RESET CAR kar deta hai.
2. **Real road names:** OSM names walay street sign boards ab dono taraf se
   parhay ja sakte hain, zyada boards (240 tak, Murree Road, Kashmir Road,
   Liaqat Road waghera asal naam). HUD par upar current road ka asal naam
   bhi aata hai.
3. **Real distances:** world scale 1 unit = 1 metre hai (lat/lng conversion
   metres mein hai, worldScale=1). GPS distance asal route metres/km mein
   hai, 1000 m se zyada ho to km mein dikhta hai. Saddar ke paas green
   distance board hai jis par Raja Bazaar, Railway Station, Liaquat Bagh aur
   Committee Chowk ki asal route distances likhi hain.
4. **Side buildings:** dono taraf continuous frontage, road ki direction mein
   aligned, footpath ke peeche. Saddar ke 1.9 km andar har 16.5 m par
   building, shopfront shutter, rang-biranga sign board, awning, AC unit,
   chhat par paani ki tanki, kuch par fictional shop naam (Chai Dhaba, Mobile
   Zone waghera). Teen wall tones (facade, cream, brick). Sab batched meshes
   hain, detail par collider nahi.
5. **Speed breakers:** chhoti roads (width 11 m tak) par junction se pehle
   Pakistani yellow/black breaker, asal profile: 0.12 m uncha, 1.1 m gehra,
   dono taraf ramp colliders, suspension bounce karegi, gaari launch nahi
   hogi. Main roads (Murree Road waghera) par breaker nahi, jaisa asal mein
   hota hai. Potholes visual hain (physics bump jaan boojh kar nahi).
6. **Real physics:** masses asal hain rider/driver samait (CD-70 157 kg,
   Mehran 715 kg, Alto 795 kg waghera), suspension spring static load se
   calculate hoti hai, damper critical damping ka ~30%, anti-roll bar,
   speed ke saath steering angle kam, bike lean speed ke saath 38 degree tak.
7. **Traffic zyada aur realistic:** 14 se barha kar 42 vehicles (cars,
   rickshaws, bikes), left lane (Pakistan left-hand traffic), one-way roads
   ki pabandi, junction par slow, aage wali gaari ke peeche follow, player
   saamne aye to brake, road class ke hisab se speed (main road ~54 km/h,
   rickshaw slow). Door walay vehicles player ke aas paas respawn ho jate
   hain taake traffic hamesha nazar aye, count capped hai FPS ke liye.
   Headlights/taillights emissive hain, shaam ko nazar aate hain.

Checks: 29 C# files brace/paren/bracket balance theek, duplicate type names
nahi, obsolete APIs nahi, barrier chunk count Python simulation se verify
(11,824 chunks, Saddar par 230 m mein 253 active, pool 440). Unity Editor is
machine par nahi hai, is liye compile/Play test yahan nahi ho saka. Graphics
abhi bhi stylized low-poly hain, photorealistic nahi. Error aye to Console
ke sab se pehle red error ki photo bhej do.

### Manual test checklist (isi order mein)
1. Play dabao, Console mein red error na ho.
2. CD-70 select karo, Saddar road par spawn ho, pink kuch na ho.
3. Gaari ko footpath/building ki taraf chalao: kinare par invisible barrier
   rokay gi, road se bahar nahi jayegi.
4. Junction par left/right turn karo: turn hona chahiye, barrier nahi rokay gi.
5. HUD par upar road ka asal naam check karo, street sign boards parho.
6. Saddar distance board parho, distances km/m mein honi chahiyein.
7. Chhoti road par speed breaker par guzro: halka bounce ho, launch na ho.
8. Traffic dekho: left lane, junction par slow, tumhare saamne brake.
9. GO ONLINE ride lo, GPS route aur distance follow karo, ride complete karo.
10. RESET CAR button aur R key dono try karo.
11. Ek car (Mehran/Alto) se steps 3-8 dobara check karo.

## Stage 1: Murree Road corridor (27 Dec 2026)
- Tayyab ki latest changes pull ki gayin (real VW Golf car, cinematic
  graphics, wet reflection, physics) aur preserve ki gayin.
- OSM data Faizabad tak extend: 806 ways, 8,702 segments, Saddar se
  Faizabad directed route check-map.cjs mein true, lagbhag 8.5 km.
  Minor streets corridor se 650 m ke andar rakhi gayin (mobile perf).
- Naya MurreeCorridor.cs: metro pillars/deck (batched), 10 real station
  boards/platforms, 8 area boards, food stalls (generic naam, capped
  signs). CityStreaming: cells 720 m, signs 380 m, hysteresis ke saath.
- Murree frontage dense + unchi commercial buildings Faizabad tak.
  Minimap far segments skip karta hai. Traffic main roads par biased.
- Distance board ab main destinations + Faizabad dikhata hai.
- Checks: C# brace balance theek, duplicate types nahi, check-map pass.
  Unity yahan nahi, Play test Tayyab ke PC par hoga.

### Stage 1 test checklist (isi order mein)
1. GitHub se Pull karo, Unity 6000.7.1f1 mein project kholo, Console mein
   red error na ho.
2. Play dabao, Saddar spawn, pink kuch na ho, real car/graphics waisi hi.
3. Murree Road par Committee Chowk se Faizabad tak drive karo: road beech
   mein khatam ya gap nahi hona chahiye.
4. Metro pillars, deck aur station boards dekho: Liaquat Bagh, Committee
   Chowk, Waris Khan, Chandni Chowk, Rehmanabad, 6th Road, Shamsabad,
   Faizabad naam parho.
5. Area boards aur road name boards parho, HUD par current road check karo.
6. Junction par Murree Road se side road mein turn karo aur wapas aao:
   barrier turn nahi rokni chahiye, footpath par gaari nahi jani chahiye.
7. Traffic dekho: Murree Road par zyada gaariyan, left lane, junction par
   turn/slow.
8. OPEN MAP dabao: Faizabad, Shamsabad, 6th Road, Satellite Town names
   nazar aayen. Minimap smooth chale.
9. Food stalls aur shops dono taraf dekho, buildings ki unchaai mukhtalif.
10. RESET CAR aur GO ONLINE ride Faizabad ki taraf try karo, GPS route
    Murree Road follow kare.
Koi step fail ho to screenshot bhej do, Stage 2 tabhi shuru hoga jab tum
kaho ge.

## Stage 2: Saddar detail (27 Dec 2026)
Tayyab ne approve kiya: OSM se extract karo, koi bhi source use kar sakte
ho, roads aur side buildings asal Rawalpindi jaisi hon. Stage 1 ki latest
changes (real VW Golf car, CinematicRenderer, GraphicsControls, wet roads,
physics) pull kar ke preserve ki gayin, un ko haath nahi lagaya.

### Kya bana
1. **Mall Road fix:** OSM mein is ka `name` Urdu mein aur `name:en` "Mall
   Road" hai; purani import ne ye road miss kar di thi. Ab Mall Road (11
   ways, dual carriageway, lanes-aware width), Bank Road, Haider Road,
   Kashmir Road, Adamjee Road/Street, City Saddar Road asal geometry par.
   Saddar extract se 172 roads (+997 segments) add huin, 10 disconnected
   island roads drop huin. Kul: 968 roads, 9,663 segments.
2. **Bazaar frontage profile:** Saddar main roads par har 13.5 m continuous
   shopfront, unchaai 8-22 m mukhtalif, shutter/sign board/awning/AC/
   khirkiyan, footpaths (pehle se), parked cars/rickshaws (batched, bina
   collider taake gaari phanse na), food stalls generic naam ke saath.
3. **Asal POI sign boards (90):** OSM named POIs asal position par, road
   edge par board road ki taraf munh kar ke. Malls/markets, hotels, food,
   banks, shops, landmarks. Sensitive naam (military/garrison/AFIC waghera)
   merge script filter kar deti hai, wo sign nahi hote.
4. **Building footprints (223 naye):** asal OSM outlines, unchaai
   `building:levels`/`height` se jahan mapped hai, warna type ke hisab se.
   Commercial/house/civic rang alag batches mein.
5. **Area boards + minimap/GPS naam:** Kamran Chowk, Lalkurti, Gawalmandi,
   Mohanpura. Street sign boards ab priority roads par poori map mein
   lagte hain (cap 620, streaming 380 m), taake Chakri/Airport par bhi
   naam parhay jayen.
6. **Naya code:** `DistrictDetail.cs` (POI signs, area boards, parked
   vehicles, stalls — sab 200 m batched cells, CityStreaming ke andar),
   `Tools/merge-osm-stage.py` (reproducible merge, trimmed extract
   `MapData/rawalpindi-stage2-osm.json`), check-map ab directed routes
   Saddar<->Faizabad/Chakri/Old Airport distances ke saath check karta hai
   (Chakri/Old Airport checks Stage 3/4 ke baad pass honge).

### Rania Mall — verifiable, lagaya gaya
- OSM way 788652975: building footprint, `name=Rania Mall`, `shop=mall`,
  `building:levels=7`, centre 33.59556, 73.05345. Game mein footprint
  (21.7 m uncha) + "RANIA MALL" sign board usi position par hai.
- Web tasdeeq: Plot 63, Bank Road, Saddar, Rawalpindi —
  https://propertydealer.pk/blog/rania-mall-rawalpindi aur coordinates
  33.595367, 73.053374 https://big-map.net/place/map/300873 (OSM centre se
  ~15 m ke andar, same jagah).

### "Pappu ke Pakoray" — verifiable position nahi mili, nahi lagaya
- OSM Saddar/Chakri/Airport extracts mein "Pappu"/"pakora" naam ka koi POI
  nahi. Web search (English + Urdu) mein bhi is stall ka koi address ya
  coordinates nahi mile; jo mila wo alag cheezen hain (Pappu Lemon Soda
  Murree Road, Pappu Mehndi Parlour Saddar, Pappu Tikka). Position invent
  nahi ki. Tayyab exact jagah (road + qareebi mashhoor jagah, ya map pin)
  bata de to aglay stage mein usi jagah "PAPPU KE PAKORAY" stall lag jayega.
  Tab tak generic "Pakora Stall" stalls Saddar mein hain.

### Checks
C# brace/paren balance theek, duplicate type names nahi (nested Batch
classes alag hain), sirf Built-in shaders (MatHelper se), check-map:
Saddar ke saaray areas reachable, Mall/Bank/Haider/Kashmir/Adamjee roads
present, Rania Mall POI + footprint present, sensitive POI naam nahi.
Unity is machine par nahi, Play test Tayyab ke PC par hoga. Graphics
stylized low-poly hain, photorealistic nahi. FPS phone par test hoga.

### Stage 2 test checklist (isi order mein)
1. GitHub se Pull karo, Unity 6000.7.1f1 mein project kholo, Console mein
   red error na ho.
2. Play dabao, Saddar spawn, pink kuch na ho, real car/graphics waisi hi.
3. Mall Road par drive karo: road naam ka board "Mall Road" parho, HUD par
   bhi Mall Road aye.
4. Bank Road par Rania Mall dhoondo: unchi building aur "RANIA MALL" board
   nazar aye. Gakhar Plaza / Computer Market ke boards bhi check karo.
5. Haider Road, Kashmir Road, Adamjee Road par jao: dono taraf dukaanen,
   sign boards, parked cars/rickshaws, food stalls nazar ayen.
6. Junction par turn karo: barrier turn na rokay, footpath par gaari na jaye.
7. Kamran Chowk area board parho, OPEN MAP par Kamran Chowk/Lalkurti/
   Gawalmandi naam dekho.
8. Traffic dekho: Saddar mein gaariyan/rickshaws left lane mein, junction
   par slow/turn.
9. RESET CAR aur GO ONLINE ride try karo, GPS route Saddar ki roads follow
   kare.
10. Pappu ke Pakoray ki exact jagah yaad aye to bata do, warna generic
    Pakora Stall par guzara karo.

## Stage 3: Chakri Road corridor (27 Dec 2026)
### Kya bana
1. **OSM extract:** Overpass se Chakri Road corridor (Saddar/Dhamial side
   se south-west, M-2 side tak). Chakri Road OSM mein Dhamial junction
   (33.5647, 73.0263) se shuru hoti hai; Saddar se connection Dhamial Road
   ke northern hisse se hai jo pehle map mein adhoora tha, ab pura hai.
2. **Merge:** 910 roads (+4,729 segments) add, 196 disconnected island
   roads drop. Corridor filtering: main roads 600 m, named minor 350 m,
   unnamed minor 180 m, service 100 m ke andar — warna south Rawalpindi
   ki poori grid aa jati aur mobile par bojh padta. Kul: 1,682 roads,
   13,791 segments, 275 building footprints (+39), 105 POI signs (+15).
3. **Cap:** Chakri Road 33.488 lat par cap hai, M-2 interchange se pehle.
   Wajah: performance aur motorway gameplay scope se bahar hai. Aakhir
   wala point area "Chakri Road" (33.49456, 72.9386) hai, board laga hai.
4. **Route verify (check-map, directed/one-way):** Saddar -> Chakri Road
   17.44 km, Chakri Road -> Saddar 17.42 km, Saddar -> Dhamial 7.91 km,
   Saddar -> Ranial 11.31 km. Saaray areas reachable.
5. **Side buildings asal jaisi:** Chakri/Dhamial profile — 5-11.5 m unchay
   ghar/chhoti dukaanen har 21 m, 30% gaps (khet/khaali plot wali feel),
   shutter, sign board, khirkiyan, awning, water tank. Parked cars/
   rickshaws, food stalls har ~250 m, street lights/trees corridor par.
6. **Area boards (OSM place naam):** Dhamial, Khalid Colony, Pir Mehr Ali
   Shah Town, Ranial, Misriot, Chakri Road. Minimap/GPS par bhi naam.
   Distance board Saddar par Chakri Road ki asal route distance dikhata hai.
7. **Traffic/barriers:** traffic graph poori corridor par chalta hai,
   player ke aas paas respawn hota hai, left lane, junction turns.
   Barriers har nayi road par hain, junction par openings.
8. **Sensitive filter:** CMH/AFIP/AFPGMI/Pak Forces jaisay naam POI signs
   se filter hain, sign nahi hote.

Note: Chakri Road ke southern hisse par OSM mein named POIs boht kam hain,
is liye wahan area boards + street name boards + generic stalls hain,
invented naam nahi lagaye. Kalas gaon road se 1.3 km door tha, is liye
area board us ki jagah Ranial (road par) rakha.

### Stage 3 test checklist (isi order mein)
1. GitHub se Pull karo, Unity 6000.7.1f1, Console mein red error na ho.
2. Play, Saddar spawn. Distance board par Chakri Road ki distance parho.
3. Kashmir Road se Dhamial Road par jao, phir Chakri Road par: HUD par
   road naam badalta jaye (Dhamial Road, phir Chakri Road).
4. Dhamial, Khalid Colony, Pir Mehr Ali Shah Town, Ranial ke area boards
   parho. Dono taraf ghar/dukanein, gaps, parked rickshaws, stalls dekho.
5. Side street mein turn karo aur wapas Chakri Road par aao: barrier turn
   na rokay.
6. Traffic dekho: Chakri Road par gaariyan left lane mein ayen, junction
   par slow/turn hon.
7. Aakhir tak drive karo: "CHAKRI ROAD" board ke paas road khatam ho,
   RESET CAR se wapas road par aa jao. OPEN MAP par poori corridor dekho.
8. GO ONLINE ride lo Chakri side par, GPS route follow karo.
9. Wapas Saddar drive karo, beech mein road gap na ho.

## Stage 4: Old Airport / Chaklala (27 Dec 2026)
### Kya bana
1. **OSM extract:** Old Airport Rd, New Chaklala Rd, Chaklala Ave, National
   Park Road aur Chaklala ki civilian galiyan. Sirf civilian roads/
   buildings; airport/military sensitive sites undetailed aur unnamed
   hain, POI/building naam filter se bahar hain, koi security detail nahi.
2. **Merge:** 592 roads (+3,237 segments) add, 55 island roads drop,
   300 building footprints, 25 POI signs (Cinepax, Fatima Jinnah Women
   University, Tehzeeb Bakers, McDonald's, Save Mart waghera asal OSM
   position par).
3. **Return route fix:** Old Airport Rd dual carriageway hai; eastbound
   se wapas aane ka directed route interchange loop se banta hai, is liye
   loop ki main roads bhi shamil ki gayin. Warna GPS wapas Saddar ka route
   nahi de sakta tha.
4. **Route verify (check-map, directed):** Saddar -> Old Airport 9.22 km,
   Old Airport -> Saddar 11.83 km, Saddar -> Chaklala Scheme 3 4.80 km.
   **ALL CHECKS PASS** — saaray 27 areas Saddar se reachable, teeno stage
   routes dono taraf, Rania Mall present, sensitive POI naam nahi.
5. **Side buildings:** Old Airport profile mid-rise commercial (8-21 m),
   Chaklala galiyon mein ghar (footprints house rang mein), footpaths,
   parked cars/rickshaws, stalls, lights/trees. Area boards: Chaklala
   Scheme 1, Chaklala Scheme 3, Gulistan Colony, Fazal Town, Old Airport.
6. **Poori map:** 2,219 roads, 16,829 segments, ~569 km roads, 575
   building footprints, 130 POI signs, 27 areas. Streaming cells 720 m /
   signs 380 m, traffic pooled 42, barriers streamed pool — mobile caps
   barqarar hain.

### Final audit (Stages 2-4)
- C# saari 42 files brace/paren/bracket balance theek, duplicate top-level
  type names nahi, sirf Built-in shaders (MatHelper Standard; koi URP
  shader reference naya code mein nahi, pink risk nahi).
- Tayyab ki improvements preserve: VW Golf GTI real car, CinematicRenderer,
  GraphicsControls, wet roads, physics — in files ko haath nahi lagaya.
- Map data © OpenStreetMap contributors, ODbL: credit map screen, README
  credits aur ASSETS-LICENSES.md mein hai. Trimmed extracts MapData/
  rawalpindi-stage2/3/4-osm.json mein hain, merge Tools/merge-osm-stage.py
  se dobara chal sakta hai.
- Limits: is machine par Unity Editor nahi, Play test aur FPS test Tayyab
  ke PC/phone par hoga. Graphics stylized low-poly hain, photorealistic
  nahi. "Pappu ke Pakoray" ki verifiable position nahi mili, nahi lagaya
  (Stage 2 notes dekho).

### Stage 4 test checklist (isi order mein)
1. GitHub se Pull karo, Unity 6000.7.1f1, Console mein red error na ho.
2. Play, Saddar spawn. Distance board par Old Airport ki distance parho.
3. Murree Road se Old Airport Rd par jao: HUD par "Old Airport Rd" aye,
   dono taraf commercial buildings, parked cars, stalls nazar ayen.
4. Chaklala Scheme 3 aur Scheme 1 ke area boards parho, galiyon mein
   ghar dekho, side street se turn kar ke wapas main road par aao.
5. Cinepax / Tehzeeb Bakers ke sign boards dhoondo.
6. Old Airport board tak drive karo, phir GPS se wapas Saddar ka route
   lo: interchange loop se wapas aana chahiye, dead end par na phanso.
7. Traffic dekho: Old Airport Rd par gaariyan left lane, one-way ki
   pabandi, junction par slow.
8. OPEN MAP par Chaklala, Fazal Town, Old Airport naam dekho. Minimap
   smooth chale.
9. RESET CAR, GO ONLINE ride Old Airport side par try karo.
10. Aakhir mein teeno routes yaad karo: Faizabad, Chakri Road, Old
    Airport — jo bhi jagah asal se mukhtalif lage, screenshot bhej do.

## Enter/exit + NPC pedestrians + performance (27 Dec 2026)
### Kya bana
1. **PlayerOnFoot state machine** (Driving/Exiting/OnFoot/Entering):
   car driver door hinge animation, seated->standing blend, bike leg-swing
   mount/dismount, walk-to-door enter sequence. Character procedural
   articulated low-poly hai (HumanoidVisual: shoulder/elbow/hip/knee
   pivots, walk/run/idle/sit poses, Pakistani dress). Mixamo download nahi
   kiya (login chahiye), animation code se eased hai.
2. **On-foot movement:** WASD camera-relative + bottom-left joystick,
   Shift/RUN button, CharacterController collision. Pedestrian physics
   layer (11) road barriers ko ignore karti hai taake footpath/crossing
   chal sake, lekin buildings/ground/vehicle collide karte hain.
3. **Camera/HUD:** on-foot third-person camera heading follow + building
   collision limiter. EXIT/ENTER VEHICLE button top-left column mein
   (GO ONLINE/HORN/RESET ke neeche, overlap nahi), joystick+RUN sirf
   paidal mode mein, GAS/BRAKE/wheel paidal mode mein chhup jate hain.
4. **Ride rules:** paidal GO ONLINE block hai, active ride pause rehti hai
   (pickup/drop-off trigger nahi hota), vehicle controls disabled + brake
   hold, RESET CAR character ko vehicle ke paas le aata hai.
5. **PedestrianSystem:** fixed pool 64, quality caps Low 20 / Medium 36 /
   High 52 / Ultra 64, spawn radius 85-170 m. Footpath walking OSM road
   graph par, wide roads/markets par zyada crowd, ~1/3 crossing agents:
   kerb par wait, traffic/player gap check, zebra stripes instanced,
   traffic yield (TrafficAI CrossingPoints parhta hai), player vehicle se
   step-aside, NPC separation. Men/women modest modern dress variants,
   procedural arm/leg swing + bob.
6. **Performance:** NPC rendering GPU-instanced by shared palette material
   (~20 batches, shadow off, frustum + distance culling, LOD detail 85 m
   ke baad kam, update throttling near/mid/far = 1/2/4 frames, FPS
   governor crowd cap ghata/barha sakta hai). Traffic respawn ab spatial
   grid use karta hai (16k segments scan khatam). Android physics 50 Hz
   (editor 60 Hz), solver iterations 10/4. Streaming/traffic/NPC focus
   paidal mode mein character ko follow karta hai.

### Test checklist (isi order mein)
1. Pull karo, Unity 6000.7.1f1, Console red error na ho, Play, car select.
2. Gaari roko, F dabao: door khule, character utre, door band ho.
   Chalti gaari mein F dabao: message aye ke pehle roko.
3. WASD + joystick se footpath par chalo, Shift/RUN se bhaago, building
   mein ghusne ki koshish karo (collision rokay), road cross karo
   (barrier paidal ko na rokay).
4. GO ONLINE paidal dabao: block message aye. Ride le kar paidal utro:
   pickup trigger na ho, wapas bethne par ride wahin se chale.
5. Gaari se door ja kar F dabao: "too far" message. Qareeb aa kar F:
   character door tak chale, door khule, bethay, door band, driving on.
6. Bike select kar ke utro/betho: leg-swing animation dekho, purana
   rider visual paidal mode mein gayab ho.
7. Saddar/Murree Road par NPCs dekho: footpath par chalte, zebra par
   ruk kar cross karte, traffic un ke liye rukti/slow hoti hai.
8. Graphics quality Low/Ultra badal kar NPC count ka farq dekho.
9. RESET CAR paidal aur driving dono mode mein try karo. GPS/ride normal.
