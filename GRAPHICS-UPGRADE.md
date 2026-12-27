# Graphics upgrade

## Project and implementation

The project uses Unity 6000.7.1f1, the Built-in Render Pipeline, runtime-generated OSM scenery and procedural vehicles. The project color space is now Linear. Existing driving, ride, navigation and vehicle-selection systems remain in place.

The upgrade includes

- Standard materials with existing albedo textures and generated normal and packed metallic, occlusion and smoothness maps. Road wetness changes smoothness over time. Vehicle paint, glass, chrome, tires, road markings and facade glass use Standard material parameters.
- Spatially culled, GPU-instanced trees and traffic. Traffic retains its original physics objects. Buildings, sidewalks, shopfronts, poles and signs remain spatially batched meshes. Dense facades now include reflective window geometry.
- Wet-road planar reflections using a mirrored camera. Reflections update at reduced resolution and frequency. Ultra also uses a screen-space reflection trace on upward-facing wet surfaces.
- HDR bloom, filmic tone mapping, color grading, depth-based ambient occlusion, height-dependent scattering, depth-masked sun shafts, soft shadows, and MSAA.
- A timed day/night and weather cycle, manual weather presets, rain particles, wetness, pooled streetlights, vehicle headlights and brake emission. Headlight scattering uses depth-faded cone geometry.
- Ultra camera-motion blur at driving speed and a subtle depth-of-field effect in the front exterior camera.

The current world uses procedural models and the existing map data. The generated PBR maps derive from the existing albedo and are approximate. The system does not include scanned assets or a new geographic survey. The screen-space effects cannot reflect off-screen geometry. The planar reflection applies to flat roads, and glass uses environment reflections. Atmospheric scattering is integrated along the view ray, while building occlusion of sunlight is approximated by screen-space depth masks.

## Graphics menu

In Play Mode, select a vehicle and tap **GRAPHICS** under the camera and steering controls. Tap the quality row to cycle Low, Medium, High and Ultra. Tap the weather row to cycle Auto, Day, GoldenHour, Night, Rain and Fog. Close the panel to drive. Quality is saved in PlayerPrefs. Auto runs an approximately eight-minute cycle.

| Preset | Rendering |
| --- | --- |
| Low | Standard materials, short shadows, MSAA, reduced instance distances. No post-processing. |
| Medium | HDR bloom and grading, rain and headlight scattering, two nearby streetlights. |
| High | Medium plus SSAO, atmospheric scattering, sun shafts and wet planar reflections at 256 px. |
| Ultra | High plus 512 px reflections, wet SSR, motion blur, front-view depth of field and up to eight streetlights. |

## Unity Editor test

1. Open the existing project in Unity 6000.7.1f1. Allow the import and script compilation to finish. Check **Edit > Project Settings > Player > Other Settings > Color Space** is Linear.
2. Open `Assets/Scenes/Main.unity`. The scene contains Bootstrap and generates the world in Play Mode. Use **RawalpindiDrive > Setup Scene** only if the scene is missing. That menu replaces the scene at the same path.
3. Open **Window > General > Console**, clear it, and run **RawalpindiDrive > Validate Graphics Shaders**. Check for errors and the `Graphics shader validation errors: 0` message.
4. Press Play, select the bike, then the Mehran. Check both vehicles, driving, handbrake, horn, reset, camera and gear changes. Open GRAPHICS and cycle each quality setting. Check for pink materials and Console errors.
5. Select Rain on High and Ultra. Wait several seconds for wetness to increase. Drive past lights and inspect the road reflection. Select Night and Fog to check lights and scattering. Select GoldenHour to check warm lighting. Use Front View on Ultra to inspect depth of field.
6. Go online, accept a ride, follow the GPS to pickup and drop-off, and verify the fare and area notification. Watch the Console throughout. Repeat with the other vehicle type.
7. Switch to Android in **File > Build Profiles**, then build an APK for a physical device. Check Vulkan and GLES3 if both are included. Use the Unity Profiler and device frame timing for at least several minutes in a dense market and rain. Start with Medium, reduce to Low if necessary, and measure against the 33.3 ms frame budget for 30 FPS.

## Verification status

The runtime and Editor C# assemblies were compiled using the project's Unity Roslyn references. All three shader entry-point sets passed a standalone D3D11 compilation using Unity's include files. Run `Tools/validate-d3d-shaders.ps1` to repeat that check on Windows.

Unity batch mode exited before the Editor validation ran after a licensing access-token error. The standalone shader check does not validate Unity-generated variants, GLES3 or Vulkan. Play Mode, visual results, ride flow, Android builds and the 30 FPS target remain unverified. Use the Editor and device steps above to verify them.

## Source

The complete changed code is in [GRAPHICS-CHANGED-SOURCE.md](GRAPHICS-CHANGED-SOURCE.md). Regenerate it with `Tools/export-graphics-source.ps1` after edits. PBR textures are in `Assets/Resources/PBR` and their generator is `Tools/generate-pbr.ps1`. Native Unity materials and import metadata are stored alongside the assets. The Linear color-space setting is in `ProjectSettings/ProjectSettings.asset`.
