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
        if (!owner || string.IsNullOrEmpty(objective)) return;

        // A non-interactive box only needs to be drawn on Repaint.
        Event current = Event.current;
        if (current == null || current.type != EventType.Repaint) return;

        // Start a fresh stack for each frame. If the editor repaints a second
        // time in the same frame, a repeated owner begins the next pass.
        if (frame != Time.frameCount || drawnOwners.Contains(owner))
        {
            frame = Time.frameCount;
            nextRow = 0;
            drawnOwners.Clear();
        }

        drawnOwners.Add(owner);
        float width = Mathf.Max(1f, Mathf.Min(BoxWidth, Screen.width - 2f * Margin));
        float y = Margin + nextRow * (BoxHeight + Gap);
        GUI.Box(new Rect(Margin, y, width, BoxHeight), objective);
        nextRow++;
    }
}
