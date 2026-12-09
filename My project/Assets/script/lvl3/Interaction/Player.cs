using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The player of the current scene, found in one place: searched once, then kept.
/// Searched again when the scene changed (Level3_grandpa / Level3_ClimbGame) or the player was destroyed.
/// Null while there is no player in the scene.
/// </summary>
public static class Player
{
    private static playercontroller controller;
    private static Scene scene;

    public static playercontroller Controller
    {
        get
        {
            Scene active = SceneManager.GetActiveScene();
            if (controller == null || scene != active)
            {
                controller = Object.FindAnyObjectByType<playercontroller>();
                scene = active;
            }
            return controller;
        }
    }

    public static Transform Transform
    {
        get
        {
            playercontroller c = Controller;
            return c != null ? c.transform : null;
        }
    }

    // statics survive between Play sessions without a domain reload
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearOnPlay()
    {
        controller = null;
        scene = default;
    }
}
