using Google.XR.Cardboard;
using UnityEngine;

/// <summary>
/// Combines the Cardboard viewer trigger with mouse/touch input used by the
/// original gaze and locomotion scripts.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class CardboardInput : MonoBehaviour
{
    public static bool TriggerDown { get; private set; }
    public static bool TriggerHeld { get; private set; }
    public static bool TriggerUp { get; private set; }

    private bool wasHeld;

    private void Update()
    {
        bool legacyDown = false;
        bool legacyHeld = false;
        bool legacyUp = false;

#if !UNITY_ANDROID || UNITY_EDITOR
        legacyDown = Input.GetMouseButtonDown(0);
        legacyHeld = Input.GetMouseButton(0);
        legacyUp = Input.GetMouseButtonUp(0);
#endif

        // On Android, use only the Cardboard API so close/gear touches do not
        // leak through Unity's legacy touch-to-mouse simulation.
        bool cardboardDown = Api.IsTriggerPressed;
        bool cardboardHeld = Api.IsTriggerHeldPressed || cardboardDown;
        bool held = legacyHeld || cardboardHeld;

        TriggerDown = legacyDown || cardboardDown || (held && !wasHeld);
        TriggerHeld = held;
        TriggerUp = legacyUp || (!held && wasHeld);

        wasHeld = held;
    }

    private void OnDisable()
    {
        TriggerDown = false;
        TriggerHeld = false;
        TriggerUp = false;
        wasHeld = false;
    }
}
