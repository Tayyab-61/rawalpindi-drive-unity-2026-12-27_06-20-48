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
