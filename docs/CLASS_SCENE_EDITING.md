# Class guide: edit scenes and create your own VR environment

This guide is for students building an environment from the working `MyRoom` example. Basic environment editing requires **no new C# code**.

For Android/APK instructions, also read [Run and build MyRoom with Unity 6 and Cardboard XR](UNITY6_CARDBOARD.md).

## 1. Make a safe copy before editing

1. Open the project in **Unity 6000.7.0f1**.
2. In the Project window, open `Assets/Scenes`.
3. Right-click `MyRoom.unity` and choose **Duplicate** (`Ctrl+D` / `Cmd+D`).
4. Rename the copy, for example `Classroom.unity`, `Bedroom.unity`, or `Museum.unity`.
5. Open the new scene and work in that copy. Keep `MyRoom.unity` as a working reference.

Do not rename or move assets outside Unity. Unity uses the `.meta` files and GUIDs to connect scenes, scripts, prefabs, and materials.

## 2. Objects the scene needs

A duplicated `MyRoom` scene already contains these systems. Keep them unless you know how to replace them.

| Object/system | Required components | Purpose |
|---|---|---|
| `Player` | `Player` | Locomotion, selected mode, active furniture/food prefabs |
| Active `Main Camera` | `Camera`, `GazeSystem`, `TrackedPoseDriver`, `AudioListener` | View, gaze raycasts, and Android head tracking |
| `Reticle` under the active camera | `MeshRenderer`, collider on Ignore Raycast layer | Visible gaze target |
| `GvrControllerMain` | `CardboardInput` | Cardboard trigger and Editor mouse input |
| `GvrEventSystem` | `EventSystem`, `StandaloneInputModule`, `CardboardStartup` | UI events and Cardboard startup/recenter/QR handling |
| `GvrEditorEmulator` | `EditorHeadLook` | Right-mouse head emulation in the Editor |
| `Floor` | `Floor` and a `Collider` | Teleport and furniture placement |
| Mode/furniture/food panels | `VRCanvas` and the appropriate button scripts | Gaze-selectable interface |

There may be an old inactive second camera from the original project. Do not enable it. The active camera must be tagged `MainCamera`; only one enabled camera should have that tag.

## 3. Build the environment geometry

1. In the Hierarchy, create an empty GameObject named `ClassroomEnvironment`.
2. Create your floor, walls, ceiling, windows, and decorations as children of it. Empty organizational objects make the scene much easier to edit.
3. For simple block-out geometry, use **GameObject → 3D Object → Cube** and edit its scale:
   - Floor example: position `(0, -0.05, 0)`, scale `(10, 0.1, 10)`.
   - Wall example: scale `(0.1, 3, 10)` and position it at the room boundary.
4. Apply materials by dragging a material onto the object, or use existing materials under `Assets/Imports`.
5. Add a **Directional Light** for general illumination. Additional lights can be added with **GameObject → Light**, but keep mobile performance in mind.

### Colliders

- Primitive cubes already include a `BoxCollider`.
- Colliders let the gaze system detect objects and let the player interact with them.
- Decorative objects do not all need colliders. Keep colliders on floors, walls, tables, buttons, and interactive objects.
- Avoid very detailed mesh colliders on mobile unless they are necessary.

## 4. Make a floor that supports teleport and furniture spawning

The floor needs **both** a collider and the project's `Floor` script.

1. Select the floor object.
2. Confirm it has a `BoxCollider` or another suitable collider.
3. In the Inspector, choose **Add Component** and add **`Floor`** (`Assets/Scripts/Floor.cs`).
4. Keep `isTransformable` unchecked for a normal floor.
5. Select the `Player` and assign this floor object to the Player's **`floor`** field if it is not already assigned.

A visible plane without a collider and `Floor` script cannot spawn furniture or receive teleport clicks.

## 5. Add furniture to the scene

### Place a model directly

1. Drag a prefab from `Assets/Imports/Furniture` into the Hierarchy.
2. Use the Move/Rotate/Scale tools to position it.
3. Add a collider if you want to gaze at or move it.
4. Keep its pivot point in mind: some models, especially lamps, need a small Y-position adjustment.

### Make a furniture object movable/scalable/rotatable

1. Add the project's **`GazeableObject`** component.
2. Enable **`isTransformable`**.
3. Add a collider.
4. Add **`cakeslice.Outline`** to the object (the imported OutlineEffect package provides it). The outline component can be on the object itself or a child; it must exist when `isTransformable` is enabled.
5. Use the scene's Translate/Rotate/Scale UI modes and gaze at the object.

The existing Main Camera already has the `OutlineEffect` component required by this system.

## 6. Add tables and food placement

A table used for food spawning needs a collider and the project's `Table` script.

1. Drag a table model into the scene, or use the existing table prefab at:
   `Assets/Imports/Furniture/Table and chair/Table/Prefab/Table.prefab`.
2. Ensure the table or the relevant tabletop collider has **`Table`** (`Assets/Scripts/Table.cs`) attached.
3. Ensure that same object has a collider so the gaze raycast can hit it.
4. Select the `Player` and confirm **`tablePrefabObject`** references the default `Table.prefab`. Food scaling uses this reference.
5. Gaze at a food button to select food, then gaze at the tabletop and press to place it.

`Table.OnPress` requires `hitInfo.collider.GetComponent<Table>()` to be non-null. If the collider is on a different child, put the `Table` component on that same collider object or adjust the hierarchy carefully.

## 7. Create or change furniture and food spawn buttons

The easiest method is to duplicate a working button instead of creating one from scratch.

1. Expand the existing furniture or food UI panel in the Hierarchy.
2. Duplicate a `FurnitureButton` or `FoodButton` object.
3. Rename it and edit its label, icon, position, and size.
4. Keep its `Image`, collider, and gaze-button script.
5. Drag the desired prefab into the button's **`prefab`** field.
6. Choose the matching enum value:

| Button script | Available types | Purpose |
|---|---|---|
| `FurnitureButton` | `Chair`, `Table`, `Lamp` | Selects the prefab and placement behavior; Lamp receives a height offset |
| `FoodButton` | `Beer`, `Chicken`, `Pie` | Selects the prefab and any type-specific height adjustment |

For a different model, you can reuse the closest existing type. For example, a stool can use `Chair`, and an apple can use `Pie` if its placement offset is appropriate. New enum types require small code changes and are not necessary for a basic class environment.

### Spawning workflow

- Furniture: select a furniture button, gaze at the floor, press the trigger.
- Food: select a food button, gaze at a valid tabletop, press the trigger.
- The selected prefab comes from the button; the floor/table supplies the placement point.

## 8. Add or edit UI panels

1. Duplicate an existing panel instead of starting with a blank Canvas when possible.
2. Keep a **`VRCanvas`** component on the panel.
3. Keep mode buttons derived from `ModeButton`, furniture buttons derived from `FurnitureButton`, and food buttons derived from `FoodButton`.
4. Buttons need a collider for `GazeSystem` raycasts and an `Image` for `GazeableButton`.
5. `VRCanvas.LookAtPlayer` makes the panel face the player. If you move the player or panel, test its position and readability again.

Do not put ordinary interactive objects on the Ignore Raycast layer (`2`). The existing reticle uses that layer so it does not block the gaze ray.

## 9. Save, test, and validate

1. Save the scene with `Ctrl+S` / `Cmd+S`.
2. Press **Play**.
3. Hold **right mouse** and drag to look around.
4. Test walking, teleporting, every furniture button, every food button, and object transformations.
5. Run **Cardboard → Configure Project and Repair Scenes** after pulling project updates or changing back to `MyRoom`.

For `MyRoom`, CLI validation is available:

```bash
/home/ak/.local/bin/unity run . -- \
  -executeMethod CardboardProjectSetup.Validate \
  -nographics \
  -logFile ./Logs/scene-validate.log
```

To test all six furniture/food spawn paths and automatically remove the spawned test objects:

```bash
/home/ak/.local/bin/unity run . -- \
  -executeMethod CardboardProjectSetup.ValidateSpawning \
  -nographics \
  -logFile ./Logs/spawn-validate.log
```

Successful spawning prints `VR_SPAWN_VALIDATION_PASSED`. The spawning validator expects the furniture and food buttons, floor, and table to exist, so a custom scene without those systems should be tested manually in Play mode instead.

## 10. Include your scene in an APK

### Unity Editor

1. Open your custom scene.
2. Open **File → Build Settings**.
3. Choose **Add Open Scenes**.
4. Disable `MyRoom.unity` if you want only your custom scene in the APK.
5. Select Android, switch platform if necessary, and build.
6. Debug-sign and install as described in [UNITY6_CARDBOARD.md](UNITY6_CARDBOARD.md).

### CLI builds

The CLI method intentionally builds `MyRoom` by default. To build your custom scene, change this constant in `Assets/Editor/CardboardProjectSetup.cs`:

```csharp
private const string MainScenePath = "Assets/Scenes/MyRoom.unity";
```

For example:

```csharp
private const string MainScenePath = "Assets/Scenes/Classroom.unity";
```

Then run the Configure, Validate (where applicable), and BuildAndroid commands from the build guide. Restore the constant when you want to build `MyRoom` again.

## 11. Suggested class exercise

A small complete assignment could require students to:

- Duplicate `MyRoom` and rename the scene.
- Create a floor, three walls, and one ceiling opening.
- Add at least three furniture models and one table.
- Make one furniture object movable and scalable.
- Add or modify one furniture spawn button and one food spawn button.
- Add lighting appropriate to the environment.
- Test locomotion and every spawn button in Play mode.
- Build, debug-sign, install, and demonstrate the APK on a phone/Cardboard viewer.
- Write down any device-specific issues and how they fixed them.

## 12. Common mistakes

- **Button selects but no furniture appears:** the floor is missing its `Floor` component or collider.
- **No food appears:** the tabletop is missing `Table` or its collider, or the button's prefab field is empty.
- **Gaze does nothing:** the object lacks a collider, the active Main Camera lacks `GazeSystem`, or `CardboardInput` is missing.
- **Head look does not work in the Editor:** use right-mouse drag and keep `EditorHeadLook`/`GvrEditorEmulator` active.
- **Head tracking does not work on Android:** confirm Cardboard XR is enabled and the active camera has `TrackedPoseDriver`.
- **Pink materials:** a shader/material is missing or unsupported; reimport the asset and use a compatible Built-in Render Pipeline material.
- **Changes disappear:** you edited a temporary Play-mode scene. Exit Play mode before making permanent scene edits.
- **APK opens the wrong scene:** enable your custom scene in Build Settings or update `MainScenePath` for the CLI build.
