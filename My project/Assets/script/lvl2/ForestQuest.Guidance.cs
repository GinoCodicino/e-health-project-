using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Indicatori, messaggi a schermo e gizmo.
public partial class ForestQuest
{
    // ---------- Segnale in scena (anello, raggio di luce, distanza) ----------
    // Generato soltanto durante Play. Non aggiunge collider o asset alla scena.
    Transform MarkerTarget()
    {
        if (CurrentStage == Stage.FindRoofPieces) return roofSearchArea;
        if (CurrentStage == Stage.RepairRoof) return housePoint;
        return null;
    }
    bool InMarkerRange(Transform target)
    {
        if (target == null || player == null) return false;
        if (CurrentStage == Stage.FindRoofPieces) return Vector3.Distance(player.transform.position, target.position) <= searchRadius;
        return Near(target);
    }
    void UpdateMarker()
    {
        Transform target = MarkerTarget();
        bool visible = showMarker && target != null && player != null && !IsOpen;
        if (!visible) { if (marker != null) marker.SetActive(false); return; }
        if (marker == null) CreateMarker();
        marker.SetActive(true);
        marker.transform.position = target.position;
        float distance = Vector3.Distance(player.transform.position, target.position);
        float radius = CurrentStage == Stage.FindRoofPieces ? Mathf.Max(searchRadius, markerRadius) : markerRadius;
        if (CurrentStage == Stage.FindRoofPieces)
            markerLabel.text = "ROOF BEAMS " + piecesFound + "/" + Mathf.Clamp(piecesToFind, 1, 6) + "\n"
                + (InMarkerRange(target) ? "Search the bushes" : Mathf.CeilToInt(distance) + " m");
        else
            markerLabel.text = "REPAIR THE ROOF\n" + Mathf.CeilToInt(distance) + " m" + (Near(target) ? "\n[E] Repair" : "");
        markerLabel.transform.localPosition = Vector3.up * (markerHeight + .35f);
        markerLabel.color = markerColor;
        for (int i = 0; i < 48; i++)
        {
            float angle = i * Mathf.PI * 2f / 48;
            markerRing.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, .10f, Mathf.Sin(angle) * radius));
        }
        markerBeam.SetPosition(0, Vector3.up * .15f);
        markerBeam.SetPosition(1, Vector3.up * markerHeight);
        markerRing.startColor = markerRing.endColor = markerColor;
        markerBeam.startColor = markerBeam.endColor = markerColor;
    }
    void CreateMarker()
    {
        marker = new GameObject("Quest_Marker_Runtime");
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            markerMaterial = new Material(shader);
            markerMaterial.color = markerColor;
        }
        markerRing = MarkerLine("GroundRing", 48, .08f, true);
        markerBeam = MarkerLine("Beacon", 2, .07f, false);
        GameObject text = new GameObject("MarkerLabel");
        text.transform.SetParent(marker.transform, false);
        markerLabel = text.AddComponent<TextMeshPro>();
        if (MushroomUI.Font != null) markerLabel.font = MushroomUI.Font;
        markerLabel.text = "";
        markerLabel.fontSize = 3f;
        markerLabel.alignment = TextAlignmentOptions.Center;
        markerLabel.rectTransform.sizeDelta = new Vector2(8, 3);
    }
    LineRenderer MarkerLine(string name, int count, float width, bool loop)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(marker.transform, false);
        LineRenderer line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = false; line.positionCount = count; line.loop = loop;
        line.widthMultiplier = width;
        if (markerMaterial != null) line.sharedMaterial = markerMaterial;
        line.startColor = line.endColor = markerColor;
        return line;
    }
    protected virtual void LateUpdate()
    {
        if (marker == null || !marker.activeSelf || markerLabel == null) return;
        Camera camera = Camera.main;
        if (camera != null) markerLabel.transform.rotation = camera.transform.rotation;
    }
    void OnGUI()
    {
        if (player == null) return;
        if (Time.unscaledTime < toastUntil && !string.IsNullOrEmpty(toast))
            GUI.Box(new Rect(Screen.width / 2 - 230, Screen.height / 2 - 150, 460, 44), toast);
        if (IsOpen) return;
        Transform target = MarkerTarget();
        if (target != null)
        {
            float distance = Vector3.Distance(player.transform.position, target.position);
            string objective = CurrentStage == Stage.FindRoofPieces
                ? "OBJECTIVE: Find the roof beams (" + piecesFound + "/" + Mathf.Clamp(piecesToFind, 1, 6) + ")\nFollow the marker - " + Mathf.CeilToInt(distance) + " m"
                : "OBJECTIVE: Repair the roof\nReturn to the house - " + Mathf.CeilToInt(distance) + " m";
            GUI.Box(new Rect(20, 20, 420, 58), objective);
            // Etichetta sullo schermo per localizzare il punto anche a distanza.
            Camera camera = Camera.main;
            if (camera != null && !InMarkerRange(target))
            {
                Vector3 screen = camera.WorldToScreenPoint(target.position + Vector3.up * markerHeight);
                if (screen.z > 0)
                {
                    float x = Mathf.Clamp(screen.x, 110, Screen.width - 110);
                    float y = Mathf.Clamp(Screen.height - screen.y, 95, Screen.height - 115);
                    GUI.Box(new Rect(x - 100, y - 20, 200, 40), (CurrentStage == Stage.FindRoofPieces ? "ROOF BEAMS - " : "HOUSE - ") + Mathf.CeilToInt(distance) + " m");
                }
                else GUI.Box(new Rect(Screen.width / 2 - 160, 90, 320, 35), "Turn around to find the marker");
            }
        }
        string text = CurrentStage == Stage.FindRoofPieces && NearestBush() >= 0 ? "E / Click - Search the bush" :
            CurrentStage == Stage.RepairRoof && Near(housePoint) ? "E - Repair the roof" :
            Near(transform) ? "E - Talk to " + speakerName : "";
        if (text != "") GUI.Box(new Rect(Screen.width / 2 - 170, Screen.height - 85, 340, 42), text);
    }
    // Mostra nell'editor l'area di ricerca quando selezioni l'NPC.
    void OnDrawGizmosSelected()
    {
        if (roofSearchArea == null) return;
        Gizmos.color = new Color(1f, .75f, .2f);
        Vector3 c = roofSearchArea.position;
        for (int i = 0; i < 48; i++)
        {
            float a0 = i * Mathf.PI * 2f / 48f, a1 = (i + 1) * Mathf.PI * 2f / 48f;
            Gizmos.DrawLine(c + new Vector3(Mathf.Cos(a0), .1f, Mathf.Sin(a0)) * searchRadius, c + new Vector3(Mathf.Cos(a1), .1f, Mathf.Sin(a1)) * searchRadius);
        }
    }
}
