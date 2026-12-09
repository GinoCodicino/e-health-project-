using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A section of the route with its weather. All these values are "levers":
/// a future weather system can change them during the game.
/// </summary>
[Serializable]
public class WeatherSection
{
    public string name = "The weather is fine...";
    [Tooltip("Altitude where this section starts (m). It is also the checkpoint after a fall.")]
    public float startHeight;
    [Tooltip("Sky color at the horizon (the glow of the setting sun).")]
    public Color sky = new Color(0.95f, 0.58f, 0.4f);
    [Tooltip("Sky color at the very top (zenith).")]
    public Color skyTop = new Color(0.13f, 0.16f, 0.38f);
    [Tooltip("Color of the distance (fog, far mountains, clouds). Transparent = the horizon color.")]
    public Color fog = new Color(0.7f, 0.57f, 0.55f);
    [Tooltip("How visible the stars are (the clouds hide them in bad weather).")]
    [Range(0f, 1f)] public float stars = 1f;
    [Tooltip("Rain visible on screen.")]
    public bool rain;

    [Header("Climber")]
    [Tooltip("Multiplies stamina loss over time (cold, heat, rain).")]
    public float drainMultiplier = 1f;
    [Tooltip("Multiplies climbing speed (rain = slower).")]
    public float climbSpeedMultiplier = 1f;
    [Tooltip("Multiplies lane change speed (wet rock = slippery, slower to dodge).")]
    public float laneSwitchMultiplier = 1f;

    [Header("Hazards (per second or per wall slice)")]
    [Tooltip("Falling rocks, per second.")]
    public float rockRate = 0.25f;
    [Tooltip("Gusts that push one lane over, per second.")]
    public float gustRate;
    [Tooltip("Lightning strikes, per second.")]
    public float lightningRate;
    [Tooltip("Chance of a wet / icy patch on each wall slice.")]
    [Range(0f, 1f)] public float wetChance;
    [Tooltip("Chance of a water bottle on each wall slice.")]
    [Range(0f, 1f)] public float waterChance = 0.12f;

    /// <summary>Zenith; if skyTop was never set (transparent), a darker version of the horizon.</summary>
    public Color SkyTop => skyTop.a > 0f ? skyTop : sky * 0.55f;

    /// <summary>Distance color; if fog was never set (transparent), the horizon color.</summary>
    public Color Fog => fog.a > 0f ? fog : sky;
}

/// <summary>
/// The route's weather, split into sections by altitude.
/// The current section is chosen from the climber's height.
/// </summary>
public class ClimbWeather : MonoBehaviour
{
    public List<WeatherSection> sections = new List<WeatherSection>
    {
        // Same twilight as the base camp at the start, then the sky closes in as the weather turns.
        new WeatherSection { name = "Clear skies", startHeight = 0f,  sky = new Color(0.95f, 0.58f, 0.4f),  skyTop = new Color(0.13f, 0.16f, 0.38f), fog = new Color(0.7f, 0.57f, 0.55f),  rockRate = 0.25f, waterChance = 0.12f },
        new WeatherSection { name = "Wind",       startHeight = 30f, sky = new Color(0.82f, 0.5f, 0.42f),  skyTop = new Color(0.11f, 0.13f, 0.32f), fog = new Color(0.6f, 0.5f, 0.52f),   stars = 0.7f, drainMultiplier = 1.1f, rockRate = 0.3f, gustRate = 0.25f, waterChance = 0.15f },
        new WeatherSection { name = "Rain",       startHeight = 60f, sky = new Color(0.5f, 0.42f, 0.48f),  skyTop = new Color(0.09f, 0.1f, 0.2f),   fog = new Color(0.42f, 0.38f, 0.44f), stars = 0.15f, rain = true, drainMultiplier = 1.6f, climbSpeedMultiplier = 0.8f, laneSwitchMultiplier = 0.55f, rockRate = 0.6f, gustRate = 0.3f, wetChance = 0.55f, waterChance = 0.1f },
        new WeatherSection { name = "Storm",      startHeight = 90f, sky = new Color(0.26f, 0.23f, 0.31f), skyTop = new Color(0.04f, 0.04f, 0.09f), fog = new Color(0.22f, 0.21f, 0.27f), stars = 0f, rain = true, drainMultiplier = 1.8f, climbSpeedMultiplier = 0.8f, laneSwitchMultiplier = 0.5f, rockRate = 0.65f, gustRate = 0.35f, lightningRate = 0.4f, wetChance = 0.5f, waterChance = 0.12f },
    };

    public WeatherSection Current { get; private set; }
    public int CurrentIndex { get; private set; } = -1;

    /// <summary>Raised when entering a new section.</summary>
    public event Action<WeatherSection> OnSectionChanged;

    /// <summary>
    /// Updates the section from the altitude. Never goes back down a section during
    /// a climb (being knocked back after a hit must not restart the previous weather).
    /// </summary>
    public void UpdateForHeight(float height)
    {
        int index = IndexAt(height);
        if (index > CurrentIndex) SetSection(index);
    }

    /// <summary>Restarts from the section matching this altitude (start or checkpoint).</summary>
    public void ResetTo(float height) => SetSection(IndexAt(height));

    private int IndexAt(float height)
    {
        int index = 0;
        for (int i = 0; i < sections.Count; i++)
            if (height >= sections[i].startHeight) index = i;
        return index;
    }

    private void SetSection(int index)
    {
        CurrentIndex = index;
        Current = sections[index];
        OnSectionChanged?.Invoke(Current);
    }
}
