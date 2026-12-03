using UnityEngine;

// The sky behind the land slice: a soft gradient taken from the level's plane colour and fog tint.
public static class LandBackdrop
{
    // Used while a level's plane colour is still the default white
    static readonly Color SkyTop = new Color(0.72f, 0.82f, 0.90f);
    static readonly Color SkyBottom = new Color(0.28f, 0.36f, 0.50f);
    static readonly Color Depth = new Color(0.12f, 0.13f, 0.20f);

    public static void Build(Transform parent, LevelData level)
    {
        var shader = Resources.Load<Shader>("Backdrop");
        if (shader == null) { Debug.LogWarning("The Backdrop shader is missing from Resources."); return; }

        Color top, bottom;
        Color theme = level.planeColor;
        if (theme.r > 0.98f && theme.g > 0.98f && theme.b > 0.98f)
        {
            top = SkyTop;
            bottom = SkyBottom;
        }
        else
        {
            top = Color.Lerp(theme, Color.white, 0.35f);
            bottom = Color.Lerp(theme, Depth, 0.55f);
        }
        if (level.toggleFog)
        {
            top = Color.Lerp(top, level.fogTint, 0.5f);
            bottom = Color.Lerp(bottom, level.fogTint, 0.25f);
        }
        top.a = bottom.a = 1f;

        // The scene's skybox would be drawn over the gradient
        var camera = Camera.main;
        if (camera != null)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = bottom;
        }

        var mesh = new Mesh { name = "BackdropQuad" };
        mesh.vertices = new[] { new Vector3(0, 0), new Vector3(1, 0), new Vector3(1, 1), new Vector3(0, 1) };
        mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f);   // never culled

        var material = new Material(shader);
        material.SetColor("_Top", top);
        material.SetColor("_Bottom", bottom);

        var go = new GameObject("Backdrop");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }
}
