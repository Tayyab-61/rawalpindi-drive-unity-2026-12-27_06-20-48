# Rawalpindi map, GPS and graphics

## What changed

- Replaced the runtime custom world shaders with Unity Built-in Standard, sprite and procedural sky shaders. The Editor creates reference materials in Resources/BuiltinShaders and checks them before builds. The old custom shader files were preserved outside Assets in MapData/ArchivedShaders.
- Added a geographic road network from OpenStreetMap, including central Rawalpindi primary, secondary and tertiary roads and a smaller Saddar local-street extract. The game uses the same coordinates for roads, map display and routing.
- Added 13 mapped Saddar building footprints. Other buildings are procedural frontage. Road widths and unspecified building heights are estimates. Road surfaces, pavements, markings, street signs, trees and lighting are generated in batches.
- Added a north-up GPS mini-map and an expandable city map. Cyan shows the route, yellow the pickup, green the drop-off and white the vehicle. The HUD shows the destination, remaining route distance and the next turn.
- Ride offers now require connected routes. The route planner follows shared OSM nodes and explicit one-way tags. A world beacon identifies the active pickup or drop-off.
- Area announcements appear when entering the vicinity of a named location. The area centers are approximate and the game uses a 300 m radius, with a short stability delay. These are not official neighborhood boundaries.
- Interface messages and controls are in English. Geographic proper names remain intact.

## Verification

The Unity-bundled C# compiler compiled both runtime and Editor assemblies with exit code 0 and no C# warnings. This is a direct compilation check.

The map validation script reported 510 road sections, 5,196 segments, 4,982 unique road nodes, 13 building footprints and zero coordinate conflicts. Directed graph checks reached Raja Bazaar, Rawalpindi Railway Station, Liaquat Bagh and Committee Chowk from the nearest Saddar node.

The Unity Editor created Standard, Sprite and Sky reference materials. The actual rendered appearance, Play Mode driving, shader compilation and Android FPS have not been verified here. A separate headless Unity launch in the earlier session failed because the headless license was unavailable.

## Test in Unity

1. Open the project in Unity 6000.7.1f1. Wait for import and compilation. In Window > General > Console, clear the console and check for red errors.
2. Confirm Assets/Resources/BuiltinShaders contains Standard, Sprite and Sky materials. In Edit > Project Settings > Graphics, the Scriptable Render Pipeline setting should be empty for Built-in rendering.
3. Open Assets/Scenes/Main.unity and press Play. Select the bike, then test driving. Stop Play, start again and select Mehran. Check the road, buildings, vehicle and markers for pink surfaces.
4. Tap GO ONLINE, accept a ride and inspect the GPS. The yellow pickup should be named in the top HUD. Follow the cyan route and stop at the pickup. The HUD should switch to DROP-OFF and the green target should appear.
5. Tap OPEN MAP for the city overview. Close it and continue driving. Enter the Saddar or Raja Bazaar vicinity and check the location announcement.
6. Test horn, reset, camera, steering modes and offline/online. Complete a ride and check the earnings.
7. For Android, use RawalpindiDrive > Set Android Player Settings, switch to Android in File > Build Profiles and build a development APK. Check graphics and frame time on the device with the Unity Profiler.

## Data and limits

Road geometry is from OpenStreetMap contributors under ODbL. Attribution is displayed on the city map. The main-road extract covers the selected central Rawalpindi bounds. Detailed local streets and building footprints cover a smaller Saddar rectangle. This is not a complete city survey. Missing roads, complex building relations, turn restrictions, elevation and bridge levels are not modeled.

Raw extracts and provenance are in MapData. The import and validation tools are in Tools. Run from the project root.

    powershell -File Tools/import-osm-details.ps1
    node Tools/import-osm.cjs
    node Tools/check-map.cjs

Sources

- [OpenStreetMap copyright and licensing](https://www.openstreetmap.org/copyright)
- [OSM data downloads](https://welcome.openstreetmap.org/working-with-osm-data/downloading-and-using/)
- [Saddar reference](https://mapcarta.com/W1453832419)
- [Raja Bazaar reference](https://mapcarta.com/N2944484963)
- [Liaquat Bagh reference](https://mapcarta.com/26423078)
- [Committee Chowk reference](https://mapcarta.com/26423064)
- [Railway station reference](https://mapcarta.com/26422406)

Complete changed source is in UNITY-CHANGED-SOURCE.md.
