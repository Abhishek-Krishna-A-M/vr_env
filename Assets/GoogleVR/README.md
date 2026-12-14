# Unity 6 compatibility replacements

The original Google VR SDK is retired and does not compile in Unity 6. This folder now contains only lightweight prefabs whose GUIDs and root transform IDs match the original project, so existing scene references remain valid.

- `GvrEventSystem`: Unity `EventSystem`, `StandaloneInputModule`, and Cardboard startup handling.
- `GvrControllerMain`: Cardboard viewer trigger plus mouse/touch input.
- `GvrEditorEmulator`: right-mouse-drag head emulation in the Editor.
- `GvrReticlePointer`: compatibility container; the active Main Camera's existing `GazeSystem` and `Reticle` provide gaze interaction.
- `GvrHeadset`: compatibility container; head tracking is provided by `TrackedPoseDriver` on the active Main Camera.
- `GvrInstantPreviewMain`: compatibility container. The retired Instant Preview streaming service is not included.

Android VR is provided by `com.google.xr.cardboard` v1.36.0.
