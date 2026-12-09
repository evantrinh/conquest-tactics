using UnityEngine;

public class GridManager : MonoBehaviour, IGrid
{
    public static GridManager Instance { get; private set; }

    public GameObject mainDirectionalLight;
    public LevelData level;
    public TileSet tileSet;
    public float heightStep = 0.5f;

    [Tooltip("Shows the board as a pillar of ground against a sky gradient. Off uses the flat plane under the board.")]
    public bool landSlice = true;
    [Tooltip("How far the sides reach down. Make it long enough to leave the bottom of the screen.")]
    public float landDepth = 14f;
    [Tooltip("How much of the sides the camera makes room for. The rest runs off screen.")]
    public float framedDepth = 1f;

    // World-space box around the finished board. The camera uses it to frame the level.
    public Bounds BoardBounds { get; private set; }

    const string ContainerName = "GeneratedTiles";

    public int Width => level.width;
    public int Depth => level.depth;

    void Awake() { Instance = this; }

    void Start()
    {
        if (GameSession.selectedLevel != null) level = GameSession.selectedLevel;
        Build();
    }

    public void Build()
    {
        if (level == null) { Debug.LogWarning("GridManager has no LevelData assigned."); return; }
        if (tileSet == null || tileSet.fallbackPrefab == null)
        {
            Debug.LogWarning("GridManager needs a TileSet with a fallback prefab.");
            return;
        }
        if (!level.HasValidArrays)
        {
            Debug.LogWarning(level.name + " has no board yet. Select it and press Apply Layout.");
            return;
        }

        Clear();

        rotateLight();
        adjustFog();
        if (!landSlice) spawnPlane();
        applyWeather();

        var container = new GameObject(ContainerName);
        container.transform.SetParent(transform, false);
        // In edit mode, keep generated tiles out of the saved scene file
        if (!Application.isPlaying) container.hideFlags = HideFlags.DontSave;

        int maxHeight = BuildBoard(container.transform, level, tileSet, heightStep);

        float below = 0f;
        if (landSlice)
        {
            LandSlice.Build(container.transform, tileSet.fallbackPrefab, level.width, level.depth, landDepth);
            if (Application.isPlaying) LandBackdrop.Build(container.transform, level);
            below = Mathf.Min(framedDepth, landDepth);
        }

        float maxTop = (maxHeight + 1) * heightStep;
        BoardBounds = new Bounds(
            transform.position + new Vector3((level.width - 1) / 2f, (maxTop - below) / 2f, (level.depth - 1) / 2f),
            new Vector3(level.width, maxTop + below, level.depth));

        GameEvents.OnLevelBuilt?.Invoke(BoardBounds);
    }

    // Creates the tiles of a level under the container and returns the highest step on it.
    // The menu preview uses this too, so both draw a level the same way.
    public static int BuildBoard(Transform container, LevelData level, TileSet tileSet, float heightStep)
    {
        var block = new MaterialPropertyBlock();
        int maxHeight = 0;

        for (int y = 0; y < level.depth; y++)
        for (int x = 0; x < level.width; x++)
        {
            var type = level.tileTypes[level.Index(x, y)];
            int h = level.tileHeights[level.Index(x, y)];
            maxHeight = Mathf.Max(maxHeight, h);
            float top = (h + 1) * heightStep;

            var tile = Instantiate(tileSet.GetPrefab(type), container);
            tile.name = "Tile_" + x + "_" + y + "_" + type;
            tile.transform.localScale = new Vector3(1, top, 1);
            tile.transform.localPosition = new Vector3(x, top / 2f, y);
            tile.AddComponent<TileCoord>().pos = new Vector2Int(x, y);

            var entry = tileSet.GetEntry(type);
            //if (entry != null && entry.tint) Tint(tile, entry.color, block);
            ApplyAppearance(tile, entry, block);
        }

        return maxHeight;
    }

    // Colours a tile without creating a new material for each one
    static void Tint(GameObject tile, Color color, MaterialPropertyBlock block)
    {
        block.SetColor("_BaseColor", color);   // URP and HDRP shaders
        block.SetColor("_Color", color);       // built-in render pipeline shaders
        foreach (var r in tile.GetComponentsInChildren<Renderer>())
            r.SetPropertyBlock(block);
    }

    static void ApplyAppearance(GameObject tile, TileSet.Entry entry, MaterialPropertyBlock block)
    {
        if (entry == null) return;

        block.Clear();

        // Apply color tint.
        if (entry.tint)
        {
            block.SetColor("_BaseColor", entry.color);
            block.SetColor("_Color", entry.color);
        }

        // Apply albedo texture.
        if (entry.albedoTexture != null)
        {
            block.SetTexture("_BaseMap", entry.albedoTexture);
            block.SetTexture("_MainTex", entry.albedoTexture);
            block.SetTexture("_BaseColorMap", entry.albedoTexture);
        }

        foreach (var renderer in tile.GetComponentsInChildren<Renderer>())
        {
            renderer.SetPropertyBlock(block);
        }
    }

    void spawnPlane()
    {
        GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);

        plane.name = "BackgroundPlane";

        // Parent it to GridManager.
        plane.transform.SetParent(transform, false);

        // Center it underneath the map.
        plane.transform.localPosition = new Vector3(
            (level.width - 1) / 2f,
            -1.0f,
            (level.depth - 1) / 2f
        );

        // Unity's default plane is 10x10 units.
        plane.transform.localScale = new Vector3(
            level.width * 5f / 10f,
            1f,
            level.depth * 5f / 10f
        );

        // Apply the level's plane color.
        Renderer renderer = plane.GetComponent<Renderer>();
        renderer.material.color = level.planeColor;
    }

    void rotateLight()
    {
        if (this.mainDirectionalLight != null)
        {
            this.mainDirectionalLight.transform.rotation = Quaternion.Euler(level.lightRotation.x, level.lightRotation.y, 0f);
        }
    }

    void adjustFog()
    {
        RenderSettings.fog = level.toggleFog;

        if (level.toggleFog)
        {
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = level.fogDensity;
            RenderSettings.fogColor = level.fogTint;
        }
    }

    void applyWeather()
    {
        if (level.weatherEffect == null) return;

        GameObject weather = Instantiate(level.weatherEffect, transform);
        weather.name = "WeatherEffect";
        ParticleSystem ps = weather.GetComponent<ParticleSystem>();

        if (ps == null) ps = weather.GetComponentInChildren<ParticleSystem>();
        if (ps == null)
        {
            Debug.LogWarning("Weather prefab has no Particle System component.");
            return;
        }

        ParticleSystem.ShapeModule shape = ps.shape;

        shape.position = new Vector3(
            level.weatherPos.x,
            level.weatherPos.y,
            level.weatherPos.z
        );

        shape.rotation = level.weatherRotation;

        shape.scale = new Vector3(
            level.weatherScale.x,
            level.weatherScale.y,
            1f
        );
        
        ps.Play(true);
    }

    void Clear()
    {
        var old = transform.Find(ContainerName);
        if (old == null) return;
        if (Application.isPlaying) Destroy(old.gameObject);
        else DestroyImmediate(old.gameObject);
    }

    public bool InBounds(Vector2Int p) =>
        p.x >= 0 && p.y >= 0 && p.x < level.width && p.y < level.depth;

    public int GetHeight(Vector2Int p) => level.tileHeights[level.Index(p.x, p.y)];

    public TileType GetTileType(Vector2Int p) => level.tileTypes[level.Index(p.x, p.y)];

    public bool IsWalkable(Vector2Int p)
    {
        var t = GetTileType(p);
        return t != TileType.Water && t != TileType.Wall;
    }

    // The point on the top surface of a tile
    public Vector3 TileToWorld(Vector2Int p) => transform.position + new Vector3(p.x, (GetHeight(p) + 1) * heightStep, p.y);

    // Shows spawn markers in the Scene view: blue = player, red = enemy
    void OnDrawGizmos()
    {
        if (level == null || level.spawns == null || !level.HasValidArrays) return;
        foreach (var s in level.spawns)
        {
            if (s.position.x < 0 || s.position.y < 0 || s.position.x >= level.width || s.position.y >= level.depth) continue;
            Gizmos.color = s.team == Team.Player ? Color.blue : Color.red;
            float h = (level.tileHeights[level.Index(s.position.x, s.position.y)] + 1) * heightStep;
            Gizmos.DrawSphere(transform.position + new Vector3(s.position.x, h + 0.4f, s.position.y), 0.25f);
        }
    }
}
