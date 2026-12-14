using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// One shared Inspector asset for all scenes. No asset / disabled = no shortcut.
[CreateAssetMenu(fileName = "MinigameDebugSettings", menuName = "Game/Minigame Debug Settings")]
public sealed class MinigameDebugSettings : ScriptableObject
{
    [Header("Developer shortcuts (Editor / Development Build only)")]
    [Tooltip("Enable L to complete only the currently active minigame.")]
    public bool enableSkip = false;
    public bool level1 = true;
    public bool level2 = true;
    public bool level3Climb = false;
    [Tooltip("L also completes the current level 3 side quest step (Leo's pages, Ethan, summit litter).")]
    public bool level3SideQuests = true;

    /// <summary>Level number to pass to TryConsume for the level 3 side quests.</summary>
    public const int Level3SideQuests = 4;

    private static MinigameDebugSettings settings;
    private static bool loaded;
    private static int consumedFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        settings = null;
        loaded = false;
        consumedFrame = -1;
    }

    private static bool Allowed(int level)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!loaded)
        {
            settings = Resources.Load<MinigameDebugSettings>("MinigameDebugSettings");
            loaded = true;
        }
        if (settings == null || !settings.enableSkip) return false;
        return level == 1 ? settings.level1 :
               level == 2 ? settings.level2 :
               level == 3 ? settings.level3Climb :
               level == Level3SideQuests && settings.level3SideQuests;
#else
        return false;
#endif
    }

    // Call ONLY from the active game, after its state checks.
    public static bool TryConsume(int level, MonoBehaviour owner)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (owner == null || !owner.isActiveAndEnabled ||
            consumedFrame == Time.frameCount || !Allowed(level)) return false;
        bool pressed = false;
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        pressed = keyboard != null && keyboard.lKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        pressed |= Input.GetKeyDown(KeyCode.L);
#endif
        if (!pressed) return false;
        consumedFrame = Time.frameCount;
        Debug.Log("[Minigame Debug] L: " + owner.GetType().Name, owner);
        return true;
#else
        return false;
#endif
    }

    // Backup for the water game, which previously used an IMGUI key event.
    public static bool TryConsumeGui(int level, MonoBehaviour owner)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (owner == null || !owner.isActiveAndEnabled ||
            consumedFrame == Time.frameCount || !Allowed(level)) return false;
        Event e = Event.current;
        if (e == null || e.type != EventType.KeyDown || e.keyCode != KeyCode.L) return false;
        consumedFrame = Time.frameCount;
        e.Use();
        Debug.Log("[Minigame Debug] L: " + owner.GetType().Name, owner);
        return true;
#else
        return false;
#endif
    }
}
