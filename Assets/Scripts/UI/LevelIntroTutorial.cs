using UnityEngine;
using UnityEngine.InputSystem;

// Attach to the authored, initially active tutorial panel in Level1.
public sealed class LevelIntroTutorial : MonoBehaviour
{
    private static bool requested;
    private bool ownsPause;
    private float previousTimeScale;

    public static bool IsOpen { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        requested = false;
        IsOpen = false;
    }

    public static void RequestForNewGame() => requested = true;

    private void Awake()
    {
        if (!requested)
        {
            gameObject.SetActive(false);
            return;
        }

        requested = false;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        ownsPause = true;
        IsOpen = true;
    }

    private void LateUpdate()
    {
        if ((Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame) ||
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame))
            gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (!ownsPause) return;
        ownsPause = false;
        IsOpen = false;
        Time.timeScale = previousTimeScale;
    }
}
