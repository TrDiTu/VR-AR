using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Adds presentation geometry to the generated apparatus prefabs without touching their
/// simulation: lab stands (base, rod, arm, clamp) for the spring and the simple pendulum,
/// a centimetre ruler beside the spring, and a soft contact shadow under every model.
/// Re-running replaces what a previous run added.
/// </summary>
public static class ModelDressing
{
    private const string SpringPrefab = "Assets/TextbookSpringModel/VerticalSpring.prefab";
    private const string PendulumPrefab = "Assets/SimplePendulumModel/SimplePendulum.prefab";
    private const string DampedPrefab = "Assets/DampedPendulumLabModel/DampedPendulumApparatus.prefab";
    private const string ProjectionPrefab = "Assets/HarmonicProjectionModel/ProjectionExperiment.prefab";
    private const string MaterialDir = "Assets/UI/Materials/";
    private const string StandName = "LabStand";
    private const string ShadowName = "ContactShadow";

    private static Material wood, metal, dark, shadowMat, rulerMat;

    [MenuItem("Tools/AR UI/Dress Models (stands + shadows)")]
    public static string DressAll()
    {
        var log = new StringBuilder();
        PrepareMaterials();

        Edit(SpringPrefab, root =>
        {
            // Root = top attachment; the bob hangs down to about y = -0.60 at full stretch.
            Stand(root, baseTopY: -0.66f, rodX: 0.17f, baseSize: new Vector3(0.32f, 0.03f, 0.22f), baseCenterX: 0.06f);
            Ruler(root);
        }, log);
        Edit(PendulumPrefab, root =>
        {
            // Root = pivot; length 0.5 m plus bob and the "Wt = 0" label sit above y = -0.62.
            Stand(root, baseTopY: -0.64f, rodX: 0.21f, baseSize: new Vector3(0.36f, 0.03f, 0.24f), baseCenterX: 0.06f);
        }, log);
        Edit(DampedPrefab, root => { }, log);
        Edit(ProjectionPrefab, root => { }, log);
        return log.ToString();
    }

    private static void Edit(string path, System.Action<Transform> dress, StringBuilder log)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach (string n in new[] { StandName, ShadowName })
            {
                Transform old = root.transform.Find(n);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
            dress(root.transform);
            Shadow(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            log.AppendLine("Dressed " + path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // ------------------------------------------------------------------ parts

    private static void Stand(Transform root, float baseTopY, float rodX, Vector3 baseSize, float baseCenterX)
    {
        var stand = new GameObject(StandName).transform;
        stand.SetParent(root, false);

        const float rodZ = 0.05f, armY = 0.012f, rodTop = 0.06f;
        Part("Base", PrimitiveType.Cube, stand, wood,
            new Vector3(baseCenterX, baseTopY - baseSize.y * 0.5f, 0.0f), baseSize);
        // Rubber feet keep the base visually off the page.
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Part("Foot", PrimitiveType.Cylinder, stand, dark,
                    new Vector3(baseCenterX + sx * (baseSize.x * 0.5f - 0.03f), baseTopY - baseSize.y - 0.004f, sz * (baseSize.z * 0.5f - 0.03f)),
                    new Vector3(0.03f, 0.004f, 0.03f));

        float rodHeight = rodTop - baseTopY;
        Part("Rod", PrimitiveType.Cylinder, stand, metal,
            new Vector3(rodX, baseTopY + rodHeight * 0.5f, rodZ), new Vector3(0.016f, rodHeight * 0.5f, 0.016f));
        Part("RodCap", PrimitiveType.Sphere, stand, metal, new Vector3(rodX, rodTop, rodZ), Vector3.one * 0.018f);
        Part("RodFoot", PrimitiveType.Cylinder, stand, dark,
            new Vector3(rodX, baseTopY + 0.006f, rodZ), new Vector3(0.04f, 0.006f, 0.04f));

        // Horizontal arm from the clamp on the rod to the existing blue support block.
        float armLength = rodX - 0.03f;
        Part("Arm", PrimitiveType.Cylinder, stand, metal,
            new Vector3(rodX - armLength * 0.5f, armY, 0.03f), new Vector3(0.012f, armLength * 0.5f, 0.012f), Quaternion.Euler(0, 0, 90));
        Part("ArmLink", PrimitiveType.Cube, stand, metal,
            new Vector3(0.03f, armY, 0.015f), new Vector3(0.02f, 0.014f, 0.03f));
        Part("Clamp", PrimitiveType.Cube, stand, dark,
            new Vector3(rodX, armY, rodZ - 0.01f), new Vector3(0.036f, 0.036f, 0.05f));
        Part("ClampScrew", PrimitiveType.Cylinder, stand, metal,
            new Vector3(rodX + 0.026f, armY, rodZ - 0.01f), new Vector3(0.008f, 0.012f, 0.008f), Quaternion.Euler(0, 0, 90));
    }

    private static void Ruler(Transform root)
    {
        Transform stand = root.Find(StandName);
        // 60 cm scale hanging from the support block, zero at the attachment point, behind the coil.
        var board = Part("Ruler", PrimitiveType.Cube, stand, metal,
            new Vector3(-0.075f, -0.30f, 0.032f), new Vector3(0.044f, 0.60f, 0.006f));
        var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
        face.name = "RulerFace";
        Object.DestroyImmediate(face.GetComponent<Collider>());
        face.transform.SetParent(stand, false);
        face.transform.localPosition = new Vector3(-0.075f, -0.30f, 0.0285f);
        face.transform.localScale = new Vector3(0.04f, 0.60f, 1f);
        var r = face.GetComponent<Renderer>();
        r.sharedMaterial = rulerMat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        _ = board;
    }

    /// <summary>Soft dark ellipse just under the model's lowest point, sized from its footprint.</summary>
    private static void Shadow(Transform root)
    {
        Bounds b = default;
        bool any = false;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r is LineRenderer || r.GetComponent<TextMesh>() != null) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        if (!any) return;

        // Prefab contents sit at the origin, so world bounds equal root-local bounds here.
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = ShadowName;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(root, false);
        go.transform.localPosition = new Vector3(b.center.x, b.min.y + 0.0015f, b.center.z);
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = new Vector3(b.size.x * 1.35f + 0.06f, b.size.z * 1.35f + 0.06f, 1f);
        var renderer = go.GetComponent<Renderer>();
        renderer.sharedMaterial = shadowMat;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    // ------------------------------------------------------------------ helpers

    private static Transform Part(string name, PrimitiveType type, Transform parent, Material mat, Vector3 pos, Vector3 scale,
        Quaternion? rot = null)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot ?? Quaternion.identity;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    private static void PrepareMaterials()
    {
        wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/DampedPendulumLabModel/Base.mat");
        metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/DampedPendulumLabModel/Metal.mat");
        dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/DampedPendulumLabModel/Dark.mat");

        if (!AssetDatabase.IsValidFolder("Assets/UI/Materials")) AssetDatabase.CreateFolder("Assets/UI", "Materials");
        shadowMat = UnlitTextured("ContactShadow", "Assets/UI/Textures/ContactShadow.png", transparent: true, new Color(0, 0, 0, 0.55f));
        rulerMat = UnlitTextured("RulerCm", "Assets/UI/Textures/RulerCm.png", transparent: false, Color.white);
    }

    private static Material UnlitTextured(string name, string texturePath, bool transparent, Color tint)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        if (importer.wrapMode != TextureWrapMode.Clamp || importer.alphaIsTransparency != transparent)
        {
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = transparent;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }
        string path = MaterialDir + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        mat.SetColor("_BaseColor", tint);
        if (transparent)
        {
            // URP Unlit: Surface Type = Transparent, alpha blend, no depth write.
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent - 10;
        }
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }
}
