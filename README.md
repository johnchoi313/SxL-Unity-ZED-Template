# ZED multi-person zones

**Spatial Experience Design Lab** · Unity template

Make a section of the MM127 room light up when someone enters. A ZED camera drives tracked avatars, and three zones count the people inside them. You can test the zone logic separately from the camera.

## First run

1. Use a lab workstation with a compatible ZED camera, GPU and ZED SDK. Install Git so Unity can restore the Stereolabs dependency in [Packages/manifest.json](Packages/manifest.json). The [included samples](Assets/Samples/ZED%20SDK/5.5.0/) are from version 5.5.0.
2. Add the repository root to Unity Hub with Unity **6000.7.1f1**. Let package import finish and open [BodyTrackingMulti Spatial Experience Lab](Assets/Scenes/BodyTrackingMulti%20Spatial%20Experience%20Lab.unity).
3. Connect the camera, close other viewers using it and press Play. The [ZED prefab](Assets/Prefabs/ZED.prefab) requests automatic body tracking and uses the [Player avatar](Assets/Prefabs/Player.prefab).
4. Walk into a zone. Select **Zones** and watch the corresponding **Num Players** field. With two people inside, expect a count of two. When one leaves the zone should remain bright until the second leaves.

## Test the zones without a camera

Once the project compiles, disable the ZED object in a copy of the scene. Create an empty GameObject, give it the **Player** tag and press Play. In the Scene view, move the object's pivot into a zone's Box Collider, including its vertical extent. Move it out again. No Rigidbody is required. Remove the test object and re-enable ZED before using live tracking.

| Tagged positions inside | Active | Opacity |
| --- | --- | --- |
| 0 | false | 0.15 |
| 1 or more | true | 0.85 |

## What counts as entering?

[ZoneManager.cs](Assets/Scripts/ZoneManager.cs) finds active GameObjects tagged `Player` each frame. In the supplied avatar the tag is on **mixamorig:Hips**. A hand can reach into a zone while the participant remains outside. Adding more tagged joints would count those joints separately.

The manager converts each position into the box's local coordinates and checks all three axes. Rotated boxes work. Other collider types use their world-space bounding boxes. Opacity switches immediately when occupancy changes.

## Troubleshooting and extensions

- **Package import fails.** Check Git availability and access to the Stereolabs repository. Keep the [package lockfile](Packages/packages-lock.json) with the project when sharing your setup.
- **Avatars appear but no zone activates.** Check the hips tag, the collider's height and the zone's Trigger reference. Compare the virtual room orientation with the camera's view.
- **Counts change but colors do not.** Check the Renderer on the collider object and whether its material supports transparency.

**Try a shared target.** Duplicate a zone, assign its collider to a new entry on Zones and use `GetPlayersInZone() >= 2` to activate a separate light only when two participants share the space.
