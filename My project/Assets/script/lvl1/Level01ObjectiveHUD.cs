using System.Collections.Generic;
using UnityEngine;

// Visual-only IMGUI layout shared by the three Level 1 NPCs.
// The NPCs retain full control of when their objectives are displayed.
public static class Level01ObjectiveHUD
{
    private const float Margin = 20f;
    private const float BoxWidth = 420f;
    private const float BoxHeight = 58f;
    private const float Gap = 8f;

    private static int frame = -1;
    private static int nextRow;
    private static readonly HashSet<MonoBehaviour> drawnOwners = new HashSet<MonoBehaviour>();

    public static void Draw(MonoBehaviour owner, string objective)
    {
    }
}
