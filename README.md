# Rawalpindi Drive 3D — Unity Project (Roman Urdu Guide)

## ⚠️ UNITY 6 — SAB SE PEHLE YE PARHO (ghalti yahin hoti hai)
- **New Project NAHI banana. Universal 3D template select NAHI karna.** Wo khaali project hoga, game us mein nahi hogi.
- Sahi tareeqa: zip extract karo, Unity Hub kholo, **Projects > Add > Add project from disk** dabao, aur extract hua **`rawalpindi-drive-unity`** folder select karo — wohi folder jis ke **andar** `Assets`, `Packages` aur `ProjectSettings` nazar ayen. `Assets` folder select nahi karna.
- Editor version **6000.7.1f1 LTS** select karke project open karo.
- Project khul jaye to upar menu: **RawalpindiDrive > Setup Scene**.
- Agar dialog bole ke Input setting change hui hai, to **Unity Editor band karke dobara kholo**, phir `Assets/Scenes/Main.unity` double-click karke kholo, phir **Play** dabao. (Active Input Handling = Both restart par apply hota hai, warna WASD kaam nahi karega.)
- Agar phir bhi keyboard na chale: Edit > Project Settings > Player > Other Settings > **Active Input Handling = Both**, Editor restart, Play.

Ye Rawalpindi Drive ka Unity starter project hai, PC par test aur phir Android mobile build ke liye. Engine **Unity** choose kiya hai (Unreal nahi): Unity Personal free hai, halka hai, economy phones par chalta hai, Android AAB banana asan hai. Unreal boht heavy hai, choti phones par game lag karegi.

**Sach baat:** Ye Muse Space wali web game ka exact code nahi hai. Ye alag Unity starter/procedural version hai taake tum apne computer par test kar sako aur mobile app bana sako. APK/AAB abhi bana hua NAHI hai, build tumhare PC par Unity se hoga. Graphics abhi low-poly hain; real models/textures add karne se behtar hongi.

## Game mein kya hai
- Sirf driver mode, ride-hailing: passenger pickup, fare negotiation (Accept / Counter +20% / Decline), destination, PKR earnings, XP, rating.
- 4 Pakistani bikes (CD-70 style, 125, YBR, GS-150 style) + 4 economy cars (Mehran, Alto, Cultus, Wagon R style). Naam fictional-ish hain, brand logos nahi hain (Play Store copyright se bachne ke liye).
- **Real roads:** Main roads real Rawalpindi geography par based hain — Murree Road, Mall Road Saddar, Bank Road, Liaquat Road, Peshawar Road, Airport Road/Chaklala, 6th Road, Committee Chowk, Faizabad, Raja Bazaar, Commercial Market, Satellite Town, Bahria Town, PWD, Scheme 3. `Assets/Resources/rawalpindi_roads.json` mein har road ke real lat/lng waypoints hain (approximate), game unhein Unity world mein convert kar ke road segments banati hai. Pakistani speed breakers, metro pillars (Murree Road), dukaanon ke farzi sign boards, street lights, trees.
- **High physics:** Unity PhysX Rigidbody + WheelColliders, realistic suspension (spring/damper/travel), tire friction curves, anti-roll bars, downforce, engine torque curve + auto gears/RPM, steering speed ke saath kam, handbrake drift, collision damage + smoke + repair cost, bike lean/wheelie/stoppie, traffic cars + rickshaws. Ye tuned PhysX hai, custom physics engine nahi — lekin driving feel arcade se boht behtar hogi.
- Mobile on-screen controls + PC par WASD/Space testing. Cash/XP/unlocks PlayerPrefs mein save.
- **BSI-style physics (Bus Simulator Indonesia jaisi feel):** heavy vehicle feel — naram suspension, mod par body roll, brake/race par pitch sway, weighty steering (ghumne ki speed + centre return speed, speed par max angle kam), gradual throttle/brake (pedal aahista dabta hai), tire grip/drift limits, speed breaker par bounce, takkar par camera shake. **Sach baat:** ye Unity PhysX ko tune kar ke BSI ki feel se inspired banaya gaya hai, BSI ka engine ya code nahi hai.
- **Front view detail:** Default camera Front three-quarter view hai jismein gari ka front proper detail mein dikhta hai — emissive headlights, indicators, fog lamps, grille chrome slats ke saath, badge, body-colour bumper, number plate (RWP-786), mirrors, windshield, door lines/handles, hubcap walay wheels. Bike par chrome headlight bucket, mudguard, forks, handlebar, mirrors, plate. **CAM button ya C key** se view badlo: Front → Chase → Hood → Cockpit (driver seat, dashboard + steering wheel dikhta hai).
- **Steering options:** Screen ke upar right side walay button se scheme badlo — **STEERING WHEEL** (on-screen wheel ko ungli se drag kar ke ghumao, chhorne par khud centre wapas), **BUTTONS** (left/right button), **TILT** (phone jhukao). Choice PlayerPrefs mein save hoti hai, agli dafa wohi scheme khulegi.
- **Hamesha horizontal (landscape):** Game sirf landscape mein chalegi, portrait band hai. Code `Screen.orientation = LandscapeLeft` + autorotate sirf landscape left/right lock karta hai, aur Android Player Settings mein default orientation bhi LandscapeLeft set hoti hai (menu wala step).

## Step 1: Unity install karo (free)
1. unity.com se **Unity Hub** download/install karo, free Unity account banao, Personal license activate karo.
2. Hub mein Installs > Install Editor: **Unity 6.7 LTS (6000.7.1f1)**. Ye fixed version isi editor ke hisab se hai (dekho FIX-NOTES.md).
3. Install ke waqt modules tick karo: **Android Build Support**, us ke andar **Android SDK & NDK Tools** aur **OpenJDK**. Ye lazmi hai warna Android build nahi hogi.

## Step 2: Project kholo
1. Zip ko unzip karo. Unity Hub > Open > unzip hue `rawalpindi-drive-unity` folder ko select karo. Dhyaan do: wohi folder select karna hai jiske andar `Assets`, `Packages` aur `ProjectSettings` nazar ayen.
2. Project sirf Unity built-in UI (uGUI) aur built-in TextMesh use karta hai, koi paid/external asset nahi. Pehli dafa Unity import karega, kuch minute lag sakte hain.
3. Editor **6000.7.1f1 LTS** select karo, version mismatch nahi ayega.

## Step 3: Scene banao aur test karo
1. Unity menu: **RawalpindiDrive > Setup Scene** — scene ban jayegi (`Assets/Scenes/Main.unity`), Bootstrap object ke saath. Saari game runtime par code se banti hai, is liye scene khali lagna normal hai.
2. Play dabao. Vehicle select screen ayegi, CD-70 ya Mehran free hai. Phir **GO ONLINE** dabao, ride offer ayega. WASD ya arrow keys drive, Space handbrake, H horn, R flip reset, **C camera view** (Front/Chase/Hood/Cockpit). Game window landscape (horizontal) rakho, phone par khud landscape lock ho jayegi.
3. Steering test: default on-screen steering wheel mouse se drag kar ke ghumao; upar right button se BUTTONS ya TILT scheme bhi try karo (TILT sirf asal phone par chalega, PC par nahi).
4. Ride offer ayega: Accept/Counter/Decline. Yellow marker pickup, green destination.

## Step 4: Android build (AAB)
1. Menu: **RawalpindiDrive > Set Android Player Settings** — package name `com.tayyabali.rawalpindidrive`, IL2CPP, ARM64, min SDK 26, AAB on ho jayega. Package name badalna hai to yahin badlo, lekin Play Store par pehli upload ke baad package name kabhi change nahi hota.
2. File > Build Settings > Android select > Switch Platform.
3. Player Settings > Publishing Settings > **Keystore**: Create New, password aur alias set karo. **Keystore file aur password ka backup lazmi rakho** (Google Drive + USB). Keystore kho gaya to app update kabhi nahi kar sakoge.
4. Version: Player Settings mein Version `1.0`, Bundle Version Code `1`. Har update par version code barhana hai.
5. Build dabao, `.aab` file banegi. Phone par test ke liye Build Settings mein "Build App Bundle" off kar ke APK bana kar install kar lo pehle.

## Physics settings (high physics ke liye)
- Edit > Project Settings > Time: Fixed Timestep `0.016` (code bhi set karta hai).
- Physics settings: Default Solver Iterations 12, Velocity Iterations 4 (code set karta hai).
- Player vehicle par Continuous Collision Detection on hai (code mein), taake tez speed par deewar ke paar na nikle.

## Graphics / Full HD sach baat
- Code 1080p render, 4x anti-aliasing, soft shadows set karta hai. Lekin **procedural low-poly models GTA jaisay nahi lagenge** — ye code se bani simple shapes hain, paid 3D models nahi. Full HD ka matlab resolution hai, graphics quality phone par depend karti hai.
- Behtar graphics ke liye: Unity Asset Store se **free** city/vehicle packs import karo, VehicleFactory ke procedural models un prefabs se replace karo, URP post-processing (Bloom, Color Adjustments) lagao, achi skybox aur textures use karo.
- Performance tiers: low-end phone par shadows off / resolution 720p, mid par 1080p shadows medium, high par sab on. Quality Settings mein 3 tiers bana kar device ke hisab se select karo.

## Real roads exact karna (OpenStreetMap)
Abhi main roads real layout par hain lekin waypoints approximate hain. Har gali exact chahiye to:
1. overpass-turbo.eu kholo, Rawalpindi area select karo, query: `way["highway"]({{bbox}}); out geom;`
2. Export > GeoJSON download karo.
3. GeoJSON ki har LineString ko `rawalpindi_roads.json` format mein convert karo (name, width, points lat/lng) aur file extend/replace karo. Game khud roads bana degi.
4. **Attribution lazmi:** game credits mein likho "Map data © OpenStreetMap contributors" (ODbL license).

## Files
- `Assets/Scripts/` — saara game code (Bootstrap, GameManager, CityGenerator, VehicleController, BikeController, VehicleFactory, PassengerSystem, TrafficAI, CameraFollow, HUD, SteeringWheelUI, VehicleSelectUI, MobileControls, SoundManager, SaveSystem, DayNightCycle, RoadData)
- `Assets/Editor/SetupScene.cs` — menu items
- `Assets/Resources/rawalpindi_roads.json` — real road data
- `PLAYSTORE-GUIDE.md` — Play Store live karne ki mukammal guide
- `PRIVACY-POLICY-TEMPLATE.md` — privacy policy template


## Common errors aur hal
- **Scene khali hai / kuch nazar nahi aa raha:** Pehle menu `RawalpindiDrive > Setup Scene` chalao, phir Play dabao. Poori city code se runtime par banti hai, is liye Editor scene khali lagna normal hai.
- **Android option Build Settings mein nahi hai:** Unity Hub > Installs > apni Unity version ke gear icon > Add modules > Android Build Support, Android SDK & NDK Tools aur OpenJDK install karo.
- **Pink materials:** Is starter mein URP package nahi hai, built-in Standard shader use hota hai. Agar pink aye to project band karke `Library` folder delete karo aur dobara open karo, Unity dobara import kar lega.
- **Vehicle ulta gir gaya:** `R` dabao, vehicle seedha ho jayega.
- **Ride offer nahi aa raha:** Vehicle select karne ke baad `GO ONLINE` lazmi dabao.
- **APK phone par install nahi ho raha:** Phone Settings mein unknown apps install allow karo, aur check karo ke build ARM64 hai. Purani app uninstall karke dobara try karo.
- **Build error SDK/NDK ka hai:** Edit > Preferences > External Tools mein Android SDK, NDK aur JDK ke paths check karo, teeno Unity Hub se installed hone chahiye.
- **Game slow hai:** Game view resolution kam karo, Quality Settings mein shadows kam/off karo. Low-end phone par 720p behtar chalega.

## English quick summary
Open this folder in Unity Hub with Unity 6.7 LTS (6000.7.1f1) (Android Build Support + SDK/NDK + OpenJDK installed), run menu **RawalpindiDrive > Setup Scene**, press Play, pick a bike/car, tap **GO ONLINE**, accept a ride, follow the marker, and earn PKR. Build an APK for phone testing or an AAB for Play Store from File > Build Settings > Android.

## Saddar high-graphics slice (naya update)
Pehle sirf **Saddar (Mall Road)** ko detailed banaya gaya hai, baaki sheher
abhi purani simple procedural look par hai. Player ab Saddar mein spawn hota
hai taake detailed area pehle dikhe.
- Worn asphalt texture (patches, cracks, dust), faded lane paint, potholes,
  dusty road edges, yellow/black striped speed breakers.
- Concrete footpaths, alternating green/white kerb segments, zebra crossing,
  traffic signal.
- Shopfront buildings: facade texture, shutters, fictional sign boards
  (Pindi Chai Dhaba, Raja Mobile Plaza waghera), awnings, AC units, rooftop
  water tanks, parapets.
- Hanging wires (sag walay), street lights, metro pillars (east end),
  rickshaw/fruit-cart props, parked cars, behtar trees.
- Warm late-afternoon lighting, halki dust fog, soft shadows, slow day cycle.
- Alto/CD70 placeholders behtar: character line, side indicators, tank stripe,
  chain cover, rider legs/shoes. **Sach baat:** ye abhi bhi code-built low-poly
  hain; AI expected pictures jaisi realism ke liye proper 3D models, real
  textures aur animations chahiyein (dekho `ASSETS-LICENSES.md`).
- Textures `Assets/Resources/Textures/` mein hain (procedural, license-safe).
  ambientCG/Poly Haven CC0 textures same naam se replace kar sakte ho.
- Test: menu **RawalpindiDrive > Setup Scene**, Play, vehicle select karo —
  Saddar Mall Road par spawn hoge. WASD drive, GO ONLINE ride lo.
- Agla step: real CD70/Mehran models (buy/custom), Mixamo rider animation,
  freesound CC0 horn/engine sounds, phir yehi detail Commercial Market aur
  Raja Bazaar par repeat karo.

## Manual test checklist (har angle, isi order mein test karo)
1. Play dabao, vehicle select screen saaf dikhe, koi button kata hua na ho.
2. CD-70 select karo: bike Saddar road ki lane mein seedhi khari ho,
   building mein phansi na ho, roads grey/asphalt hon, **pink kuch na ho**.
3. WASD se drive karo, steering wheel mouse se drag karo, Space handbrake.
4. Shop sign boards aur number plate seedha parha jaye, ulta na ho.
5. C key / CAM button se chaaron camera views check karo.
6. Gaari deewar ki taraf le ja kar phansao, phir **RESET CAR** button dabao:
   gaari road par seedhi wapas aani chahiye. R key bhi try karo.
7. GO ONLINE dabao: ride offer aye, COUNTER +20% try karo, phir ACCEPT.
8. Yellow marker par passenger tak jao (target distance kam hota jaye),
   phir green destination par jao: paisay/XP barhne chahiyein.
9. Ride ke darmiyan RESET CAR dabao: ride cancel nahi honi chahiye.
10. Speed breaker par tez guzro: suspension bounce mehsoos ho.
11. Traffic car/rickshaw ke peeche chalo: wo road par chalein, building
    ke andar na ghusein.
12. H horn, phir game band kar ke dobara Play: cash/XP/rating save hon.
13. Ek car (Mehran/Alto) select kar ke steps 2-6 dobara check karo.
14. Android ke liye: menu RawalpindiDrive > Set Android Player Settings,
    phir Build Settings > Android > APK bana kar phone par test karo.
Koi step fail ho to usi screen ka screenshot bhej do.

## Real Rawalpindi map upgrade (27 Dec 2026)
- **Virtual barriers:** gaari/bike road se bahar nahi ja sakti. Har road ke
  dono kinaron par invisible colliders hain (player ke aas paas streamed,
  junctions par turn ke liye opening). Traffic aur ride markers inhein
  ignore karte hain.
- **Real names/distances:** OSM road names walay sign boards dono taraf se,
  HUD par current road ka naam, GPS asal metres/km mein (1 unit = 1 metre),
  Saddar par green distance board asal route distances ke saath.
- **Buildings:** dono taraf continuous shopfront frontage (shutter, sign
  board, awning, AC, water tank), Saddar ke qareeb dense.
- **Speed breakers:** chhoti roads par junction se pehle yellow/black,
  0.12 m uncha realistic profile, ramp colliders. Main roads par nahi.
- **Physics:** asal masses (rider/driver samait), load-based suspension,
  realistic damping, anti-roll, speed-sensitive steering, bike lean.
- **Traffic:** 42 cars/rickshaws/bikes, left lane, one-way pabandi, junction
  par slow, follow/brake logic, player ke aas paas respawn.
- Test checklist FIX-NOTES.md ke aakhir mein hai. Sach baat: graphics abhi
  stylized low-poly hain, photorealistic nahi; Unity Play test Tayyab ke PC
  par hoga.

## Stage 1: Murree Road corridor (27 Dec 2026)
Kaam stages mein ho raha hai. Stage 1 sirf Murree Road hai, Tayyab test
kare ga, phir Stage 2 Saddar, Stage 3 Chakri Road, Stage 4 Old Airport.
- **Map data:** OpenStreetMap (ODbL) se Murree Road Faizabad tak extend ho
  gayi hai. Roads connected hain: Saddar se Faizabad asal road distance
  lagbhag 8.5 km, beech mein gap nahi (Tools/check-map.cjs se verify).
  Side streets corridor ke qareeb rakhi hain taake mobile smooth chale.
- **Metro Bus:** Murree Road ke saath elevated pillars aur deck, aur asal
  station boards: Saddar, Marir Chowk, Liaquat Bagh, Committee Chowk,
  Waris Khan, Chandni Chowk, Rehmanabad, 6th Road, Shamsabad, Faizabad.
- **Signboards:** area boards (Committee Chowk, Liaquat Bagh, Waris Khan,
  Chandni Chowk, Rehmanabad, 6th Road, Shamsabad, Faizabad), road name
  boards, minimap/full map par area names, HUD par current road.
- **Detail:** Murree Road dono taraf dense commercial buildings (unchaai
  aur rang mukhtalif), shops, food stalls (generic naam). Military ya
  sensitive jagahen jaan boojh kar undetailed hain, naam bhi nahi.
- **Traffic:** main roads par zyada traffic, left lane, junction par turn
  aur slow, player ke aas paas pooled/streamed.
- **Streaming:** door ke city cells (720 m se aage) aur signs (380 m se
  aage) band ho jate hain, qareeb aane par load hote hain. Mobile FPS ke
  liye hai.
- **Missing data (invent nahi kiya):** Rania Mall Stage 2 mein OSM se mil
  gaya. "Pappu ke Pakoray" ki verifiable position abhi tak nahi mili.

## Stage 2: Saddar detail (27 Dec 2026)
- **Mall Road wapas aa gayi:** OSM mein Mall Road ka naam Urdu mein tha, is
  liye purani import mein ye road miss ho gayi thi. Ab Mall Road, Bank Road,
  Haider Road, Kashmir Road, Adamjee Road/Street, City Saddar Road sab asal
  OSM geometry par hain, naam walay sign boards ke saath.
- **Bazaar frontage:** Saddar ki main roads par continuous unchi dukaanen
  (har ~13.5 m), shutter, rang-biranga sign board, awning, AC, khirkiyan,
  footpath, parked cars/rickshaws aur food stalls. Kuch sign boards par
  fictional naam hain, asal jagahon ke naam OSM se hain.
- **Asal jagahen (OSM POI, asal position par):** Rania Mall, Gakhar Plaza,
  Zarkon Plaza, Computer Market, Mobile Phone Plaza, Flashmans Hotel,
  Pearl Continental Hotel, Mei Kong, Tehzeeb Bakers waghera — kul 90 POI
  sign boards Saddar mein. **Rania Mall** OSM building footprint (7 floors)
  ke saath hai, Plot 63 Bank Road Saddar.
- **Building footprints:** Saddar ki 223 asal OSM building outlines add
  huin (unchaai floors se jahan mapped hai), commercial/house/civic rang
  alag. Kul map: 968 roads, 9,663 segments, 236 footprints.
- **Area boards:** Kamran Chowk, Lalkurti, Gawalmandi, Mohanpura. Minimap
  aur GPS par bhi ye naam aate hain. Distance board par ab Chakri Road aur
  Old Airport bhi hain (Stage 3/4 ke baad distances asal route se).
- **"Pappu ke Pakoray":** OSM aur web par is naam ki koi verifiable
  position nahi mili, is liye invent kar ke nahi lagaya. Tayyab exact jagah
  bata de to usi position par lag jayega. Generic "Pakora Stall" stalls
  Saddar mein mojood hain.
- **Map data:** © OpenStreetMap contributors, ODbL. Credits map screen par
  aur ASSETS-LICENSES.md mein hain.

## Stage 3: Chakri Road corridor (27 Dec 2026)
- **Route:** Saddar se Kashmir Road/Dhamial Road hotay hue Chakri Road par
  Dhamial, Khalid Colony, Pir Mehr Ali Shah Town, Ranial, Misriot se
  guzar kar M-2 side tak. Asal road distance Saddar se Chakri Road ke
  aakhir tak lagbhag **17.4 km** (check-map directed route se verify),
  wapas bhi 17.4 km. Beech mein gap nahi.
- **Cap:** Chakri Road M-2 interchange se pehle cap ki gayi hai (mobile
  performance), aakhir mein area board "CHAKRI ROAD" hai. Motorway par
  game nahi jati.
- **Side buildings:** Chakri/Dhamial Road par asal jaisi profile — neechay
  ghar aur chhoti dukaanen (5-11.5 m), gaps ke saath, shutter/sign board/
  khirkiyan, footpath, parked cars/rickshaws, food stalls, street lights/
  trees. Housing town ke naam OSM place data se area boards par hain.
- **Data:** OpenStreetMap Overpass extract (© OpenStreetMap contributors,
  ODbL), corridor ke qareeb minor streets rakhi gayin taake mobile smooth
  chale. Kul map: 1,682 roads, 13,791 segments, 275 building footprints,
  105 POI signs. Traffic Chakri Road par bhi aata hai (player ke aas paas
  respawn), barriers har road par junction openings ke saath.

## Stage 4: Old Airport / Chaklala (27 Dec 2026)
- **Route:** Saddar/Murree Road se Old Airport Rd hotay hue Chaklala
  Scheme 1, Chaklala Scheme 3, Gulistan Colony, Fazal Town aur Old Airport
  tak. Asal road distance Saddar se Old Airport lagbhag **9.2 km**, wapas
  interchange loop se **11.8 km** (check-map directed route se verify).
  New Chaklala Rd aur Chaklala Ave bhi asal OSM geometry par hain.
- **Side buildings:** Old Airport Road par mid-rise commercial frontage
  (8-21 m), Chaklala ki galiyon mein ghar, footpaths, parked cars/
  rickshaws, food stalls, street lights/trees. 300 asal OSM building
  footprints is stage mein add huay.
- **Asal jagahen:** Cinepax, Fatima Jinnah Women University, Tehzeeb
  Bakers, McDonald's, Save Mart waghera ke sign boards asal OSM position
  par. Area boards: Chaklala Scheme 1/3, Gulistan Colony, Fazal Town,
  Old Airport.
- **Sensitive jagahen:** airport/military sites jaan boojh kar undetailed
  aur unnamed hain — sirf civilian roads aur buildings hain, koi security
  detail nahi.
- **Poori map ab:** 2,219 roads, 16,829 segments, lagbhag 569 km roads,
  575 building footprints, 130 asal POI sign boards, 27 area naam.
  Saddar se Faizabad (8.7 km), Chakri Road (17.4 km) aur Old Airport
  (9.2 km) teeno routes connected hain.
- **Credits:** Map data © OpenStreetMap contributors, ODbL
  (openstreetmap.org/copyright). Game ke map screen par bhi ye credit hai.

## Map stages summary
Stage 1 Murree Road/Faizabad, Stage 2 Saddar detail, Stage 3 Chakri Road,
Stage 4 Old Airport/Chaklala — chaaron ho gaye. Har stage ka test
checklist FIX-NOTES.md mein hai. Sach baat: graphics stylized low-poly
hain, photorealistic nahi; asal FPS aur Play test Tayyab ke PC/phone par
hoga (is machine par Unity nahi hai).

## Enter/exit vehicle + modern NPCs (27 Dec 2026)
- **Gaari se utarna/bethna:** gaari roko, phir **F** ya screen par
  **EXIT VEHICLE** button dabao. Driver door khulega, character bahir
  niklega, door band ho jayega. Bike par leg-swing mount/dismount animation
  hai. Paidal mode mein **WASD / joystick** se chalo, **Shift / RUN** se
  bhaago. Gaari ke qareeb ja kar **F / ENTER VEHICLE** dabao: character khud
  door tak chalega, door khulega, beth jayega, door band, phir driving.
- Paidal hote hue GO ONLINE nahi hoga aur ride pickup/drop-off trigger
  nahi hoga; ride state mehfooz rahegi. RESET CAR paidal mode mein
  character ko gaari ke paas wapas le aata hai.
- **Modern NPCs:** Saddar, Murree Road aur markets ki footpaths par mard/
  khawateen (shalwar kameez, jeans/shirt, dupatta/hijab variants) chalte
  nazar ayenge, zebra crossing par ruk kar gap dekh kar road cross karenge.
  Traffic crossing walay NPCs ke liye slow/stop hogi.
- **Performance:** NPCs pooled hain, koi per-NPC physics nahi, rendering
  GPU-instanced hai (shared palette materials), counts quality preset se
  bandhay hain: Low 20, Medium 36, High 52, Ultra 64. FPS girne par crowd
  khud kam ho jati hai. Animation procedural hai, Mixamo mocap nahi.
