# Golf visual integration

The VW Golf MK7 GTI from the cached BxB Studio Multiversal Vehicle Controller Community demo replaces the visual in the free Mehran slot. The original `mehran` save ID and driving profile remain in use. The visual is copied without the source physics components, and its four wheel meshes follow the existing WheelColliders.

The model and dependencies are under `Assets/Resources/VehicleVisuals` and `Assets/ImportedCars/MVC`. The source controller and demo scenes were not imported. Confirm the asset and vehicle branding permissions for your intended release.

## Test in Unity

1. Open the existing project in Unity 6000.7.1f1 and wait for asset import and script compilation.
2. Run **RawalpindiDrive > Validate Golf Visual**. Look for a mesh count and zero errors in the Console.
3. Open `Assets/Scenes/Main.unity`, press Play, and select **Golf MK7 GTI Taxi** in the former Mehran slot.
4. Check the body, materials, wheel rotation, steering, braking, camera views and a ride pickup. Check the Console for missing references.

Unity batch validation could not complete because the licensing client reported an unavailable access token. Visual appearance and driving in Play Mode still need verification.
