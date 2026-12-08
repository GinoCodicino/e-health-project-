using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The one way to stop the player during dialogues and cutscenes: he can't move or look around
/// (playercontroller and playerinputcontroller are disabled).
/// Each system locks with itself as owner and unlocks when it is done; the player is only free again
/// once nobody holds him any more (a dialogue ending during the song doesn't free him).
/// The mouse cursor is not handled here (DialogueRunner frees it for its choices).
/// </summary>
public static class PlayerControl
{
    private static readonly List<object> owners = new List<object>();

    /// <summary>Something holds the player (no prompt, E does nothing, can't move).</summary>
    public static bool IsLocked
    {
        get
        {
            ForgetDestroyedOwners();
            return owners.Count > 0;
        }
    }

    public static void Lock(object owner)
    {
        ForgetDestroyedOwners();
        if (owner == null || owners.Contains(owner)) return;
        owners.Add(owner);
        Apply(true);
    }

    public static void Unlock(object owner)
    {
        ForgetDestroyedOwners();
        if (!owners.Remove(owner)) return;
        if (owners.Count == 0) Apply(false);
    }

    private static void Apply(bool locked)
    {
        playercontroller controller = Player.Controller;
        if (controller == null) return;
        var input = controller.GetComponent<playerinputcontroller>();
        controller.enabled = !locked;
        if (input != null) input.enabled = !locked;
    }

    // an owner destroyed with its scene (a dialogue left open, a cutscene cut off) no longer holds the player
    private static void ForgetDestroyedOwners() => owners.RemoveAll(o => o is Object unityObject && unityObject == null);

    // statics survive between Play sessions without a domain reload
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearOnPlay() => owners.Clear();
}
