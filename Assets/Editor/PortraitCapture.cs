using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Photographs the head of each unit's model and assigns the picture as its portrait.
// "Capture Missing" leaves existing portraits alone, so hand drawn art is safe.
public static class PortraitCapture
{
    const string Folder = "Assets/UI/Portraits";
    const int Size = 256;

    // Framing. Change these and recapture if heads are cut off or too small.
    const float Zoom = 0.4f;        // picture height as a share of the height of the head above the ground
    const float Turn = 25f;         // degrees the camera stands to the side of the face
    const float Drop = 0.12f;       // moves the head up in the picture
    const float FieldOfView = 20f;

    [MenuItem("Tools/Conquest/Portraits/Capture Missing")]
    static void CaptureMissing() => Capture(AssetDatabase.FindAssets("t:UnitData")
        .Select(id => AssetDatabase.LoadAssetAtPath<UnitData>(AssetDatabase.GUIDToAssetPath(id)))
        .Where(u => u.portrait == null).ToArray());

    [MenuItem("Tools/Conquest/Portraits/Recapture Selected Units")]
    static void CaptureSelected() => Capture(Selection.objects.OfType<UnitData>().ToArray());

    static void Capture(UnitData[] units)
    {
        Directory.CreateDirectory(Folder);
        int made = 0;
        foreach (var unit in units)
        {
            if (unit.modelPrefab == null) continue;
            string path = Folder + "/" + unit.name + ".png";
            var picture = Photograph(unit.modelPrefab);
            File.WriteAllBytes(path, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();

            unit.portrait = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            EditorUtility.SetDirty(unit);
            made++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Captured " + made + " portraits into " + Folder);
    }

    static Texture2D Photograph(GameObject prefab)
    {
        var preview = new PreviewRenderUtility();
        try
        {
            var model = preview.InstantiatePrefabInScene(prefab);
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            PoseIdle(model);

            var renderers = model.GetComponentsInChildren<Renderer>();
            var bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(Vector3.up, Vector3.one * 2f);
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);

            var head = FindHead(model);
            var target = head != null ? head.position : bounds.center;
            float height = head != null ? Mathf.Max(0.1f, target.y) * Zoom : bounds.size.magnitude;
            if (head != null) target.y += height * (0.2f - Drop);

            var camera = preview.camera;
            camera.fieldOfView = FieldOfView;
            float distance = height * 0.5f / Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);
            camera.transform.position = target + Quaternion.Euler(0f, Turn, 0f) * Vector3.forward * distance;
            camera.transform.LookAt(target);
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = distance + 50f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.16f, 0.19f);

            preview.lights[0].intensity = 1.3f;
            preview.lights[0].transform.rotation = Quaternion.Euler(35f, 200f, 0f);
            preview.ambientColor = new Color(0.45f, 0.45f, 0.45f);

            preview.BeginStaticPreview(new Rect(0, 0, Size, Size));
            preview.Render(true, false);
            return preview.EndStaticPreview();
        }
        finally
        {
            preview.Cleanup();
        }
    }

    // Takes the first frame of the idle clip, so the picture is not of the bind pose
    static void PoseIdle(GameObject model)
    {
        var animator = model.GetComponentInChildren<Animator>();
        if (animator == null || animator.runtimeAnimatorController == null) return;
        var idle = animator.runtimeAnimatorController.animationClips
            .FirstOrDefault(c => AssetDatabase.GetAssetPath(c).ToLowerInvariant().Contains("idle"));
        if (idle != null) idle.SampleAnimation(animator.gameObject, 0f);
    }

    // The highest head bone, so a rider wins over the horse
    static Transform FindHead(GameObject model) => model.GetComponentsInChildren<Transform>()
        .Where(t => t.name.ToLowerInvariant().EndsWith("head"))
        .OrderByDescending(t => t.position.y)
        .FirstOrDefault();
}
