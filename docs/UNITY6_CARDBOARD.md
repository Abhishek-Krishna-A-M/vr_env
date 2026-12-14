# Run and build MyRoom with Unity 6 and Cardboard XR

This project has been migrated from the retired Google VR SDK to **Google Cardboard XR Plugin for Unity v1.36.0**. The supported Editor version is **Unity 6000.7.0f1**.

## 1. Requirements

- Unity **6000.7.0f1**
- **Android Build Support** for that Editor
- **OpenJDK 17**
- **Android NDK r27c**
- Android SDK with:
  - Platform **API 35** or newer
  - Build Tools **36.0.0** or newer
  - Platform Tools **37.0.1** or newer
  - Command-line Tools **21.0**
- Git available on `PATH` (Unity Package Manager downloads Cardboard from GitHub)
- An ARM64 Android phone running **Android 8.0 / API 26** or newer for device testing

On this machine, the tools are installed at:

```text
Unity CLI:       /home/ak/.local/bin/unity
Unity Editor:    /home/ak/Unity/Hub/Editor/6000.7.0f1/Editor/Unity
OpenJDK 17:      /home/ak/Unity/Hub/Editor/6000.7.0f1/Editor/Data/PlaybackEngines/AndroidPlayer/OpenJDK
NDK r27c:        /home/ak/Unity/Hub/Editor/6000.7.0f1/Editor/Data/PlaybackEngines/AndroidPlayer/NDK
Android SDK:     /home/ak/Android/Sdk
```

The Editor's default `AndroidPlayer/SDK` location is linked to `/home/ak/Android/Sdk`, so duplicate SDK installations are not needed.

## 2. Open and run in the Unity Editor

1. Start Unity Hub and add/open this project with **Unity 6000.7.0f1**.
2. Wait for Unity Package Manager to finish importing packages, including `com.google.xr.cardboard`.
3. Open **`Assets/Scenes/MyRoom.unity`**.
4. In the Unity menu, choose **Cardboard → Configure Project and Repair Scenes**. This configures Android/Cardboard settings, removes obsolete missing-script stubs, repairs prefabs, enables walk mode, and adds the tracked camera driver.
5. Press **Play**.

### Editor controls

| Action | Control |
|---|---|
| Look around | Hold **right mouse button** and drag |
| Aim | Look at an object with the center reticle |
| Select/interact | **Left click** |
| Walk | Hold **left mouse button** while `WALK` is active |
| Fly | Select Fly in the UI, then hold **left mouse button** |
| Change interaction mode | Gaze at a mode button and left click |

`MyRoom` starts in **WALK** mode. UI mode buttons can enable teleport, fly, furniture, food, translation, rotation, scaling, and drag modes where supported by the original game.

## 3. Build an APK in the Unity Editor

1. Run **Cardboard → Configure Project and Repair Scenes** once after pulling new changes.
2. Open **File → Build Settings**.
3. Select **Android** and choose **Switch Platform**.
4. Ensure **`Assets/Scenes/MyRoom.unity`** is the enabled scene. Other practice scenes are not required in the APK.
5. Check **Player Settings**. The setup command configures:
   - Default orientation: **Landscape Left**
   - Minimum API Level: **26**
   - Target API Level: **35**
   - Graphics API: **OpenGLES3**
   - Scripting Backend: **IL2CPP**
   - Target Architecture: **ARM64**
   - Active Input Handling: **Both**
   - Application Entry Point: **Activity**
   - Optimized Frame Pacing: **disabled**
6. Choose **Build** and write the APK to **`Build/Android/MyRoom.apk`**.
7. Sign the APK before installing it. See **Debug signing** below.

Do not use the expired Google VR/Instant Preview menu options from old tutorials. They are replaced by the current Cardboard XR setup.

## 4. Configure, validate, and build from the CLI

Set the environment on this machine:

```bash
cd /home/ak/projects/VR-Unity-MyFirstRoom

export UNITY_CLI="$HOME/.local/bin/unity"
export JAVA_HOME="$HOME/Unity/Hub/Editor/6000.7.0f1/Editor/Data/PlaybackEngines/AndroidPlayer/OpenJDK"
export ANDROID_SDK_ROOT="$HOME/Android/Sdk"
export ANDROID_HOME="$ANDROID_SDK_ROOT"
export ANDROID_NDK_ROOT="$HOME/Unity/Hub/Editor/6000.7.0f1/Editor/Data/PlaybackEngines/AndroidPlayer/NDK"
export PATH="$JAVA_HOME/bin:$ANDROID_SDK_ROOT/platform-tools:$PATH"
```

### Import and configure the project

```bash
"$UNITY_CLI" run . -- \
  -executeMethod CardboardProjectSetup.ConfigureProject \
  -nographics \
  -logFile ./Logs/cardboard-configure.log
```

A successful run prints `VR_SETUP_CONFIGURED` in the log.

### Validate scene setup

```bash
"$UNITY_CLI" run . -- \
  -executeMethod CardboardProjectSetup.Validate \
  -nographics \
  -logFile ./Logs/cardboard-validate.log
```

Validation checks missing scripts, missing prefabs, the tracked camera, Cardboard input/startup objects, and walk mode. Success prints:

```text
VR_SETUP_VALIDATION_PASSED
```

To verify every furniture and food spawn path (and automatically delete the test objects), run:

```bash
"$UNITY_CLI" run . -- \
  -executeMethod CardboardProjectSetup.ValidateSpawning \
  -nographics \
  -logFile ./Logs/spawn-validate.log
```

Success prints `VR_SPAWN_VALIDATION_PASSED`. For student instructions on duplicating and editing scenes, adding environment geometry, and wiring new spawn buttons, see [Class guide: edit scenes and create your own VR environment](CLASS_SCENE_EDITING.md).

### Build the APK

```bash
"$UNITY_CLI" run . -- \
  -executeMethod CardboardProjectSetup.BuildAndroid \
  -nographics \
  -logFile ./Logs/android-build.log
```

Success prints:

```text
ANDROID_BUILD_SUCCEEDED: /home/ak/projects/VR-Unity-MyFirstRoom/Build/Android/MyRoom.apk
```

Unity's output may be **unsigned**. Sign it as described below before installation. The Unity CLI manages `-quit` itself; do not add that flag to these `unity run` commands.

## 5. Debug-sign the APK

For local testing, use Android's debug key. It is **not suitable for Play Store publishing**.

If `~/.android/debug.keystore` does not exist, create it once:

```bash
"$JAVA_HOME/bin/keytool" -genkeypair \
  -keystore "$HOME/.android/debug.keystore" \
  -storepass android \
  -alias androiddebugkey \
  -keypass android \
  -keyalg RSA \
  -keysize 2048 \
  -validity 10000 \
  -dname 'CN=Android Debug,O=Android,C=US'
```

Sign and verify:

```bash
"$ANDROID_SDK_ROOT/build-tools/36.0.0/apksigner" sign \
  --ks "$HOME/.android/debug.keystore" \
  --ks-pass pass:android \
  --key-pass pass:android \
  --out Build/Android/MyRoom-debug.apk \
  Build/Android/MyRoom.apk

"$ANDROID_SDK_ROOT/build-tools/36.0.0/apksigner" verify \
  --verbose \
  Build/Android/MyRoom-debug.apk
```

For a production release, create and protect a separate upload keystore and use your normal release-signing process. Do not commit keystore files or passwords.

## 6. Install and test on an Android phone

1. Enable **Developer options** and **USB debugging** on the phone.
2. Connect it by USB and accept the phone's debugging prompt.
3. Check that ADB sees it:

   ```bash
   "$ANDROID_SDK_ROOT/platform-tools/adb" devices
   ```

4. Install the signed APK:

   ```bash
   "$ANDROID_SDK_ROOT/platform-tools/adb" install -r \
     /home/ak/projects/VR-Unity-MyFirstRoom/Build/Android/MyRoom-debug.apk
   ```

The currently prepared test APK at `Build/Android/MyRoom.apk` is already debug-signed. To install that exact file:

```bash
/home/ak/Android/Sdk/platform-tools/adb install -r \
  /home/ak/projects/VR-Unity-MyFirstRoom/Build/Android/MyRoom.apk
```

On first launch, Cardboard may ask you to scan the viewer's QR code.

### Device controls

| Action | Cardboard control |
|---|---|
| Look around | Move your head; the phone gyroscope drives the tracked camera |
| Aim | Center the reticle on an object |
| Select/interact | Press the headset's capacitive screen-touch button |
| Walk/fly | Hold the headset button while that mode is active |
| Recenter | Hold the trigger for about three seconds |
| Close/gear | Use the Cardboard UI areas; these are excluded from gameplay input |

## 7. Troubleshooting

### Nothing moves in Play mode

Run **Cardboard → Configure Project and Repair Scenes**, then verify that the Player's `activeMode` is `WALK`. Hold left mouse in the Editor or the headset button on Android. Use right-mouse drag in the Editor to change gaze direction.

### Missing prefab or missing script errors

The retired Google VR SDK is intentionally not restored. Run the configure command to repair the scenes and resave the compatibility prefabs. Then run the validation command.

### `Detected outdated SDK Platform Tools version 0.0`

Unity 6000.7 cannot parse the output from the newer deprecated `sdkmanager` included in some `cmdline-tools/latest` installations. Keep **cmdline-tools 21.0** visible to Unity. On this machine:

- `cmdline-tools/latest` points to `21.0`.
- The incompatible newer tools were moved outside `Android/Sdk/cmdline-tools` and preserved in `/home/ak/.cache/unity-android-deps/cmdline-tools-latest-23.0-backup`.

Do not keep another newer cmdline-tools directory inside the SDK while building with this Unity version.

### `Not a signed jar file` or Android refuses to install

Sign with `apksigner` and verify the signature. An unsigned Unity APK cannot be installed normally on Android.

### Package download fails

Ensure `git` is installed and available on `PATH`, then let Unity Package Manager resolve packages again. Cardboard is pinned to `v1.36.0` in `Packages/manifest.json`; its resolved commit is recorded in `Packages/packages-lock.json`.

### Phone is not shown by `adb devices`

Check the cable, USB debugging setting, and authorization dialog on the phone. Try `adb kill-server` followed by `adb start-server`, then reconnect.

## 8. Useful project files

- `Assets/Editor/CardboardProjectSetup.cs` — CLI/menu setup, validation, scene repair, and Android build method
- `Assets/Scripts/CardboardInput.cs` — Cardboard trigger plus Editor mouse/touch input
- `Assets/Scripts/CardboardStartup.cs` — Cardboard startup, recentering, QR/device parameters, and close/gear handling
- `Assets/Scripts/EditorHeadLook.cs` — Editor right-mouse head emulation
- `Assets/GoogleVR/README.md` — purpose of the replacement prefabs
- `Assets/Plugins/Android/` — required Gradle dependencies and AndroidX/Jetifier settings

The generated `Build/` directory, logs, recovery data, and local SDK/JDK/NDK installations are not committed to version control.
