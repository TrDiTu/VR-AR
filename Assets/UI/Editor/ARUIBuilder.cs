using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using UImage = UnityEngine.UI.Image;
using UButton = UnityEngine.UI.Button;

/// <summary>
/// Builds the Menu and AR-screen UI from code (portrait, 1080 x 1920 reference).
/// Re-running replaces the generated UI, so it is safe to tweak this file and rebuild.
/// </summary>
public static class ARUIBuilder
{
    private const string MenuScenePath = "Assets/Scenes/Menu.unity";
    private const string ARScenePath = "Assets/Scenes/Main.unity";
    private const string SpriteDir = "Assets/UI/Sprites/";
    private const string FontDir = "Assets/UI/Fonts/";
    private const string IconDir = "Assets/Layer Lab/2D Icons-PictoIconPack01/Icons/PictoIcon_128/Icon_PictoIcon_";
    private const string NarrationClipPath = "Assets/Audio/placeholder.mp3";

    private const string ViewerScenePath = "Assets/Scenes/Viewer.unity";
    private const string CatalogPath = "Assets/UI/LessonCatalog.asset";
    private const string AppId = "vn.eightxedu.vatly11.ar";
    private const string AppName = "AR Vật lý 11";
    private const string CompanyName = "Vat Ly 11 AR Team";

    // One entry per textbook page: image-target GameObject name, title, optional model prefab and video.
    private struct LessonSpec
    {
        public string target, title, model, video;
        public Sim2DKind sim2D;
        public LessonSpec(string target, string title, string model, string video, Sim2DKind sim2D = Sim2DKind.None)
        { this.target = target; this.title = title; this.model = model; this.video = video; this.sim2D = sim2D; }
    }

    private static readonly LessonSpec[] Lessons =
    {
        new LessonSpec("dao dong dieu hoa", "Dao động điều hòa",
            "Assets/TextbookSpringModel/VerticalSpring.prefab", "Assets/Video/DaoDongDieuHoa.webm", Sim2DKind.Spring),
        new LessonSpec("Lien_he_dao_dong_dieu_hoa", "Dao động điều hòa và chuyển động tròn đều",
            null, "Assets/Video/CircleAndSHM.webm", Sim2DKind.Circle),
        new LessonSpec("thi nghiem", "Thí nghiệm: hình chiếu của chuyển động tròn",
            "Assets/HarmonicProjectionModel/ProjectionExperiment.prefab", null, Sim2DKind.Circle),
        new LessonSpec("con_lac_lo_xo", "Con lắc lò xo",
            null, "Assets/Video/HarmonicOscillation.webm", Sim2DKind.Spring),
        new LessonSpec("Co_nang_lac_don", "Con lắc đơn",
            "Assets/SimplePendulumModel/SimplePendulum.prefab", "Assets/Video/ConLacDon.webm", Sim2DKind.Pendulum),
        new LessonSpec("Dao_dong_tat_dan", "Dao động tắt dần",
            "Assets/DampedPendulumLabModel/DampedPendulumApparatus.prefab", "Assets/Video/DampedOscillation.webm", Sim2DKind.Damped),
    };

    private static Sprite round, shadow, scanCorner, gradient, glow, chevronLeft;
    private static TMP_FontAsset regular, bold;

    [MenuItem("Tools/AR UI/Rebuild All")]
    public static string RebuildAll()
    {
        if (!EnsureScenesSaved()) return "Aborted: an open scene has unsaved changes.";
        var log = new StringBuilder();
        PrepareAssets(log);
        SetPortraitOnly(log);
        SetAppIdentity(log);
        log.Append(ModelDressing.DressAll());
        BuildCatalog(log);
        BuildMenu(log);
        BuildAR(log);
        BuildViewer(log);
        SetBuildScenes(log);
        return log.ToString();
    }

    /// <summary>Entry point for batch mode: Unity -batchmode -quit -executeMethod ARUIBuilder.RebuildAllFromCommandLine</summary>
    public static void RebuildAllFromCommandLine() => Debug.Log("[ARUIBuilder]\n" + RebuildAll());
    public static void RebuildViewerFromCommandLine() => Debug.Log("[ARUIBuilder]\n" + RebuildViewer());

    [MenuItem("Tools/AR UI/Rebuild Viewer Scene")]
    public static string RebuildViewer()
    {
        if (!EnsureScenesSaved()) return "Aborted: an open scene has unsaved changes.";
        var log = new StringBuilder();
        PrepareAssets(log);
        BuildCatalog(log);
        BuildViewer(log);
        SetBuildScenes(log);
        return log.ToString();
    }

    [MenuItem("Tools/AR UI/Rebuild Menu Scene")]
    public static string RebuildMenu()
    {
        if (!EnsureScenesSaved()) return "Aborted: an open scene has unsaved changes.";
        var log = new StringBuilder();
        PrepareAssets(log);
        BuildMenu(log);
        return log.ToString();
    }

    [MenuItem("Tools/AR UI/Rebuild AR Scene")]
    public static string RebuildAR()
    {
        if (!EnsureScenesSaved()) return "Aborted: an open scene has unsaved changes.";
        var log = new StringBuilder();
        PrepareAssets(log);
        BuildAR(log);
        return log.ToString();
    }

    private static bool EnsureScenesSaved()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            if (SceneManager.GetSceneAt(i).isDirty)
            {
                Debug.LogError("[ARUIBuilder] Save or discard changes in the open scene(s) first.");
                return false;
            }
        }
        return true;
    }

    // ================================================================== assets

    private static void PrepareAssets(StringBuilder log)
    {
        AssetDatabase.Refresh();
        round = ImportSprite("UI_Round.png", new Vector4(63, 63, 63, 63));
        shadow = ImportSprite("UI_Shadow.png", new Vector4(80, 80, 80, 80));
        scanCorner = ImportSprite("UI_ScanCorner.png", Vector4.zero);
        gradient = ImportSprite("UI_MenuGradient.png", Vector4.zero);
        glow = ImportSprite("UI_Glow.png", Vector4.zero);
        chevronLeft = ImportSprite("UI_ChevronLeft.png", Vector4.zero);

        regular = FontAsset("NotoSans-Regular", log);
        bold = FontAsset("NotoSans-Bold", log);
    }

    private static Sprite ImportSprite(string file, Vector4 border)
    {
        string path = SpriteDir + file;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        bool changed = importer.textureType != TextureImporterType.Sprite
                       || importer.spriteBorder != border
                       || importer.mipmapEnabled
                       || importer.textureCompression != TextureImporterCompression.Uncompressed;
        if (changed)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.spritePixelsPerUnit = 100;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static TMP_FontAsset FontAsset(string name, StringBuilder log)
    {
        string assetPath = FontDir + name + " SDF.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;

        var font = AssetDatabase.LoadAssetAtPath<Font>(FontDir + name + ".ttf");
        var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9,
            UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        asset.name = name + " SDF";
        AssetDatabase.CreateAsset(asset, assetPath);

        asset.material.name = name + " SDF Material";
        AssetDatabase.AddObjectToAsset(asset.material, asset);

        // Pre-bake Vietnamese so text never waits on runtime glyph generation.
        asset.TryAddCharacters(VietnameseCharset(), out string missing);
        for (int i = 0; i < asset.atlasTextures.Length; i++)
        {
            Texture2D tex = asset.atlasTextures[i];
            if (tex == null || AssetDatabase.Contains(tex)) continue;
            tex.name = $"{name} SDF Atlas {i}";
            AssetDatabase.AddObjectToAsset(tex, asset);
        }
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        log.AppendLine($"Created font asset {assetPath}" + (string.IsNullOrEmpty(missing) ? "" : $" (missing: {missing})"));
        return asset;
    }

    private static string VietnameseCharset()
    {
        var sb = new StringBuilder();
        for (int c = 32; c < 127; c++) sb.Append((char)c);
        sb.Append("ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯư");
        for (int c = 0x1EA0; c <= 0x1EF9; c++) sb.Append((char)c);
        sb.Append("–—…·“”‘’•×°");
        return sb.ToString();
    }

    private static Sprite Icon(string name) =>
        AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + name + ".Png");

    private static void SetPortraitOnly(StringBuilder log)
    {
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;
        AssetDatabase.SaveAssets();
        log.AppendLine("Player orientation: portrait only");
    }

    private static void SetAppIdentity(StringBuilder log)
    {
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, AppId);
        PlayerSettings.productName = AppName;
        PlayerSettings.companyName = CompanyName;
        AssetDatabase.SaveAssets();
        log.AppendLine($"App identity: {AppId} / {AppName} / {CompanyName}");
    }

    private static void SetBuildScenes(StringBuilder log)
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuScenePath, true),
            new EditorBuildSettingsScene(ARScenePath, true),
            new EditorBuildSettingsScene(ViewerScenePath, true),
        };
        log.AppendLine("Build scenes: Menu, Main, Viewer");
    }

    private static LessonCatalog BuildCatalog(StringBuilder log)
    {
        var catalog = AssetDatabase.LoadAssetAtPath<LessonCatalog>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<LessonCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }
        var narration = AssetDatabase.LoadAssetAtPath<AudioClip>(NarrationClipPath);
        catalog.lessons = Lessons.Select(spec => new LessonCatalog.Lesson
        {
            title = spec.title,
            targetName = spec.target,
            model = spec.model != null ? AssetDatabase.LoadAssetAtPath<GameObject>(spec.model) : null,
            video = spec.video != null ? AssetDatabase.LoadAssetAtPath<VideoClip>(spec.video) : null,
            narration = narration,
            sim2D = spec.sim2D,
        }).ToArray();
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        foreach (var l in catalog.lessons)
            log.AppendLine($"Catalog: {l.title} model={(l.model ? l.model.name : "-")} video={(l.video ? l.video.name : "-")}");
        return catalog;
    }

    // ================================================================== menu

    private static void BuildMenu(StringBuilder log)
    {
        Scene scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        DeleteRoots(scene, log, "Canvas", "SceneManager", "UI_Menu");
        EnsureEventSystem(scene);

        GameObject canvasGo = NewCanvas("UI_Menu");
        var view = canvasGo.AddComponent<MenuView>();
        Transform root = canvasGo.transform;

        // Full-bleed background, drawn behind the safe area.
        UImage bg = Img(root, "Background", gradient, Color.white);
        Stretch(bg.rectTransform);
        UImage glowA = Img(root, "GlowAccent", glow, new Color(0.949f, 0.392f, 0.098f, 0.30f));
        Place(glowA.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-60, -300), new Vector2(1100, 1100));
        UImage glowB = Img(root, "GlowBlue", glow, new Color(0.35f, 0.55f, 1f, 0.22f));
        Place(glowB.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(80, 420), new Vector2(1200, 1200));

        RectTransform safe = NewRect(root, "SafeArea");
        Stretch(safe);
        safe.gameObject.AddComponent<SafeAreaFitter>();

        RectTransform content = NewRect(safe, "Content");
        Stretch(content);
        var group = content.gameObject.AddComponent<CanvasGroup>();
        var vlg = content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        vlg.padding = new RectOffset(64, 64, 72, 56);
        vlg.spacing = 0;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        // Badge
        RectTransform badge = Pill(content, "Badge", new Color(1f, 1f, 1f, 0.10f), 30, new RectOffset(36, 36, 16, 16));
        Text(badge, "Label", "VẬT LÝ 11  ·  DAO ĐỘNG", bold, 30, new Color(1f, 1f, 1f, 0.9f), TextAlignmentOptions.Center)
            .characterSpacing = 6;

        Spacer(content, 1f);

        // Emblem
        RectTransform emblem = NewRect(content, "Emblem");
        Layout(emblem.gameObject, prefW: 380, prefH: 380);
        UImage ring = Img(emblem, "Ring", round, new Color(1f, 1f, 1f, 0.08f), 190);
        Stretch(ring.rectTransform);
        UImage disc = Img(emblem, "Disc", round, UITheme.Accent, 130);
        Place(disc.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260, 260));
        UImage scanIcon = Img(disc.transform, "Icon", Icon("Scan"), Color.white);
        Place(scanIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140, 140));

        Gap(content, 64);
        TMP_Text title = Text(content, "Title", "Mô phỏng AR\n<color=#F26419>Vật lý 11</color>", bold, 108, Color.white, TextAlignmentOptions.Center);
        title.lineSpacing = -12;
        Layout(title.gameObject, flexW: 1);

        Gap(content, 28);
        TMP_Text subtitle = Text(content, "Subtitle",
            "Quét hình minh họa trong sách giáo khoa để xem mô hình 3D chuyển động và video bài giảng.",
            regular, 40, UITheme.OnDarkMuted, TextAlignmentOptions.Center);
        Layout(subtitle.gameObject, flexW: 1);

        Spacer(content, 1.3f);

        // Tip card
        RectTransform tip = NewRect(content, "TipCard");
        Layout(tip.gameObject, flexW: 1);
        UImage tipBg = tip.gameObject.AddComponent<UImage>();
        Rounded(tipBg, round, new Color(1f, 1f, 1f, 0.08f), 40);
        tipBg.raycastTarget = false;
        var tipRow = tip.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        tipRow.padding = new RectOffset(40, 40, 36, 36);
        tipRow.spacing = 32;
        tipRow.childAlignment = TextAnchor.MiddleLeft;
        tipRow.childControlWidth = true; tipRow.childControlHeight = true;
        tipRow.childForceExpandWidth = false; tipRow.childForceExpandHeight = false;
        UImage tipIcon = Img(tip, "Icon", Icon("Camera"), UITheme.Accent);
        Layout(tipIcon.gameObject, prefW: 72, prefH: 72);
        TMP_Text tipText = Text(tip, "Text", "Nhớ giữ máy thẳng và điều kiện chiếu sáng ổn định nhé",
            regular, 36, Color.white, TextAlignmentOptions.MidlineLeft);
        Layout(tipText.gameObject, flexW: 1);

        Gap(content, 40);
        UButton start = PrimaryButton(content, "StartButton", "Bắt đầu", Icon("Control_Play"), 152, 48, out _, out _);
        Layout(start.transform.parent.gameObject, prefH: 152, flexW: 1);

        Gap(content, 20);
        UButton library = PillButton(content, "LibraryButton", "Xem bài học không cần sách", Icon("Book"),
            new Color(1f, 1f, 1f, 0.12f), Color.white, 128, 38, out _, out _);
        Layout(library.transform.parent.gameObject, prefH: 128, flexW: 1);

        Gap(content, 28);
        TMP_Text footer = Text(content, "Footer", "Sản phẩm Demo – 2026", regular, 28, new Color(1f, 1f, 1f, 0.45f), TextAlignmentOptions.Center);
        Layout(footer.gameObject, flexW: 1);

        view.startButton = start;
        view.libraryButton = library;
        view.content = group;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Built Menu UI");
    }

    // ================================================================== AR screen

    private static void BuildAR(StringBuilder log)
    {
        Scene scene = EditorSceneManager.OpenScene(ARScenePath, OpenSceneMode.Single);
        DeleteRoots(scene, log, "UI", "SceneManager", "UI_AR", "AR Session");
        EnsureEventSystem(scene);
        ConfigureLessons(scene, log);
        SeatModelsOnPage(scene, log);
        RemoveVuforiaErrorPopup(scene, log);

        var sessionGo = new GameObject("AR Session");
        var session = sessionGo.AddComponent<ARSessionController>();

        GameObject canvasGo = NewCanvas("UI_AR");
        var view = canvasGo.AddComponent<ARHudView>();
        view.session = session;
        Transform root = canvasGo.transform;

        RectTransform safe = NewRect(root, "SafeArea");
        Stretch(safe);
        safe.gameObject.AddComponent<SafeAreaFitter>();

        // ---- Top bar
        RectTransform top = NewRect(safe, "TopBar");
        top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1); top.pivot = new Vector2(0.5f, 1);
        top.offsetMin = new Vector2(40, -40 - UITheme.IconButtonSize); top.offsetMax = new Vector2(-40, -40);

        view.backButton = IconButton(top, "BackButton", chevronLeft, new Vector2(0, 0.5f), out _);
        view.muteButton = IconButton(top, "MuteButton", Icon("Volume"), new Vector2(1, 0.5f), out view.muteIcon);
        view.soundOnIcon = Icon("Volume");
        view.soundOffIcon = Icon("Volume_Mute");

        RectTransform titleWrap = NewRect(top, "Title");
        titleWrap.anchorMin = new Vector2(0, 0.5f); titleWrap.anchorMax = new Vector2(1, 0.5f);
        titleWrap.offsetMin = new Vector2(UITheme.IconButtonSize + 24, -56); titleWrap.offsetMax = new Vector2(-UITheme.IconButtonSize - 24, 56);
        view.titleGroup = titleWrap.gameObject.AddComponent<CanvasGroup>();
        UImage titleBg = Elevated(titleWrap, "Pill", UITheme.Surface, 56);
        TMP_Text titleText = Text(titleBg.transform, "Text", "Bài học", bold, 38, UITheme.Ink, TextAlignmentOptions.Center);
        Stretch(titleText.rectTransform, 28, 8);
        titleText.enableAutoSizing = true; titleText.fontSizeMin = 26; titleText.fontSizeMax = 38;
        titleText.overflowMode = TextOverflowModes.Ellipsis;
        view.titleText = titleText;

        // ---- Scanning state
        RectTransform scan = NewRect(safe, "Scanning");
        Stretch(scan);
        view.scanGroup = scan.gameObject.AddComponent<CanvasGroup>();

        RectTransform frame = NewRect(scan, "ScanFrame");
        frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 0.54f);
        frame.sizeDelta = new Vector2(720, 960);
        view.scanFrame = frame;
        Corner(frame, "TopLeft", new Vector2(0, 1), new Vector3(1, 1, 1));
        Corner(frame, "TopRight", new Vector2(1, 1), new Vector3(-1, 1, 1));
        Corner(frame, "BottomLeft", new Vector2(0, 0), new Vector3(1, -1, 1));
        Corner(frame, "BottomRight", new Vector2(1, 0), new Vector3(-1, -1, 1));

        RectTransform hint = NewRect(scan, "HintCard");
        hint.anchorMin = new Vector2(0, 0); hint.anchorMax = new Vector2(1, 0); hint.pivot = new Vector2(0.5f, 0);
        hint.offsetMin = new Vector2(40, 40); hint.offsetMax = new Vector2(-40, 40 + 200);
        UImage hintBg = Elevated(hint, "Card", UITheme.Surface, UITheme.CardRadius);
        var hintRow = hintBg.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        hintRow.padding = new RectOffset(44, 44, 32, 32); hintRow.spacing = 32;
        hintRow.childAlignment = TextAnchor.MiddleLeft;
        hintRow.childControlWidth = true; hintRow.childControlHeight = true;
        hintRow.childForceExpandWidth = false; hintRow.childForceExpandHeight = false;
        RectTransform hintIconWrap = NewRect(hintBg.transform, "IconDisc");
        Layout(hintIconWrap.gameObject, prefW: 112, prefH: 112);
        UImage hintDisc = Img(hintIconWrap, "Disc", round, UITheme.AccentSoft, 56);
        Stretch(hintDisc.rectTransform);
        UImage hintIcon = Img(hintIconWrap, "Icon", Icon("Scan"), UITheme.Accent);
        Place(hintIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60, 60));
        RectTransform hintCol = NewRect(hintBg.transform, "TextColumn");
        Layout(hintCol.gameObject, flexW: 1);
        var hintColLayout = hintCol.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        hintColLayout.spacing = 6;
        hintColLayout.childAlignment = TextAnchor.MiddleLeft;
        hintColLayout.childControlWidth = true; hintColLayout.childControlHeight = true;
        hintColLayout.childForceExpandWidth = true; hintColLayout.childForceExpandHeight = false;
        Text(hintCol, "Title", "Hướng camera vào hình minh họa", bold, 38, UITheme.Ink, TextAlignmentOptions.Left);
        Text(hintCol, "Body", "Giữ máy ổn định, cách trang sách 20–30 cm", regular, 32, UITheme.InkMuted, TextAlignmentOptions.Left);

        // ---- Starting state
        RectTransform starting = NewRect(safe, "Starting");
        Stretch(starting);
        view.startingGroup = starting.gameObject.AddComponent<CanvasGroup>();
        RectTransform startPill = NewRect(starting, "Pill");
        Place(startPill, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 112));
        UImage startBg = Elevated(startPill, "Body", UITheme.Surface, 56);
        TMP_Text startText = Text(startBg.transform, "Text", "Đang khởi động camera…", bold, 36, UITheme.Ink, TextAlignmentOptions.Center);
        Stretch(startText.rectTransform, 24, 0);

        // ---- Lesson controls (bottom sheet)
        RectTransform bar = NewRect(safe, "LessonBar");
        bar.anchorMin = new Vector2(0, 0); bar.anchorMax = new Vector2(1, 0); bar.pivot = new Vector2(0.5f, 0);
        bar.offsetMin = new Vector2(40, 0); bar.offsetMax = new Vector2(-40, 0);
        bar.sizeDelta = new Vector2(-80, 192);
        bar.anchoredPosition = new Vector2(0, 40);
        view.bottomBar = bar;
        view.bottomGroup = bar.gameObject.AddComponent<CanvasGroup>();
        UImage barBg = Elevated(bar, "Card", UITheme.Surface, 56);
        var barRow = barBg.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        barRow.padding = new RectOffset(28, 28, 28, 28); barRow.spacing = 20;
        barRow.childAlignment = TextAnchor.MiddleCenter;
        barRow.childControlWidth = true; barRow.childControlHeight = true;
        barRow.childForceExpandWidth = false; barRow.childForceExpandHeight = true;

        view.dataButton = SquareButton(barBg.transform, "DataButton", Icon("Graph"), UITheme.SurfaceSoft, 136, out view.dataIcon);
        view.replayButton = PillButton(barBg.transform, "ReplayButton", "Xem lại", Icon("Reset"),
            UITheme.SurfaceSoft, UITheme.Ink, 136, 38, out _, out _);
        Layout(view.replayButton.transform.parent.gameObject, flexW: 1f);
        view.narrationButton = PillButton(barBg.transform, "NarrationButton", "Thuyết minh", Icon("Control_Play"),
            UITheme.Accent, Color.white, 136, 38, out view.narrationIcon, out view.narrationLabel);
        Layout(view.narrationButton.transform.parent.gameObject, flexW: 1.3f);
        view.playIcon = Icon("Control_Play");
        view.pauseIcon = Icon("Control_Pause");

        // ---- Live data card, above the lesson bar
        view.dataPanel = BuildDataPanel(safe, 40 + 192 + 24, out view.dataGroup);

        // ---- Blocking card (permission / error), covers the full screen
        RectTransform blocker = NewRect(root, "Blocker");
        Stretch(blocker);
        view.blockerGroup = blocker.gameObject.AddComponent<CanvasGroup>();
        UImage scrim = Img(blocker, "Scrim", null, UITheme.Scrim);
        scrim.raycastTarget = true;
        Stretch(scrim.rectTransform);
        RectTransform blockerSafe = NewRect(blocker, "SafeArea");
        Stretch(blockerSafe);
        blockerSafe.gameObject.AddComponent<SafeAreaFitter>();
        RectTransform card = NewRect(blockerSafe, "Card");
        card.anchorMin = new Vector2(0, 0.5f); card.anchorMax = new Vector2(1, 0.5f); card.pivot = new Vector2(0.5f, 0.5f);
        card.offsetMin = new Vector2(48, 0); card.offsetMax = new Vector2(-48, 0);
        // The card hugs its content: Card lays out Body (the shadow opts out) and fits its height.
        var cardLayout = card.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        cardLayout.childControlWidth = true; cardLayout.childControlHeight = true;
        cardLayout.childForceExpandWidth = true; cardLayout.childForceExpandHeight = false;
        card.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit =
            UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
        UImage cardBg = Elevated(card, "Body", Color.white, UITheme.CardRadius);
        var col = cardBg.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        col.padding = new RectOffset(56, 56, 64, 56); col.spacing = 28;
        col.childAlignment = TextAnchor.UpperCenter;
        col.childControlWidth = true; col.childControlHeight = true;
        col.childForceExpandWidth = false; col.childForceExpandHeight = false;
        RectTransform bIconWrap = NewRect(cardBg.transform, "IconDisc");
        Layout(bIconWrap.gameObject, prefW: 160, prefH: 160);
        UImage bDisc = Img(bIconWrap, "Disc", round, UITheme.AccentSoft, 80);
        Stretch(bDisc.rectTransform);
        UImage bIcon = Img(bIconWrap, "Icon", Icon("Camera"), UITheme.Accent);
        Place(bIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84, 84));
        view.blockerTitle = Text(cardBg.transform, "Title", "Cần quyền dùng camera", bold, 48, UITheme.Ink, TextAlignmentOptions.Center);
        Layout(view.blockerTitle.gameObject, flexW: 1);
        view.blockerBody = Text(cardBg.transform, "Body", "", regular, 34, UITheme.InkMuted, TextAlignmentOptions.Center);
        Layout(view.blockerBody.gameObject, flexW: 1);
        Gap(cardBg.transform, 12);
        view.blockerButton = PrimaryButton(cardBg.transform, "ActionButton", "Cấp quyền camera", null, 136, 40, out _, out view.blockerButtonLabel);
        Layout(view.blockerButton.transform.parent.gameObject, prefH: 136, flexW: 1);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Built AR UI");
    }

    private static void ConfigureLessons(Scene scene, StringBuilder log)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(NarrationClipPath);
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            int specIndex = System.Array.FindIndex(Lessons, l => l.target == go.name);
            if (specIndex < 0) continue;
            string title = Lessons[specIndex].title;

            var lesson = go.GetComponent<ARLesson>();
            if (lesson == null) lesson = go.AddComponent<ARLesson>();
            lesson.title = title;
            lesson.video = go.GetComponentInChildren<VideoPlayer>(true);
            lesson.model = FindApparatus(go);

            AudioSource audio = go.GetComponentInChildren<AudioSource>(true);
            if (audio == null)
            {
                var child = new GameObject("Narration");
                child.transform.SetParent(go.transform, false);
                audio = child.AddComponent<AudioSource>();
            }
            if (audio.clip == null) audio.clip = clip;
            audio.playOnAwake = false;
            audio.loop = false;
            audio.spatialBlend = 0f;
            lesson.narration = audio;

            if (lesson.video != null)
            {
                lesson.video.playOnAwake = false;
                lesson.video.isLooping = false;
            }

            // Video playback is now driven by ARSessionController (pause/resume instead of stop).
            var handler = go.GetComponent<DefaultObserverEventHandler>();
            if (handler != null)
            {
                int removed = RemoveVideoListeners(handler.OnTargetFound) + RemoveVideoListeners(handler.OnTargetLost);
                if (removed > 0) log.AppendLine($"  {go.name}: removed {removed} VideoPlayer listener(s) from Vuforia events");
            }
            EditorUtility.SetDirty(go);
            log.AppendLine($"Lesson '{title}' on {go.name}: video={(lesson.video ? lesson.video.name : "none")}, narration={audio.name}");
        }
    }

    /// <summary>
    /// Stand each apparatus upright on its page: keep its position across the page, its heading
    /// and its scale, drop any tilt, and move it so its lowest point touches the page plane.
    /// </summary>
    private static void SeatModelsOnPage(Scene scene, StringBuilder log)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            var lesson = go.GetComponent<ARLesson>();
            if (lesson == null || lesson.model == null) continue;
            Transform t = lesson.model.transform;
            Vector3 euler = t.localEulerAngles;
            t.localRotation = Quaternion.Euler(0f, euler.y, 0f);

            // The contact shadow lies on the model's floor; LineRenderer bounds are not
            // reliable in edit mode (their points are set at runtime), so skip those.
            float minY;
            Transform shadowQuad = t.Find("ContactShadow");
            if (shadowQuad != null) minY = shadowQuad.position.y;
            else
            {
                minY = float.PositiveInfinity;
                foreach (Renderer r in lesson.model.GetComponentsInChildren<Renderer>(true))
                    if (!(r is LineRenderer) && r.GetComponent<TextMesh>() == null) minY = Mathf.Min(minY, r.bounds.min.y);
            }
            float pageY = go.transform.position.y;
            t.position += Vector3.up * (pageY - minY);
            EditorUtility.SetDirty(t);
            log.AppendLine($"Seated {go.name}: tilt ({euler.x:F0},{euler.z:F0}) removed, lifted {(pageY - minY) * 100f:+0.0;-0.0} cm");
        }
    }

    private static int RemoveVideoListeners(UnityEngine.Events.UnityEvent evt)
    {
        int removed = 0;
        for (int i = evt.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            // VideoPlayer calls, plus leftovers whose target was deleted (e.g. on "thi nghiem").
            if (evt.GetPersistentTarget(i) is VideoPlayer || evt.GetPersistentTarget(i) == null)
            {
                UnityEventTools.RemovePersistentListener(evt, i);
                removed++;
            }
        }
        return removed;
    }

    private static void RemoveVuforiaErrorPopup(Scene scene, StringBuilder log)
    {
        // Its IMGUI popup is replaced by the HUD's blocking card.
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            foreach (var handler in go.GetComponentsInChildren<DefaultInitializationErrorHandler>(true))
            {
                log.AppendLine($"Removed DefaultInitializationErrorHandler from {handler.gameObject.name}");
                Object.DestroyImmediate(handler);
            }
        }
    }

    // ================================================================== live data panel

    private static GameObject FindApparatus(GameObject target)
    {
        foreach (Transform child in target.transform)
            if (SimulationReadout.Find(child.gameObject) != null) return child.gameObject;
        return null;
    }

    /// <summary>Card with four live values and a scrolling graph, docked above the bottom bar.</summary>
    private static SimulationPanelView BuildDataPanel(Transform parent, float bottom, out CanvasGroup group)
    {
        RectTransform root = NewRect(parent, "DataPanel");
        root.anchorMin = new Vector2(0, 0); root.anchorMax = new Vector2(1, 0); root.pivot = new Vector2(0.5f, 0);
        root.sizeDelta = new Vector2(-80, 660);
        root.anchoredPosition = new Vector2(0, bottom);
        group = root.gameObject.AddComponent<CanvasGroup>();
        var view = root.gameObject.AddComponent<SimulationPanelView>();

        UImage card = Elevated(root, "Card", UITheme.Surface, UITheme.CardRadius);
        card.raycastTarget = true; // gestures that start on the card don't rotate the model
        var col = card.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        col.padding = new RectOffset(40, 40, 32, 36); col.spacing = 20;
        col.childControlWidth = true; col.childControlHeight = true;
        col.childForceExpandWidth = true; col.childForceExpandHeight = false;

        RectTransform header = NewRect(card.transform, "Header");
        Layout(header.gameObject, prefH: 72);
        var headerRow = header.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        headerRow.childAlignment = TextAnchor.MiddleLeft; headerRow.spacing = 16;
        headerRow.childControlWidth = true; headerRow.childControlHeight = true;
        headerRow.childForceExpandWidth = false; headerRow.childForceExpandHeight = true;
        TMP_Text heading = Text(header, "Title", "Số liệu trực tiếp", bold, 36, UITheme.Ink, TextAlignmentOptions.MidlineLeft);
        Layout(heading.gameObject, flexW: 1);
        view.restartButton = PillButton(header, "RestartButton", "Chạy lại", Icon("Reset"), UITheme.SurfaceSoft, UITheme.Ink, 72, 28, out _, out _);
        Layout(view.restartButton.transform.parent.gameObject, prefW: 220, prefH: 72);

        RectTransform stats = NewRect(card.transform, "Stats");
        var statsCol = stats.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        statsCol.spacing = 16;
        statsCol.childControlWidth = true; statsCol.childControlHeight = true;
        statsCol.childForceExpandWidth = true; statsCol.childForceExpandHeight = false;
        view.statLabels = new TMP_Text[4];
        view.statValues = new TMP_Text[4];
        for (int row = 0; row < 2; row++)
        {
            RectTransform r = NewRect(stats, "Row" + row);
            Layout(r.gameObject, prefH: 116);
            var h = r.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            h.spacing = 16;
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = true; h.childForceExpandHeight = true;
            for (int c = 0; c < 2; c++)
            {
                int i = row * 2 + c;
                RectTransform cell = NewRect(r, "Stat" + i);
                var cellLe = cell.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                cellLe.minWidth = 0; cellLe.preferredWidth = 0; cellLe.flexibleWidth = 1; // equal columns
                UImage cellBg = cell.gameObject.AddComponent<UImage>();
                Rounded(cellBg, round, UITheme.SurfaceSoft, 28);
                cellBg.raycastTarget = false;
                var v = cell.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
                v.padding = new RectOffset(28, 20, 14, 14); v.spacing = 2;
                v.childAlignment = TextAnchor.MiddleLeft;
                v.childControlWidth = true; v.childControlHeight = true;
                v.childForceExpandWidth = true; v.childForceExpandHeight = false;
                view.statLabels[i] = Text(cell, "Label", "", regular, 26, UITheme.InkMuted, TextAlignmentOptions.Left);
                view.statValues[i] = Text(cell, "Value", "", bold, 38, UITheme.Ink, TextAlignmentOptions.Left);
                view.statValues[i].textWrappingMode = TextWrappingModes.NoWrap;
                view.statValues[i].enableAutoSizing = true; view.statValues[i].fontSizeMin = 26; view.statValues[i].fontSizeMax = 38;
            }
        }

        RectTransform graphBox = NewRect(card.transform, "GraphBox");
        Layout(graphBox.gameObject, prefH: 220, flexH: 1);
        UImage graphBg = graphBox.gameObject.AddComponent<UImage>();
        Rounded(graphBg, round, UITheme.SurfaceSoft, 28);
        graphBg.raycastTarget = false;
        view.graphLabel = Text(graphBox, "Axis", "x", bold, 26, UITheme.InkMuted, TextAlignmentOptions.TopLeft);
        Stretch(view.graphLabel.rectTransform, 24, 14);
        RectTransform plot = NewRect(graphBox, "Plot");
        Stretch(plot);
        plot.offsetMin = new Vector2(24, 20); plot.offsetMax = new Vector2(-24, -48);
        view.graph = plot.gameObject.AddComponent<LineGraph>();
        view.graph.lineColor = UITheme.Accent;
        view.graph.raycastTarget = false;
        return view;
    }

    /// <summary>Fixed-size rounded square holding one icon, for use inside a layout row.</summary>
    private static UButton SquareButton(Transform parent, string name, Sprite icon, Color bg, float size, out UImage iconImage)
    {
        RectTransform wrap = NewRect(parent, name);
        Layout(wrap.gameObject, prefW: size, prefH: size);
        RectTransform bodyRt = NewRect(wrap, "Body");
        Stretch(bodyRt);
        UImage body = bodyRt.gameObject.AddComponent<UImage>();
        Rounded(body, round, bg, size / 2f);
        body.raycastTarget = true;
        var button = body.gameObject.AddComponent<UButton>();
        button.targetGraphic = body;
        SetTint(button);
        body.gameObject.AddComponent<PressFeedback>();
        iconImage = Img(body.transform, "Icon", icon, UITheme.Ink);
        Place(iconImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60, 60));
        return button;
    }

    // ================================================================== no-book viewer

    private static void BuildViewer(StringBuilder log)
    {
        LessonCatalog catalog = AssetDatabase.LoadAssetAtPath<LessonCatalog>(CatalogPath);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.58f, 0.62f, 0.70f);

        var camGo = new GameObject("ViewerCamera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = UITheme.Hex("E6ECF5");
        cam.fieldOfView = 40f;
        camGo.AddComponent<AudioListener>();
        var orbit = camGo.AddComponent<OrbitCameraController>();

        var key = new GameObject("KeyLight").AddComponent<Light>();
        key.type = LightType.Directional; key.intensity = 1.25f; key.shadows = LightShadows.Soft;
        key.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
        var fill = new GameObject("FillLight").AddComponent<Light>();
        fill.type = LightType.Directional; fill.intensity = 0.45f; fill.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.Euler(20f, 150f, 0f);

        var modelRoot = new GameObject("ModelRoot").transform;
        var videoGo = new GameObject("VideoPlayer");
        var video = videoGo.AddComponent<VideoPlayer>();
        video.audioOutputMode = VideoAudioOutputMode.None;
        var narrationGo = new GameObject("Narration");
        var narration = narrationGo.AddComponent<AudioSource>();
        narration.spatialBlend = 0f;

        EnsureEventSystem(scene);

        GameObject canvasGo = NewCanvas("UI_Viewer");
        var view = canvasGo.AddComponent<ViewerController>();
        view.catalog = catalog;
        view.orbit = orbit;
        view.modelRoot = modelRoot;
        view.videoPlayer = video;
        view.narration = narration;
        view.playIcon = Icon("Control_Play");
        view.pauseIcon = Icon("Control_Pause");
        Transform root = canvasGo.transform;

        // ---------------- list screen
        RectTransform list = NewRect(root, "LessonList");
        Stretch(list);
        view.listGroup = list.gameObject.AddComponent<CanvasGroup>();
        UImage listBg = Img(list, "Background", null, UITheme.Hex("F3F6FB"));
        Stretch(listBg.rectTransform);
        listBg.raycastTarget = true;
        RectTransform listSafe = NewRect(list, "SafeArea");
        Stretch(listSafe);
        listSafe.gameObject.AddComponent<SafeAreaFitter>();

        RectTransform listTop = NewRect(listSafe, "TopBar");
        listTop.anchorMin = new Vector2(0, 1); listTop.anchorMax = new Vector2(1, 1); listTop.pivot = new Vector2(0.5f, 1);
        listTop.offsetMin = new Vector2(40, -40 - UITheme.IconButtonSize); listTop.offsetMax = new Vector2(-40, -40);
        view.listBackButton = IconButton(listTop, "BackButton", chevronLeft, new Vector2(0, 0.5f), out _);

        RectTransform listContent = NewRect(listSafe, "Content");
        Stretch(listContent);
        var lc = listContent.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        lc.padding = new RectOffset(40, 40, 40 + (int)UITheme.IconButtonSize + 36, 40); lc.spacing = 0;
        lc.childControlWidth = true; lc.childControlHeight = true;
        lc.childForceExpandWidth = true; lc.childForceExpandHeight = false;
        Text(listContent, "Title", "Bài học", bold, 72, UITheme.Ink, TextAlignmentOptions.Left);
        Gap(listContent, 8);
        Text(listContent, "Subtitle", "Xem mô hình 3D và video bài giảng, không cần sách.", regular, 34, UITheme.InkMuted, TextAlignmentOptions.Left);
        Gap(listContent, 40);

        view.lessonButtons = new UButton[catalog.lessons.Length];
        for (int i = 0; i < catalog.lessons.Length; i++)
        {
            if (i > 0) Gap(listContent, 24);
            view.lessonButtons[i] = LessonCard(listContent, catalog.lessons[i]);
        }
        Spacer(listContent, 1f);

        // ---------------- detail screen (3D shows through)
        RectTransform detail = NewRect(root, "LessonDetail");
        Stretch(detail);
        view.detailGroup = detail.gameObject.AddComponent<CanvasGroup>();
        RectTransform safe = NewRect(detail, "SafeArea");
        Stretch(safe);
        safe.gameObject.AddComponent<SafeAreaFitter>();

        RectTransform top = NewRect(safe, "TopBar");
        top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1); top.pivot = new Vector2(0.5f, 1);
        top.offsetMin = new Vector2(40, -40 - UITheme.IconButtonSize); top.offsetMax = new Vector2(-40, -40);
        view.detailBackButton = IconButton(top, "BackButton", chevronLeft, new Vector2(0, 0.5f), out _);
        view.topBar = top;
        RectTransform titleWrap = NewRect(top, "Title");
        titleWrap.anchorMin = new Vector2(0, 0.5f); titleWrap.anchorMax = new Vector2(1, 0.5f);
        titleWrap.offsetMin = new Vector2(UITheme.IconButtonSize + 24, -56); titleWrap.offsetMax = new Vector2(0, 56);
        UImage titleBg = Elevated(titleWrap, "Pill", UITheme.Surface, 56);
        view.titleText = Text(titleBg.transform, "Text", "", bold, 38, UITheme.Ink, TextAlignmentOptions.Center);
        Stretch(view.titleText.rectTransform, 28, 8);
        view.titleText.enableAutoSizing = true; view.titleText.fontSizeMin = 26; view.titleText.fontSizeMax = 38;
        view.titleText.overflowMode = TextOverflowModes.Ellipsis;

        // Segmented tabs: 3D model | video
        RectTransform tabs = NewRect(safe, "Tabs");
        tabs.anchorMin = tabs.anchorMax = new Vector2(0.5f, 1); tabs.pivot = new Vector2(0.5f, 1);
        tabs.sizeDelta = new Vector2(880, 100);
        tabs.anchoredPosition = new Vector2(0, -40 - UITheme.IconButtonSize - 28);
        UImage tabsBg = tabs.gameObject.AddComponent<UImage>();
        Rounded(tabsBg, round, UITheme.Hex("D6DDEA"), 50);
        var tabRow = tabs.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        tabRow.padding = new RectOffset(8, 8, 8, 8); tabRow.spacing = 8;
        tabRow.childControlWidth = true; tabRow.childControlHeight = true;
        tabRow.childForceExpandWidth = true; tabRow.childForceExpandHeight = true;
        view.tabs = tabs.gameObject;
        view.modelTab = Tab(tabs, "ModelTab", "Mô hình 3D", out view.modelTabBg, out view.modelTabLabel);
        view.sim2DTab = Tab(tabs, "Sim2DTab", "Mô phỏng 2D", out view.sim2DTabBg, out view.sim2DTabLabel);
        view.videoTab = Tab(tabs, "VideoTab", "Video", out view.videoTabBg, out view.videoTabLabel);

        // Gesture hint for the 3D view
        RectTransform hint = NewRect(safe, "GestureHint");
        hint.anchorMin = hint.anchorMax = new Vector2(0.5f, 0); hint.pivot = new Vector2(0.5f, 0);
        hint.sizeDelta = new Vector2(760, 84);
        hint.anchoredPosition = new Vector2(0, 40 + 192 + 32);
        view.gestureHint = hint.gameObject.AddComponent<CanvasGroup>();
        view.gestureHint.blocksRaycasts = false; view.gestureHint.interactable = false;
        UImage hintBg = Img(hint, "Pill", round, new Color(0.06f, 0.09f, 0.16f, 0.72f), 42);
        Stretch(hintBg.rectTransform);
        TMP_Text hintText = Text(hintBg.transform, "Text", "Kéo để xoay  ·  Chụm hai ngón để phóng to", regular, 30, Color.white, TextAlignmentOptions.Center);
        Stretch(hintText.rectTransform, 24, 0);

        // Video view
        RectTransform videoView = NewRect(safe, "VideoView");
        Stretch(videoView);
        videoView.offsetMin = new Vector2(40, 40 + 192 + 32);
        videoView.offsetMax = new Vector2(-40, -(40 + UITheme.IconButtonSize + 28 + 100 + 40));
        view.videoGroup = videoView.gameObject.AddComponent<CanvasGroup>();
        RectTransform screenArea = NewRect(videoView, "ScreenArea");
        Stretch(screenArea);
        screenArea.offsetMin = new Vector2(0, 128 + 40);
        RectTransform screen = NewRect(screenArea, "Screen");
        screen.anchorMin = Vector2.zero; screen.anchorMax = Vector2.one;
        view.videoAspect = screen.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
        view.videoAspect.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
        view.videoAspect.aspectRatio = 16f / 9f;
        UImage screenBg = Elevated(screen, "Frame", UITheme.Navy, 36);
        RectTransform rawRt = NewRect(screenBg.transform, "Video");
        Stretch(rawRt, 14, 14);
        view.videoImage = rawRt.gameObject.AddComponent<UnityEngine.UI.RawImage>();
        view.videoImage.raycastTarget = false;
        RectTransform controls = NewRect(videoView, "Controls");
        controls.anchorMin = new Vector2(0, 0); controls.anchorMax = new Vector2(1, 0); controls.pivot = new Vector2(0.5f, 0);
        controls.sizeDelta = new Vector2(0, 128);
        controls.anchoredPosition = Vector2.zero;
        var crow = controls.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        crow.spacing = 24; crow.childAlignment = TextAnchor.MiddleCenter;
        crow.childControlWidth = true; crow.childControlHeight = true;
        crow.childForceExpandWidth = false; crow.childForceExpandHeight = false;
        view.videoReplayButton = PillButton(controls, "ReplayButton", "Xem lại", Icon("Reset"), Color.white, UITheme.Ink, 128, 36, out _, out _);
        Layout(view.videoReplayButton.transform.parent.gameObject, prefW: 300, prefH: 128);
        view.videoPlayButton = SquareButton(controls, "PlayButton", Icon("Control_Pause"), UITheme.Accent, 128, out view.videoPlayIcon);
        view.videoPlayIcon.color = Color.white;

        // Interactive 2D simulations (same band as the video view)
        BuildSim2D(safe, view);

        // Bottom bar
        RectTransform bar = NewRect(safe, "LessonBar");
        bar.anchorMin = new Vector2(0, 0); bar.anchorMax = new Vector2(1, 0); bar.pivot = new Vector2(0.5f, 0);
        bar.sizeDelta = new Vector2(-80, 192);
        bar.anchoredPosition = new Vector2(0, 40);
        view.bottomBar = bar;
        UImage barBg = Elevated(bar, "Card", UITheme.Surface, 56);
        barBg.raycastTarget = true;
        var barRow = barBg.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        barRow.padding = new RectOffset(28, 28, 28, 28); barRow.spacing = 20;
        barRow.childAlignment = TextAnchor.MiddleCenter;
        barRow.childControlWidth = true; barRow.childControlHeight = true;
        barRow.childForceExpandWidth = false; barRow.childForceExpandHeight = true;
        view.dataButton = SquareButton(barBg.transform, "DataButton", Icon("Graph"), UITheme.SurfaceSoft, 136, out view.dataIcon);
        view.narrationButton = PillButton(barBg.transform, "NarrationButton", "Nghe thuyết minh", Icon("Control_Play"),
            UITheme.Accent, Color.white, 136, 38, out view.narrationIcon, out view.narrationLabel);
        Layout(view.narrationButton.transform.parent.gameObject, flexW: 1f);

        view.dataPanel = BuildDataPanel(safe, 40 + 192 + 24, out view.dataGroup);

        EditorSceneManager.SaveScene(scene, ViewerScenePath);
        log.AppendLine("Built Viewer scene");
    }

    private static UButton LessonCard(Transform parent, LessonCatalog.Lesson lesson)
    {
        RectTransform wrap = NewRect(parent, "Lesson " + lesson.title);
        Layout(wrap.gameObject, prefH: 176);
        UImage body = Elevated(wrap, "Body", Color.white, 40);
        body.raycastTarget = true;
        var button = body.gameObject.AddComponent<UButton>();
        button.targetGraphic = body;
        SetTint(button);
        body.gameObject.AddComponent<PressFeedback>();
        var row = body.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        row.padding = new RectOffset(32, 36, 24, 24); row.spacing = 32;
        row.childAlignment = TextAnchor.MiddleLeft;
        row.childControlWidth = true; row.childControlHeight = true;
        row.childForceExpandWidth = false; row.childForceExpandHeight = false;

        RectTransform disc = NewRect(body.transform, "IconDisc");
        Layout(disc.gameObject, prefW: 112, prefH: 112);
        UImage discBg = Img(disc, "Disc", round, UITheme.AccentSoft, 56);
        Stretch(discBg.rectTransform);
        UImage icon = Img(disc, "Icon", Icon(lesson.HasModel ? "Flask_01" : "Video"), UITheme.Accent);
        Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60, 60));

        RectTransform textCol = NewRect(body.transform, "Text");
        Layout(textCol.gameObject, flexW: 1);
        var tc = textCol.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        tc.spacing = 6; tc.childAlignment = TextAnchor.MiddleLeft;
        tc.childControlWidth = true; tc.childControlHeight = true;
        tc.childForceExpandWidth = true; tc.childForceExpandHeight = false;
        TMP_Text title = Text(textCol, "Title", lesson.title, bold, 36, UITheme.Ink, TextAlignmentOptions.Left);
        title.enableAutoSizing = true; title.fontSizeMin = 28; title.fontSizeMax = 36;
        var parts = new List<string>();
        if (lesson.HasModel) parts.Add("Mô hình 3D");
        if (lesson.HasSim2D) parts.Add("Mô phỏng 2D");
        if (lesson.HasVideo) parts.Add("Video");
        string tags = string.Join("  ·  ", parts);
        Text(textCol, "Tags", tags, regular, 28, UITheme.InkMuted, TextAlignmentOptions.Left);

        UImage chevron = Img(body.transform, "Chevron", chevronLeft, UITheme.InkMuted);
        Layout(chevron.gameObject, prefW: 44, prefH: 44);
        chevron.rectTransform.localScale = new Vector3(-1, 1, 1);
        return button;
    }

    // ================================================================== 2D simulations

    private static void BuildSim2D(Transform safe, ViewerController view)
    {
        RectTransform area = NewRect(safe, "Sim2DView");
        Stretch(area);
        area.offsetMin = new Vector2(40, 40 + 192 + 28);
        area.offsetMax = new Vector2(-40, -(40 + UITheme.IconButtonSize + 28 + 100 + 28));
        view.sim2DGroup = area.gameObject.AddComponent<CanvasGroup>();
        var sim = area.gameObject.AddComponent<Sim2DSimulation>();
        view.sim2D = sim;
        sim.playSprite = Icon("Control_Play");
        sim.pauseSprite = Icon("Control_Pause");
        var col = area.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        col.spacing = 24;
        col.childControlWidth = true; col.childControlHeight = true;
        col.childForceExpandWidth = true; col.childForceExpandHeight = false;

        // ---- Drawing + graph + derived values
        RectTransform top = NewRect(area, "SimCard");
        Layout(top.gameObject, flexH: 1);
        UImage topCard = Elevated(top, "Card", UITheme.Surface, UITheme.CardRadius);
        var row = topCard.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        row.padding = new RectOffset(16, 28, 24, 28); row.spacing = 16;
        row.childControlWidth = true; row.childControlHeight = true;
        row.childForceExpandWidth = false; row.childForceExpandHeight = true;

        RectTransform drawingRt = NewRect(topCard.transform, "Drawing");
        var drawingLe = drawingRt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        drawingLe.minWidth = 0; drawingLe.preferredWidth = 0; drawingLe.flexibleWidth = 1f;
        // One drawing per kind, stacked in the same rect; the simulation shows the active one.
        sim.springDrawing = Sim2DDrawing<Spring2DGraphic>(drawingRt, "Spring",
            ("O", UITheme.Ink), ("+A", UITheme.InkMuted), ("−A", UITheme.InkMuted), ("x", UITheme.Ink));
        sim.pendulumDrawing = Sim2DDrawing<Pendulum2DGraphic>(drawingRt, "Pendulum",
            ("O", UITheme.Ink), ("α<sub>0</sub>", UITheme.InkMuted), ("l", UITheme.Ink), ("α", UITheme.Ink));
        sim.circleDrawing = Sim2DDrawing<Circle2DGraphic>(drawingRt, "Circle",
            ("O", UITheme.Ink), ("M", UITheme.Hex("295CBF")), ("P", UITheme.Accent), ("x", UITheme.Ink));

        RectTransform right = NewRect(topCard.transform, "Readouts");
        var rightLe = right.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        rightLe.minWidth = 0; rightLe.preferredWidth = 0; rightLe.flexibleWidth = 1.15f;
        var rcol = right.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        rcol.spacing = 14;
        rcol.childControlWidth = true; rcol.childControlHeight = true;
        rcol.childForceExpandWidth = true; rcol.childForceExpandHeight = false;

        RectTransform graphBox = NewRect(right, "GraphBox");
        Shrinkable(graphBox.gameObject, min: 80, preferred: 160, flexible: 1);
        UImage graphBg = graphBox.gameObject.AddComponent<UImage>();
        Rounded(graphBg, round, UITheme.SurfaceSoft, 28);
        graphBg.raycastTarget = false;
        sim.graphLabel = Text(graphBox, "Axis", "x (cm)", bold, 24, UITheme.InkMuted, TextAlignmentOptions.TopLeft);
        Stretch(sim.graphLabel.rectTransform, 20, 12);
        RectTransform plot = NewRect(graphBox, "Plot");
        Stretch(plot);
        plot.offsetMin = new Vector2(18, 16); plot.offsetMax = new Vector2(-18, -42);
        sim.graph = plot.gameObject.AddComponent<LineGraph>();
        sim.graph.lineColor = UITheme.Accent;
        sim.graph.raycastTarget = false;

        sim.statLabels = new TMP_Text[4];
        sim.statValues = new TMP_Text[4];
        for (int i = 0; i < 4; i++)
        {
            RectTransform cell = NewRect(right, "Stat" + i);
            Shrinkable(cell.gameObject, min: 60, preferred: 92, flexible: 0);
            UImage cellBg = cell.gameObject.AddComponent<UImage>();
            Rounded(cellBg, round, UITheme.SurfaceSoft, 24);
            cellBg.raycastTarget = false;
            var h = cell.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            h.padding = new RectOffset(22, 22, 8, 8); h.spacing = 8;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = false; h.childForceExpandHeight = true;
            sim.statLabels[i] = Text(cell, "Label", "", regular, 26, UITheme.InkMuted, TextAlignmentOptions.MidlineLeft);
            Layout(sim.statLabels[i].gameObject, flexW: 1);
            sim.statValues[i] = Text(cell, "Value", "", bold, 32, UITheme.Ink, TextAlignmentOptions.MidlineRight);
            sim.statValues[i].textWrappingMode = TextWrappingModes.NoWrap;
        }

        // ---- Parameter sliders
        RectTransform controls = NewRect(area, "Controls");
        UImage ctrlCard = Elevated(controls, "Card", UITheme.Surface, UITheme.CardRadius);
        ctrlCard.raycastTarget = true;
        var ccol = ctrlCard.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        ccol.padding = new RectOffset(36, 36, 24, 24); ccol.spacing = 6;
        ccol.childControlWidth = true; ccol.childControlHeight = true;
        ccol.childForceExpandWidth = true; ccol.childForceExpandHeight = false;
        // Height for four rows here; Sim2DSimulation resizes it to the rows the current kind uses.
        Layout(controls.gameObject, prefH: 24 + 88 + 4 * 116 + 4 * 6 + 24);
        sim.controlsLayout = controls.GetComponent<UnityEngine.UI.LayoutElement>();
        sim.controlsBaseHeight = 24 + 88 + 24;
        sim.sliderRowHeight = 116 + 6;

        RectTransform header = NewRect(ctrlCard.transform, "Header");
        Layout(header.gameObject, prefH: 88);
        var hrow = header.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        hrow.spacing = 14; hrow.childAlignment = TextAnchor.MiddleLeft;
        hrow.childControlWidth = true; hrow.childControlHeight = true;
        hrow.childForceExpandWidth = false; hrow.childForceExpandHeight = false;
        TMP_Text heading = Text(header, "Title", "Thông số", bold, 36, UITheme.Ink, TextAlignmentOptions.MidlineLeft);
        Layout(heading.gameObject, flexW: 1);
        sim.speedButton = PillButton(header, "SpeedButton", "Tốc độ ×1", null, UITheme.SurfaceSoft, UITheme.Ink, 80, 28, out _, out sim.speedLabel);
        Layout(sim.speedButton.transform.parent.gameObject, prefW: 220, prefH: 80);
        sim.resetButton = SquareButton(header, "ResetButton", Icon("Reset"), UITheme.SurfaceSoft, 80, out UImage resetIcon);
        resetIcon.rectTransform.sizeDelta = new Vector2(44, 44);
        sim.playButton = SquareButton(header, "PlayButton", Icon("Control_Pause"), UITheme.Accent, 80, out sim.playIcon);
        sim.playIcon.color = Color.white;
        sim.playIcon.rectTransform.sizeDelta = new Vector2(40, 40);

        // Labels, ranges and units are set per simulation kind at runtime.
        sim.sliders = new UnityEngine.UI.Slider[4];
        sim.sliderLabels = new TMP_Text[4];
        sim.sliderValues = new TMP_Text[4];
        for (int i = 0; i < 4; i++)
            sim.sliders[i] = ParamSlider(ctrlCard.transform, "Param" + i, "", out sim.sliderLabels[i], out sim.sliderValues[i]);
    }

    /// <summary>Layout height that can shrink to min on short screens (unlike Layout, which pins min = preferred).</summary>
    private static void Shrinkable(GameObject go, float min, float preferred, float flexible)
    {
        var le = go.GetComponent<UnityEngine.UI.LayoutElement>();
        if (le == null) le = go.AddComponent<UnityEngine.UI.LayoutElement>();
        le.minHeight = min; le.preferredHeight = preferred; le.flexibleHeight = flexible;
    }

    private static T Sim2DDrawing<T>(RectTransform parent, string name, params (string text, Color color)[] labels) where T : Sim2DGraphic
    {
        RectTransform rt = NewRect(parent, name);
        Stretch(rt);
        T graphic = rt.gameObject.AddComponent<T>();
        graphic.raycastTarget = false;
        graphic.labels = labels.Select(l => Sim2DLabel(rt, l.text, l.color)).ToArray();
        return graphic;
    }

    private static RectTransform Sim2DLabel(RectTransform parent, string text, Color color)
    {
        TMP_Text t = Text(parent, "Label " + text, text, bold, 30, color, TextAlignmentOptions.Center);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);   // same frame as the graphic's rect
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(80, 44);
        return rt;
    }

    /// <summary>Label + value header and a styled slider underneath.</summary>
    private static UnityEngine.UI.Slider ParamSlider(Transform parent, string name, string label, out TMP_Text labelText, out TMP_Text valueText)
    {
        RectTransform block = NewRect(parent, name);
        Layout(block.gameObject, prefH: 116);
        var v = block.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        v.spacing = 4;
        v.childControlWidth = true; v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;

        RectTransform head = NewRect(block, "Header");
        Layout(head.gameObject, prefH: 44);
        var h = head.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = true;
        TMP_Text l = Text(head, "Label", label, regular, 30, UITheme.Ink, TextAlignmentOptions.MidlineLeft);
        Layout(l.gameObject, flexW: 1);
        labelText = l;
        valueText = Text(head, "Value", "", bold, 32, UITheme.Accent, TextAlignmentOptions.MidlineRight);
        valueText.textWrappingMode = TextWrappingModes.NoWrap;

        RectTransform sRt = NewRect(block, "Slider");
        Layout(sRt.gameObject, prefH: 64);
        var slider = sRt.gameObject.AddComponent<UnityEngine.UI.Slider>();
        const float inset = 30f;

        RectTransform track = NewRect(sRt, "Track");
        track.anchorMin = new Vector2(0, 0.5f); track.anchorMax = new Vector2(1, 0.5f);
        track.offsetMin = new Vector2(inset, -8); track.offsetMax = new Vector2(-inset, 8);
        UImage trackImg = track.gameObject.AddComponent<UImage>();
        Rounded(trackImg, round, UITheme.Hex("D6DDEA"), 8);
        trackImg.raycastTarget = true;

        RectTransform fillArea = NewRect(sRt, "Fill Area");
        fillArea.anchorMin = new Vector2(0, 0.5f); fillArea.anchorMax = new Vector2(1, 0.5f);
        fillArea.offsetMin = new Vector2(inset, -8); fillArea.offsetMax = new Vector2(-inset, 8);
        RectTransform fill = NewRect(fillArea, "Fill");
        fill.offsetMin = Vector2.zero; fill.offsetMax = Vector2.zero;
        UImage fillImg = fill.gameObject.AddComponent<UImage>();
        Rounded(fillImg, round, UITheme.Accent, 8);

        RectTransform handleArea = NewRect(sRt, "Handle Slide Area");
        Stretch(handleArea);
        handleArea.offsetMin = new Vector2(inset, 0); handleArea.offsetMax = new Vector2(-inset, 0);
        RectTransform handle = NewRect(handleArea, "Handle");
        handle.sizeDelta = new Vector2(56, 0);
        UImage handleShadow = Img(handle, "Shadow", shadow, UITheme.Shadow);
        handleShadow.type = UImage.Type.Sliced; handleShadow.preserveAspect = false;
        Stretch(handleShadow.rectTransform);
        handleShadow.rectTransform.offsetMin = new Vector2(-30, -36); handleShadow.rectTransform.offsetMax = new Vector2(30, 24);
        UImage knob = Img(handle, "Knob", round, Color.white, 28);
        Stretch(knob.rectTransform, 0, 4);
        knob.raycastTarget = true;
        UImage dot = Img(handle, "Dot", round, UITheme.Accent, 9);
        Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18, 18));

        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = knob;
        slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
        slider.transition = UnityEngine.UI.Selectable.Transition.None;
        slider.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
        return slider;
    }

    private static UButton Tab(Transform parent, string name, string label, out UImage bg, out TMP_Text labelText)
    {
        RectTransform rt = NewRect(parent, name);
        bg = rt.gameObject.AddComponent<UImage>();
        Rounded(bg, round, Color.white, 42);
        bg.raycastTarget = true;
        var button = rt.gameObject.AddComponent<UButton>();
        button.targetGraphic = bg;
        button.transition = UnityEngine.UI.Selectable.Transition.None;
        button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
        labelText = Text(rt, "Label", label, bold, 30, UITheme.Ink, TextAlignmentOptions.Center);
        labelText.textWrappingMode = TextWrappingModes.NoWrap;
        Stretch(labelText.rectTransform);
        return button;
    }

    // ================================================================== helpers

    private static void DeleteRoots(Scene scene, StringBuilder log, params string[] names)
    {
        foreach (GameObject go in scene.GetRootGameObjects().Where(g => names.Contains(g.name)).ToArray())
        {
            log.AppendLine($"Removed old '{go.name}'");
            Object.DestroyImmediate(go);
        }
    }

    private static void EnsureEventSystem(Scene scene)
    {
        var es = scene.GetRootGameObjects()
            .Select(g => g.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true))
            .FirstOrDefault(e => e != null);
        if (es == null)
        {
            var go = new GameObject("EventSystem");
            es = go.AddComponent<UnityEngine.EventSystems.EventSystem>();
        }
        var legacy = es.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        if (legacy != null) Object.DestroyImmediate(legacy);
        if (es.GetComponent<InputSystemUIInputModule>() == null) es.gameObject.AddComponent<InputSystemUIInputModule>();
    }

    private static GameObject NewCanvas(string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(UITheme.ReferenceWidth, UITheme.ReferenceHeight);
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 100;
        go.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        return go;
    }

    private static RectTransform NewRect(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    private static void Stretch(RectTransform rt, float padX = 0, float padY = 0)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(padX, padY); rt.offsetMax = new Vector2(-padX, -padY);
    }

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    private static UImage Img(Transform parent, string name, Sprite sprite, Color color, float radius = 0)
    {
        RectTransform rt = NewRect(parent, name);
        var img = rt.gameObject.AddComponent<UImage>();
        img.raycastTarget = false;
        if (radius > 0) Rounded(img, sprite, color, radius);
        else { img.sprite = sprite; img.color = color; img.preserveAspect = sprite != null && sprite != gradient; }
        return img;
    }

    private static void Rounded(UImage img, Sprite sprite, Color color, float radius)
    {
        img.sprite = sprite;
        img.type = UImage.Type.Sliced;
        img.pixelsPerUnitMultiplier = 64f / radius;
        img.color = color;
    }

    /// <summary>Rounded surface with a soft drop shadow behind it, stretched over its parent.</summary>
    private static UImage Elevated(Transform parent, string name, Color color, float radius)
    {
        UImage sh = Img(parent, "Shadow", shadow, UITheme.Shadow);
        sh.type = UImage.Type.Sliced;
        sh.pixelsPerUnitMultiplier = 1f;
        sh.preserveAspect = false;
        Stretch(sh.rectTransform);
        sh.rectTransform.offsetMin = new Vector2(-44, -54);
        sh.rectTransform.offsetMax = new Vector2(44, 34);
        sh.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true;

        UImage body = Img(parent, name, round, color, radius);
        Stretch(body.rectTransform);
        return body;
    }

    private static TMP_Text Text(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
    {
        RectTransform rt = NewRect(parent, name);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.text = text;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    private static void Layout(GameObject go, float prefW = -1, float prefH = -1, float flexW = -1, float flexH = -1)
    {
        var le = go.GetComponent<UnityEngine.UI.LayoutElement>();
        if (le == null) le = go.AddComponent<UnityEngine.UI.LayoutElement>();
        le.preferredWidth = prefW; le.preferredHeight = prefH;
        le.flexibleWidth = flexW; le.flexibleHeight = flexH;
        if (prefW > 0) le.minWidth = prefW;
        if (prefH > 0) le.minHeight = prefH;
    }

    private static void Spacer(Transform parent, float weight)
    {
        RectTransform rt = NewRect(parent, "Spacer");
        Layout(rt.gameObject, flexH: weight);
    }

    private static void Gap(Transform parent, float height)
    {
        RectTransform rt = NewRect(parent, "Gap");
        Layout(rt.gameObject, prefH: height);
    }

    private static RectTransform Pill(Transform parent, string name, Color color, float radius, RectOffset padding)
    {
        RectTransform rt = NewRect(parent, name);
        UImage bg = rt.gameObject.AddComponent<UImage>();
        Rounded(bg, round, color, radius);
        bg.raycastTarget = false;
        var row = rt.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        row.padding = padding;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = true; row.childControlHeight = true;
        row.childForceExpandWidth = false; row.childForceExpandHeight = false;
        return rt;
    }

    private static void Corner(RectTransform frame, string name, Vector2 anchor, Vector3 scale)
    {
        UImage img = Img(frame, name, scanCorner, Color.white);
        img.preserveAspect = false;
        img.rectTransform.anchorMin = img.rectTransform.anchorMax = anchor;
        img.rectTransform.pivot = new Vector2(0, 1);
        img.rectTransform.sizeDelta = new Vector2(150, 150);
        img.rectTransform.anchoredPosition = Vector2.zero;
        img.rectTransform.localScale = scale;
    }

    /// <summary>Circular white button with a dark glyph, anchored to one side of its parent.</summary>
    private static UButton IconButton(Transform parent, string name, Sprite icon, Vector2 anchor, out UImage iconImage)
    {
        RectTransform wrap = NewRect(parent, name);
        wrap.anchorMin = wrap.anchorMax = anchor;
        wrap.pivot = anchor;
        wrap.sizeDelta = new Vector2(UITheme.IconButtonSize, UITheme.IconButtonSize);
        wrap.anchoredPosition = Vector2.zero;

        UImage body = Elevated(wrap, "Body", UITheme.Surface, UITheme.IconButtonSize / 2f);
        body.raycastTarget = true;
        var button = body.gameObject.AddComponent<UButton>();
        button.targetGraphic = body;
        SetTint(button);
        body.gameObject.AddComponent<PressFeedback>();

        iconImage = Img(body.transform, "Icon", icon, UITheme.Ink);
        Place(iconImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60, 60));
        return button;
    }

    private static UButton PrimaryButton(Transform parent, string name, string label, Sprite icon, float height, float fontSize,
        out UImage iconImage, out TMP_Text labelText)
    {
        return PillButton(parent, name, label, icon, UITheme.Accent, Color.white, height, fontSize, out iconImage, out labelText);
    }

    /// <summary>Pill-shaped button: optional icon + label centred. Returns the Button; its parent is the layout wrapper.</summary>
    private static UButton PillButton(Transform parent, string name, string label, Sprite icon, Color bg, Color fg,
        float height, float fontSize, out UImage iconImage, out TMP_Text labelText)
    {
        RectTransform wrap = NewRect(parent, name);
        RectTransform bodyRt = NewRect(wrap, "Body");
        Stretch(bodyRt);
        UImage body = bodyRt.gameObject.AddComponent<UImage>();
        Rounded(body, round, bg, height / 2f);
        body.raycastTarget = true;
        var button = body.gameObject.AddComponent<UButton>();
        button.targetGraphic = body;
        SetTint(button);
        body.gameObject.AddComponent<PressFeedback>();

        var row = body.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        row.padding = new RectOffset(32, 32, 0, 0); row.spacing = 18;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = true; row.childControlHeight = true;
        row.childForceExpandWidth = false; row.childForceExpandHeight = false;

        iconImage = null;
        if (icon != null)
        {
            iconImage = Img(body.transform, "Icon", icon, fg);
            Layout(iconImage.gameObject, prefW: fontSize * 1.25f, prefH: fontSize * 1.25f);
        }
        labelText = Text(body.transform, "Label", label, bold, fontSize, fg, TextAlignmentOptions.Center);
        labelText.textWrappingMode = TextWrappingModes.NoWrap;
        return button;
    }

    private static void SetTint(UButton button)
    {
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
        colors.disabledColor = new Color(1f, 1f, 1f, 0.5f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
    }
}
