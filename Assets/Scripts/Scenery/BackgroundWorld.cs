using UnityEngine;

// Puts the board in a void: a gradient sky around it, and board sides that fade to black going down.
public class BackgroundWorld : MonoBehaviour
{
    [System.Serializable]
    public class SkyPreset
    {
        public string name;
        public Color top, horizon, bottom;
    }

    public SkyPreset[] presets =
    {
        new SkyPreset { name = "Dusk", top = new Color(0.08f, 0.1f, 0.24f), horizon = new Color(0.5f, 0.36f, 0.48f), bottom = new Color(0.03f, 0.03f, 0.07f) },
        new SkyPreset { name = "Dawn", top = new Color(0.2f, 0.3f, 0.5f), horizon = new Color(0.9f, 0.62f, 0.5f), bottom = new Color(0.05f, 0.05f, 0.09f) },
        new SkyPreset { name = "Storm", top = new Color(0.08f, 0.1f, 0.12f), horizon = new Color(0.3f, 0.34f, 0.38f), bottom = new Color(0.02f, 0.03f, 0.04f) },
    };
    public int presetIndex = 0;

    [Tooltip("How far below the top of the board the sides take to reach full black.")]
    public float fadeLength = 5f;
    [Tooltip("How far below the board the sides continue.")]
    public float skirtDepth = 10f;

    [Tooltip("Optional. Leave empty to build the materials from the shaders by name.")]
    public Material skyMaterial;
    public Material skirtMaterial;

    const string SkirtName = "VoidSkirt";

    void OnEnable() { GameEvents.OnLevelBuilt += Apply; }
    void OnDisable() { GameEvents.OnLevelBuilt -= Apply; }

    void Apply(Bounds board)
    {
        if (presets == null || presets.Length == 0) return;
        var p = presets[Mathf.Clamp(presetIndex, 0, presets.Length - 1)];

        var sky = skyMaterial != null ? new Material(skyMaterial) : new Material(Shader.Find("Contour/Sky Gradient"));
        sky.SetColor("_Top", p.top);
        sky.SetColor("_Horizon", p.horizon);
        sky.SetColor("_Bottom", p.bottom);
        sky.SetFloat("_Exponent", 0.35f);
        RenderSettings.skybox = sky;

        // Keep units lit softly from the new sky colours
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(p.top, Color.white, 0.55f);
        RenderSettings.ambientEquatorColor = Color.Lerp(p.horizon, Color.white, 0.5f);
        RenderSettings.ambientGroundColor = Color.Lerp(p.bottom, Color.white, 0.3f);

        var cam = Camera.main;
        if (cam != null) cam.clearFlags = CameraClearFlags.Skybox;

        BuildSkirt(board, p.bottom);
    }

    void BuildSkirt(Bounds board, Color color)
    {
        var old = transform.Find(SkirtName);
        if (old != null) Destroy(old.gameObject);

        var grid = GridManager.Instance;
        Vector3 o = grid.transform.position;
        const float e = 0.02f;   // sits just outside the tile faces
        float x0 = o.x - 0.5f - e, x1 = o.x + grid.Width - 0.5f + e;
        float z0 = o.z - 0.5f - e, z1 = o.z + grid.Depth - 0.5f + e;
        float top = board.max.y;
        float bottom = o.y - skirtDepth;

        var v = new Vector3[]
        {
            new Vector3(x0, top, z0), new Vector3(x1, top, z0), new Vector3(x1, bottom, z0), new Vector3(x0, bottom, z0),
            new Vector3(x1, top, z0), new Vector3(x1, top, z1), new Vector3(x1, bottom, z1), new Vector3(x1, bottom, z0),
            new Vector3(x1, top, z1), new Vector3(x0, top, z1), new Vector3(x0, bottom, z1), new Vector3(x1, bottom, z1),
            new Vector3(x0, top, z1), new Vector3(x0, top, z0), new Vector3(x0, bottom, z0), new Vector3(x0, bottom, z1),
        };
        var t = new int[24];
        for (int s = 0; s < 4; s++)
        {
            int b = s * 4, i = s * 6;
            t[i] = b; t[i + 1] = b + 1; t[i + 2] = b + 2;
            t[i + 3] = b; t[i + 4] = b + 2; t[i + 5] = b + 3;
        }
        var mesh = new Mesh { name = "VoidSkirt", vertices = v, triangles = t };
        mesh.RecalculateBounds();

        var mat = skirtMaterial != null ? new Material(skirtMaterial) : new Material(Shader.Find("Contour/Void Fade"));
        mat.SetColor("_Color", color);
        mat.SetFloat("_FadeTop", top);
        mat.SetFloat("_FadeLength", fadeLength);
        mat.SetFloat("_BottomY", bottom);
        mat.SetFloat("_BottomFade", skirtDepth * 0.5f);

        var go = new GameObject(SkirtName);
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }
}
