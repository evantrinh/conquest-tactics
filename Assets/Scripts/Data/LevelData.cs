using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using UnityEngine;

[Serializable]
public class SpawnEntry
{
    public UnitData unit;
    public Vector2Int position;
    public Team team;
}

[CreateAssetMenu(menuName = "Game/Level Data")]
public class LevelData : ScriptableObject
{
    public string levelName;

    [Tooltip("Text boxes that set the scene before the first turn. Leave empty for no intro.")]
    public IntroLine[] intro;

    [Header("Type out the tile type and its corresponding height, then press \"Apply Layout\" to actually implement the edit.")]
    [Tooltip("One row per line, cells separated by spaces. Each cell is a type letter plus a height digit, for example g1 or w0. w0 is a water tile type with a height of 0 or the lowest height possible for any tile. g1 is a grass tile type with a height of 1 that is a level higher than 0, and so on so forth. The first line is y = 0.")]
    [TextArea(8, 16)] public string layout;

    [Header("Drag and drop the main directional light (the only one) to be able to alter day and night.")]
    [Tooltip("Just adjust the rotational degree of the light in order to simulate times of day, whether its day, night, dawn, or twilight. X-axis changes the amount of light hitting the environment and Y-axis changes direction of where the light is coming from.")]
    public Vector2 lightRotation = new Vector2(90f, 0f);

    [Header("Drop in any weather prefabs for the specific map")]
    [Tooltip("The weather should align with the theme of the map and based on what types of tiles it has, or go wild. It can also be left out null with no weather at all.")]
    public GameObject weatherEffect = null;
    public Vector3 weatherPos = new Vector3(0f, 0f, 0f);
    public Vector3 weatherRotation = new Vector3(0f, 0f, 0f);
    public Vector2 weatherScale = new Vector2(1f, 1f);
    public WeatherType weatherEffectType = WeatherType.None;
    [Header("Weather Effects on Unit Stats")]
    [Range(0f, 1f)]
    public float HPMultiplier = 1f;
    [Range(0f, 1f)]
    public float attackMultiplier = 1f;
    [Range(0f, 1f)]
    public float movementRangeMultiplier = 1f;
    [Range(0f, 1f)]
    public float attackRangeMultiplier = 1f;

    [Header("Toggle the fog and edit its density and tint")]
    [Tooltip("Choose when including a weather to add climatic realism. Density and tint of the fog should match the type of weather, such as gray downcast for torrential downpour or yellowish-orange for sandstorms.")]
    public bool toggleFog = false;
    public float fogDensity = 0.0f;
    public UnityEngine.Color fogTint = UnityEngine.Color.white;

    [Header("Change color of 3D plane that covers the bottom of the map that covers entire camera view.")]
    [Tooltip("Match 3D plane to fit the theme of its map.")]
    public UnityEngine.Color planeColor = UnityEngine.Color.white;

    [Header("Add and layout the specific army units on the map")]
    [Tooltip("Either add or delete a unit to be spawned. Each spawned unit intended to be played on the map must have a model dragged into it, x-y coordinate position on the map not exceeding its boundaries, and a drop down to put it in the player or enemy side.")]
    public SpawnEntry[] spawns;

    [Tooltip("Action points per player turn. Zero uses the formula in the rules asset.")]
    public int actionPointsOverride = 0;
    // Person A adds the objective reference in week 2

    // Filled in by Apply Layout. The game reads these arrays, never the text.
    [HideInInspector] public int width;
    [HideInInspector] public int depth;
    [HideInInspector] public int[] tileHeights;      // index = y * width + x
    [HideInInspector] public TileType[] tileTypes;   // same indexing

    public int Index(int x, int y) => y * width + x;

    public bool HasValidArrays =>
        width > 0 && depth > 0 &&
        tileHeights != null && tileTypes != null &&
        tileHeights.Length == width * depth &&
        tileTypes.Length == width * depth;

    // Text -> arrays
    public void ApplyLayout()
    {
        var rows = new List<string[]>();
        foreach (var line in (layout ?? "").Split('\n'))
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0) continue;
            rows.Add(trimmed.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries));
        }

        if (rows.Count == 0)
        {
            Debug.LogWarning(name + ": the layout is empty.");
            return;
        }

        depth = rows.Count;
        width = 0;
        foreach (var r in rows) width = Mathf.Max(width, r.Length);

        tileHeights = new int[width * depth];
        tileTypes = new TileType[width * depth];   // every cell starts as Grass at height 0

        for (int y = 0; y < depth; y++)
        {
            if (rows[y].Length < width)
                Debug.LogWarning(name + ": row " + y + " has " + rows[y].Length + " cells, expected " + width + ". Missing cells become g0.");

            for (int x = 0; x < rows[y].Length; x++)
            {
                string token = rows[y][x];

                if (!TileCodes.TryGetType(token[0], out var type))
                    Debug.LogWarning(name + ": unknown tile letter '" + token[0] + "' at row " + y + ", column " + x + ". Using grass.");

                int height = 0;
                if (token.Length > 1 && char.IsDigit(token[1])) height = token[1] - '0';
                else Debug.LogWarning(name + ": cell '" + token + "' at row " + y + ", column " + x + " has no height digit. Using 0.");

                tileTypes[Index(x, y)] = type;
                tileHeights[Index(x, y)] = height;
            }
        }

        if (spawns != null)
            foreach (var s in spawns)
                if (s.position.x < 0 || s.position.y < 0 || s.position.x >= width || s.position.y >= depth)
                    Debug.LogWarning(name + ": a spawn at " + s.position + " is outside the " + width + " x " + depth + " board.");
    }

    // Arrays -> text. Useful after the painter tool exists, and for copying a level into a spreadsheet.
    public void ExportLayout()
    {
        if (!HasValidArrays) { Debug.LogWarning(name + ": there are no valid arrays to export."); return; }

        var sb = new StringBuilder();
        for (int y = 0; y < depth; y++)
        {
            for (int x = 0; x < width; x++)
            {
                sb.Append(TileCodes.GetCode(tileTypes[Index(x, y)]));
                sb.Append(Mathf.Clamp(tileHeights[Index(x, y)], 0, 9));
                if (x < width - 1) sb.Append(' ');
            }
            if (y < depth - 1) sb.Append('\n');
        }
        layout = sb.ToString();
    }
}
