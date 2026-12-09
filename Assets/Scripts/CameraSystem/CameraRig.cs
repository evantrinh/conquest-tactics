using UnityEngine;

// Put this on any object in the scene. It finds the Main Camera and positions it itself.
// It frames the board automatically, rotates in 90 degree steps with Q and E, pans with WASD or the arrows,
// and exposes FocusOn / ReturnToOverview for anything that wants a camera shot.
public class CameraRig : MonoBehaviour
{
    public static CameraRig Instance { get; private set; }

    [Header("View")]
    public float pitch = 40f;
    public float startYaw = 45f;
    public float margin = 1.15f;       // spare room around the board
    public float boardZoom = 0.85f;    // below 1 moves the overview closer
    [Tooltip("A selected unit is never shown from further than this, so big maps zoom in as far as small ones.")]
    public float maxFocusSize = 4f;
    [Tooltip("Moves the board down the screen, clear of the top panels. A share of the half height.")]
    public float screenDrop = 0.08f;
    public float smoothTime = 0.25f;

    [Header("Keys")]
    public KeyCode rotateLeftKey = KeyCode.Q;
    public KeyCode rotateRightKey = KeyCode.E;
    public float panSpeed = 1f;        // screen half heights per second

    const float Distance = 60f;

    Camera cam;
    Bounds board;
    bool hasBoard;
    bool overview = true;
    float focusZoom = 1f;
    Vector3 pan;   // how far the player has moved away from the automatic framing

    Vector3 focus, focusTarget, focusVel;
    float yaw, yawTarget, yawVel;
    float size, sizeVel;

    void Awake()
    {
        Instance = this;
        cam = GetComponentInChildren<Camera>();
        if (cam == null) cam = Camera.main;
        if (cam == null) { Debug.LogError("CameraRig could not find a Camera."); enabled = false; return; }

        cam.orthographic = true;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = Distance * 3f;

        yaw = yawTarget = startYaw;
    }

    void OnEnable() { GameEvents.OnLevelBuilt += OnLevelBuilt; }
    void OnDisable() { GameEvents.OnLevelBuilt -= OnLevelBuilt; }

    void OnLevelBuilt(Bounds b)
    {
        board = b;
        hasBoard = true;
        overview = true;
        focusZoom = 1f;
        pan = Vector3.zero;
        focusTarget = b.center;
        focus = focusTarget;
        size = OverviewSize();
        focusVel = Vector3.zero;
        sizeVel = 0f;
        Apply();
    }

    // ---- Public camera controls ----

    // Move toward a point. zoom is a fraction of the view that fits the whole board, where 0.6 is closer.
    public void FocusOn(Vector3 worldPoint, float zoom = 0.6f)
    {
        overview = false;
        focusTarget = worldPoint;
        // The overview is already closer by boardZoom, so a selection should not stack on top of it
        focusZoom = Mathf.Clamp(zoom / boardZoom, 0.2f, 1f);
        pan = Vector3.zero;
    }

    public void ReturnToOverview()
    {
        overview = true;
        focusZoom = 1f;
        pan = Vector3.zero;
        if (hasBoard) focusTarget = board.center;
    }

    public void RotateSteps(int steps) { yawTarget += 90f * steps; }

    // ---- Internals ----

    void Update()
    {
        if (!hasBoard) return;

        if (Input.GetKeyDown(rotateLeftKey)) RotateSteps(-1);
        if (Input.GetKeyDown(rotateRightKey)) RotateSteps(1);

        Pan();

        float targetSize = overview ? OverviewSize() : Mathf.Min(OverviewSize() * focusZoom, maxFocusSize);
        focus = Vector3.SmoothDamp(focus, focusTarget + pan, ref focusVel, smoothTime);
        yaw = Mathf.SmoothDamp(yaw, yawTarget, ref yawVel, smoothTime);
        size = Mathf.SmoothDamp(size, targetSize, ref sizeVel, smoothTime);
        Apply();
    }

    // Moves along the ground in screen directions, never further than the edge of the board
    void Pan()
    {
        if (Time.timeScale == 0f) return;
        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");
        if (x == 0f && y == 0f) return;

        var turn = Quaternion.Euler(0f, yaw, 0f);
        pan += turn * new Vector3(x, 0f, y) * (panSpeed * size * Time.deltaTime);
        Vector3 reach = focusTarget + pan - board.center;
        reach.x = Mathf.Clamp(reach.x, -board.extents.x, board.extents.x);
        reach.z = Mathf.Clamp(reach.z, -board.extents.z, board.extents.z);
        pan = new Vector3(board.center.x + reach.x - focusTarget.x, 0f, board.center.z + reach.z - focusTarget.z);
    }

    void Apply()
    {
        // The camera is placed in world space, so it works wherever it sits in the hierarchy
        var rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 raise = rot * Vector3.up * (size * screenDrop);
        cam.transform.SetPositionAndRotation(focus + raise - rot * Vector3.forward * Distance, rot);
        cam.orthographicSize = size;
    }

    // Smallest orthographic size that fits the whole board at any yaw
    float OverviewSize()
    {
        float r = Mathf.Sqrt(board.extents.x * board.extents.x + board.extents.z * board.extents.z);
        float p = pitch * Mathf.Deg2Rad;
        float verticalHalf = r * Mathf.Sin(p) + board.extents.y * Mathf.Cos(p);
        float horizontalHalf = r;
        return Mathf.Max(verticalHalf, horizontalHalf / cam.aspect) * margin * boardZoom;
    }
}