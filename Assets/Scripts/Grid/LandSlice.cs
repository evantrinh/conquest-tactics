using UnityEngine;

// The cut sides under the board, so the level reads as a block sliced out of the ground:
// a band of topsoil, then earth, then rock, reaching down out of view. Only the four sides are built,
// because the tiles hide everything inside.
public static class LandSlice
{
    static readonly Color Soil = new Color(0.30f, 0.21f, 0.13f);
    static readonly Color Earth = new Color(0.50f, 0.35f, 0.22f);
    static readonly Color Rock = new Color(0.31f, 0.28f, 0.27f);
    static readonly Color DeepRock = new Color(0.22f, 0.20f, 0.21f);

    const float SideShade = 0.75f;    // the east and west cuts are darker, so the corners read
    const float Thickness = 0.05f;
    const int PiecesPerTile = 3;      // more pieces make a finer, more ragged edge between layers

    static Material material;

    public static void Build(Transform parent, GameObject cube, int width, int depth, float landDepth)
    {
        var block = new MaterialPropertyBlock();
        float left = -0.5f, right = width - 0.5f, front = -0.5f, back = depth - 0.5f;
        float inset = Thickness / 2f;

        Side(parent, cube, block, new Vector3(left, 0, front + inset), Vector3.right, width, landDepth, 1f);
        Side(parent, cube, block, new Vector3(left, 0, back - inset), Vector3.right, width, landDepth, 1f);
        Side(parent, cube, block, new Vector3(left + inset, 0, front), Vector3.forward, depth, landDepth, SideShade);
        Side(parent, cube, block, new Vector3(right - inset, 0, front), Vector3.forward, depth, landDepth, SideShade);
    }

    static void Side(Transform parent, GameObject cube, MaterialPropertyBlock block,
        Vector3 start, Vector3 along, int tiles, float landDepth, float shade)
    {
        float length = 1f / PiecesPerTile;
        for (int i = 0; i < tiles * PiecesPerTile; i++)
        {
            Vector3 at = start + along * ((i + 0.5f) * length);

            // Noise from the position keeps the layers the same every time and continuous round corners
            // Layer edges are fixed distances down, so a longer pillar does not stretch them
            float soil = Mathf.Min(landDepth, 0.15f + 0.2f * Mathf.PerlinNoise(at.x * 0.9f + 3.1f, at.z * 0.9f + 7.7f));
            float rock = Mathf.Min(landDepth, 0.9f + 0.7f * Mathf.PerlinNoise(at.x * 0.6f + 11.3f, at.z * 0.6f + 1.9f));
            float deep = Mathf.Min(landDepth, 3f + 1.2f * Mathf.PerlinNoise(at.x * 0.4f + 5.3f, at.z * 0.4f + 13.1f));

            Strip(parent, cube, block, at, along, length, 0f, soil, Soil * shade);
            Strip(parent, cube, block, at, along, length, soil, rock, Earth * shade);
            Strip(parent, cube, block, at, along, length, rock, deep, Rock * shade);
            Strip(parent, cube, block, at, along, length, deep, landDepth, DeepRock * shade);
        }
    }

    // One flat piece of a cut face, from "top" to "bottom" measured downward from the base of the tiles
    static void Strip(Transform parent, GameObject cube, MaterialPropertyBlock block,
        Vector3 at, Vector3 along, float length, float top, float bottom, Color color)
    {
        if (bottom - top <= 0.001f) return;
        var piece = Object.Instantiate(cube, parent);
        piece.name = "LandSide";
        piece.transform.localPosition = new Vector3(at.x, -(top + bottom) / 2f, at.z);
        bool eastWest = along == Vector3.right;
        piece.transform.localScale = new Vector3(
            eastWest ? length : Thickness, bottom - top, eastWest ? Thickness : length);

        // Clicks are for tiles only
        foreach (var c in piece.GetComponentsInChildren<Collider>()) c.enabled = false;

        color.a = 1f;
        block.SetColor("_BaseColor", color);
        block.SetColor("_Color", color);
        var unlit = Unlit();
        foreach (var r in piece.GetComponentsInChildren<Renderer>())
        {
            if (unlit != null) r.sharedMaterial = unlit;   // keeps the colours whatever the sun angle is
            r.SetPropertyBlock(block);
        }
    }

    static Material Unlit()
    {
        if (material != null) return material;
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader != null) material = new Material(shader) { hideFlags = HideFlags.DontSave };
        return material;
    }
}
