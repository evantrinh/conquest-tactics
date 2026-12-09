using System.Collections.Generic;
using UnityEngine;

// The level shown behind the menu, to the right of the side panel: the real board with its units,
// pillar and sky. Each level is built the first time it is asked for and kept, so hovering is instant.
public class MenuPreview
{
    const float Pitch = 33f;           // matches the battle camera
    const float Yaw = 45f;
    const float Distance = 60f;
    const float HeightStep = 0.5f;
    const float ScreenCentre = 0.57f;  // how far up the screen the board sits, clear of the level card
    const float RiseTime = 0.25f;
    const float RiseDistance = 0.6f;
    const float WidthFit = 0.75f;      // below 1 lets the side corners run off, so the board is closer
    const float HeightFit = 1.2f;
    const float MaxViewSize = 15f;     // big maps are cropped instead of shrinking to specks

    class Diorama
    {
        public GameObject root;
        public Bounds bounds;
        public Color sky;
    }

    readonly TileSet tileSet;
    readonly Camera camera;
    readonly Light sun;
    readonly Dictionary<LevelData, Diorama> built = new Dictionary<LevelData, Diorama>();

    LevelData level;
    Diorama shown;
    float shownAt;

    public MenuPreview(TileSet tileSet)
    {
        this.tileSet = tileSet;
        camera = Camera.main;
        sun = Object.FindFirstObjectByType<Light>();
        if (camera == null) return;

        camera.orthographic = true;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = Distance * 4f;
        camera.transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
        if (sun != null) sun.color = Color.white;   // the battle scene's light
    }

    public void Show(LevelData next)
    {
        if (camera == null || next == null || next == level || !next.HasValidArrays) return;
        if (shown != null) shown.root.SetActive(false);

        level = next;
        if (!built.TryGetValue(next, out shown)) built[next] = shown = Build(next);
        shown.root.SetActive(true);
        shownAt = Time.unscaledTime;

        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = shown.sky;
        if (sun != null) sun.transform.rotation = Quaternion.Euler(next.lightRotation.x, next.lightRotation.y, 0f);

        RenderSettings.fog = next.toggleFog;
        if (next.toggleFog)
        {
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = next.fogDensity;
            RenderSettings.fogColor = next.fogTint;
        }
    }

    // Fits the board into the part of the screen from "left" to the right edge, as a share of the width
    public void Frame(float left)
    {
        if (shown == null) return;

        float rise = 1f - Mathf.Clamp01((Time.unscaledTime - shownAt) / RiseTime);
        shown.root.transform.position = Vector3.down * (RiseDistance * rise * rise);

        var view = camera.transform;
        Vector3 e = shown.bounds.extents;
        float halfWide = Mathf.Abs(view.right.x) * e.x + Mathf.Abs(view.right.y) * e.y + Mathf.Abs(view.right.z) * e.z;
        float halfTall = Mathf.Abs(view.up.x) * e.x + Mathf.Abs(view.up.y) * e.y + Mathf.Abs(view.up.z) * e.z;

        float space = Mathf.Max(0.2f, 1f - left);
        float size = Mathf.Min(MaxViewSize,
            Mathf.Max(halfWide * WidthFit / (space * camera.aspect), halfTall * HeightFit));
        camera.orthographicSize = size;

        // Moving the camera left and down moves the board right and up on screen
        float across = left + space / 2f - 0.5f;
        float up = ScreenCentre - 0.5f;
        view.position = shown.bounds.center - view.forward * Distance
            - view.right * (across * 2f * size * camera.aspect)
            - view.up * (up * 2f * size);
    }

    Diorama Build(LevelData data)
    {
        var root = new GameObject("Preview " + data.name);
        int highest = GridManager.BuildBoard(root.transform, data, tileSet, HeightStep);

        LandSlice.Build(root.transform, tileSet.fallbackPrefab, data.width, data.depth,
            Mathf.Max(14f, data.width + data.depth));
        LandBackdrop.Build(root.transform, data);
        SpawnUnits(root.transform, data);

        float top = (highest + 1) * HeightStep;
        const float below = 1f;
        return new Diorama
        {
            root = root,
            sky = camera.backgroundColor,   // set by the backdrop
            bounds = new Bounds(
                new Vector3((data.width - 1) / 2f, (top - below) / 2f, (data.depth - 1) / 2f),
                new Vector3(data.width, top + below, data.depth))
        };
    }

    // The units only stand and play their idle here, so they get models and nothing else
    static void SpawnUnits(Transform parent, LevelData data)
    {
        if (data.spawns == null) return;
        foreach (var spawn in data.spawns)
        {
            if (spawn.unit == null || spawn.unit.modelPrefab == null) continue;
            var p = spawn.position;
            if (p.x < 0 || p.y < 0 || p.x >= data.width || p.y >= data.depth) continue;

            // Face the other team
            Vector3 foes = Vector3.zero;
            int count = 0;
            foreach (var other in data.spawns)
                if (other.team != spawn.team) { foes += new Vector3(other.position.x, 0f, other.position.y); count++; }

            var model = Object.Instantiate(spawn.unit.modelPrefab, parent);
            float height = (data.tileHeights[data.Index(p.x, p.y)] + 1) * HeightStep;
            foreach (var sound in model.GetComponentsInChildren<AudioSource>()) sound.enabled = false;
            model.transform.position = new Vector3(p.x, height, p.y);
            if (count > 0)
                model.transform.rotation = UnitMotion.FaceRotation(foes / count - new Vector3(p.x, 0f, p.y));
        }
    }
}
