using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Unity.AppUI.Core;
using Unity.AppUI.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Unity.AppUI.Tests.UI
{
    /// <summary>
    /// Captures every icon in the library as a handful of grid "contact sheets".
    /// </summary>
    /// <remarks>
    /// <para>
    /// Icons ship as SVG imported to <c>VectorImage</c> rather than as prebaked PNGs, so Unity
    /// tessellates them at runtime. Antialiasing therefore differs from the source SVG, which is
    /// expected and harmless. What is not harmless is the other failure mode: the importer and
    /// tessellator can drop a subpath, invert a fill, or blank an icon outright on complex
    /// geometry, silently. This fixture is what makes that visible.
    /// </para>
    /// <para>
    /// One capture per icon would mean thousands of tests and thousands of PNGs, so icons are laid
    /// out in a fixed grid instead — around 300 per sheet, ten sheets per theme. Per-icon
    /// diagnostics survive because the layout is deterministic: a cell index is an icon name.
    /// </para>
    /// <para>
    /// The layout is <b>not</b> computed here. It is read from <c>icon-sheets.json</c>, generated
    /// by <c>scripts/gen-icon-sheets.mjs</c>, because the oracle rasterizer
    /// (<c>build-contact-sheets.mjs</c>) has to place the same icon in the same cell. If the two
    /// sides ever disagreed, every diff would be noise.
    /// </para>
    /// <para>
    /// Captures land alongside the component snapshots via <see cref="Utils.SnapshotOutputPath"/>,
    /// so the existing <c>snapshots</c> artifact carries them with no CI change, and the external
    /// VRT tool compares them against previously approved sheets. The separate comparison against
    /// the source-SVG oracle happens in its own Yamato job.
    /// </para>
    /// </remarks>
    [TestFixture]
    [TestOf(typeof(Icon))]
    class IconContactSheetTests
    {
        /// <summary>
        /// Sheets render white-on-black in both themes, rather than on the theme's own surface
        /// colour.
        /// </summary>
        /// <remarks>
        /// The oracle has to reproduce the background exactly or every pixel of it reads as a
        /// diff. A fixed background also keeps the dark and light sheets comparable to each other:
        /// the only thing that then varies between them is which artwork an icon resolves to.
        /// </remarks>
        static readonly Color k_Background = Color.black;

        /// <summary>Carries the pinned tint from <c>IconSheetCatalogue.uss</c>.</summary>
        const string k_CellUssClassName = "appui-icon-sheet-cell";

        /// <summary>Where the cells that resolved no image are listed, next to the captures.</summary>
        const string k_DiagnosticsFileName = "IconSheet.diagnostics.txt";

        // Image reads its artwork from this custom property, as one of three asset types.
        static readonly CustomStyleProperty<VectorImage> k_VectorImageProperty =
            new CustomStyleProperty<VectorImage>("--unity-image");

        static readonly CustomStyleProperty<Texture2D> k_TextureProperty =
            new CustomStyleProperty<Texture2D>("--unity-image");

        static readonly CustomStyleProperty<Sprite> k_SpriteProperty =
            new CustomStyleProperty<Sprite>("--unity-image");

        // The same property read as text. This lookup succeeds whenever the element carries the
        // property at all, while the typed ones above also fail when the property is there but
        // its asset is missing. Reading both tells those two cases apart.
        static readonly CustomStyleProperty<string> k_RawProperty =
            new CustomStyleProperty<string>("--unity-image");

        // VectorImage keeps its tessellated geometry internal. Read best-effort: a null here
        // only means the vertex count is reported as unknown.
        static readonly FieldInfo k_VectorImageVertices = typeof(VectorImage).GetField(
            "vertices", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        readonly List<string> m_Diagnostics = new List<string>();

        UIDocument m_TestUI;

        PanelSettings m_PanelSettings;

        StyleSheet m_Catalogue;

        SheetManifest m_Manifest;

        bool m_SetupDone;

        /// <summary>
        /// Panel settings pinned to one panel point per screen pixel.
        /// </summary>
        /// <remarks>
        /// The shared <see cref="Utils.panelSettingsInstance"/> uses
        /// <see cref="PanelScaleMode.ConstantPhysicalSize"/>, which scales the panel by
        /// <c>Screen.dpi / referenceDpi</c>. A headless CI agent reports no usable DPI and falls
        /// back to 1.0, which is the 1:1 the oracle rasterizer assumes; a Retina workstation
        /// reports roughly twice that and lays the grid out at 2x, so half the columns fall off
        /// the capture and every cell holds a different icon than the oracle's. The sheets stay
        /// the right size either way, so nothing fails -- the comparison just reports several
        /// hundred icons broken. The grid is a pixel contract with the oracle, so pin the scale
        /// here rather than inherit the agent's display.
        /// </remarks>
        static PanelSettings CreatePinnedPanelSettings()
        {
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Utils.appUiThemeStyleSheet;
            settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            settings.scale = 1f;
            return settings;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (!m_SetupDone)
            {
                var scene = SceneManager.CreateScene("IconContactSheetScene-" + Random.Range(1, 1000000));
                while (!SceneManager.SetActiveScene(scene))
                {
                    yield return null;
                }

                m_TestUI = Utils.ConstructTestUI();
                m_PanelSettings = CreatePinnedPanelSettings();
                m_TestUI.panelSettings = m_PanelSettings;
                Screen.SetResolution(1200, 600, FullScreenMode.Windowed);
                TimeUtils.timeOverride = 1f;
            }

            m_TestUI.rootVisualElement.Clear();
            m_SetupDone = true;
        }

        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            TimeUtils.timeOverride = null;
            if (m_TestUI)
                Object.Destroy(m_TestUI.gameObject);

            if (m_PanelSettings)
                Object.Destroy(m_PanelSettings);

            m_PanelSettings = null;
            m_TestUI = null;
            m_SetupDone = false;
#pragma warning disable CS0618
            SceneManager.UnloadScene(SceneManager.GetActiveScene());
#pragma warning restore CS0618
        }

        [UnityTest]
        public IEnumerator CreateSnapshot()
        {
            // Same gate the component harness uses: playmode-in-editor never writes a PNG, because
            // ScreenCapture grabs the framebuffer and there isn't a meaningful one.
            var capture = !Application.isEditor && !string.IsNullOrEmpty(Utils.snapshotsOutputDir);

            // Bail before touching the assets, not after. They live in the dev projects' Resources
            // (DevProject6 and DevProject7), so they exist only where a capture can actually happen:
            // the Yamato jobs that build a StandaloneOSX player from those projects. Every other run reaching this fixture is
            // playmode-in-editor -- including the throwaway project `upm-pvp create-test-project`
            // builds from the package alone, which has no such Resources and would otherwise fail
            // here rather than skip. Loading late also spares those runs from laying out twenty
            // grids of three hundred icons only to write nothing.
            if (!capture)
            {
                Assert.Ignore(
                    "Icon contact sheets are captured only in a player run with SNAPSHOTS_OUTPUT_DIR set.");
                yield break;
            }

            var manifestAsset = Resources.Load<TextAsset>("IconSheets/icon-sheets");
            Assert.IsNotNull(manifestAsset,
                "icon-sheets.json is missing from the test project's Resources. Run 'pnpm symbols:sync'.");
            m_Manifest = JsonUtility.FromJson<SheetManifest>(manifestAsset.text);

            // Icon.uss imports "Icons - Minimal.uss", which declares a couple of hundred icons.
            // Icon resolves artwork purely through USS custom properties, so without the full
            // catalogue every icon outside that subset renders as nothing and the sheets come out
            // blank.
            //
            // Both assets live in the test project's Resources, not the package's: a package-side
            // Resources directory fails PVP-38-2, and would ship every icon it references into
            // consumer builds. Same mechanism, and the same single-job blast radius, as the
            // Themes/App UI.tss the harness already loads this way.
            m_Catalogue = Resources.Load<StyleSheet>("IconSheets/IconSheetCatalogue");
            Assert.IsNotNull(m_Catalogue,
                "IconSheetCatalogue.uss is missing from the test project's Resources.");

            m_Diagnostics.Clear();

            foreach (var theme in Utils.themes)
            {
                foreach (var sheet in m_Manifest.sheets)
                {
                    yield return CaptureSheet(sheet, theme);
                }
            }

            WriteDiagnostics();
        }

        /// <summary>
        /// Records every cell whose icon has nothing to draw, and why.
        /// </summary>
        /// <remarks>
        /// A blank cell in a capture says an icon is missing, not where it went missing. An icon
        /// reaches the screen in three steps, and each can fail on its own: the icon's USS rule sets
        /// <c>--unity-image</c> from a <c>var()</c>, <see cref="Image"/> copies that value onto
        /// itself, and the imported <see cref="VectorImage"/> carries the geometry. This reads all
        /// three after styles have resolved, so a blank cell can be told apart as a property that
        /// never reached the element (its rule did not match, or its <c>var()</c> did not resolve),
        /// a property that points at a missing asset, or an asset that imported empty.
        /// It reports and never fails: the oracle comparison decides whether the run passes.
        /// </remarks>
        void CollectDiagnostics(Sheet sheet, string theme, Icon[] icons)
        {
            for (var cell = 0; cell < icons.Length; cell++)
            {
                var icon = icons[cell];

                var customStyle = icon.customStyle;
                var styleVector = customStyle.TryGetValue(k_VectorImageProperty, out var vectorFromStyle) && vectorFromStyle != null;
                var styleTexture = customStyle.TryGetValue(k_TextureProperty, out var textureFromStyle) && textureFromStyle != null;
                var styleSprite = customStyle.TryGetValue(k_SpriteProperty, out var spriteFromStyle) && spriteFromStyle != null;
                var resolved = styleVector || styleTexture || styleSprite;
                var declared = customStyle.TryGetValue(k_RawProperty, out var rawValue);

                var showsVector = icon.vectorImage != null;
                var showsTexture = icon.image != null;
                var showsSprite = icon.sprite != null;
                var shown = showsVector || showsTexture || showsSprite;
                var vertexCount = VertexCount(icon.vectorImage);

                if (resolved && shown && vertexCount != 0)
                    continue;

                var styleSource = styleVector ? "VectorImage" : styleTexture ? "Texture2D" : styleSprite ? "Sprite" : "nothing";
                var declaration = declared ? $"is on the element as '{rawValue}'" : "is not on the element";
                var shownSource = showsVector ? "VectorImage" : showsTexture ? "Texture" : showsSprite ? "Sprite" : "nothing";
                var vertices = vertexCount < 0 ? "unknown" : vertexCount.ToString();
                var line =
                    $"{sheet.icons[cell]} ({theme}, sheet {sheet.index} cell {cell}): " +
                    $"--unity-image {declaration} and resolved to {styleSource}, element shows {shownSource}, " +
                    $"VectorImage vertices {vertices}";

                // The property never reached the element, so say which half failed: the rule
                // (its class is missing) or the variable the rule reads.
                if (!declared)
                {
                    var ruleClass = $"{Icon.ussClassName}--{sheet.icons[cell]}--regular";
                    var variable = $"--appui-icon-{sheet.icons[cell]}-regular";
                    line += $"; class {ruleClass} {(icon.ClassListContains(ruleClass) ? "is" : "is not")} on the element" +
                        $"; variable {variable}: {DescribeVariable(icon, variable)}";
                }

                m_Diagnostics.Add(line);
            }
        }

        /// <summary>
        /// Says whether the element's variable context holds a variable, and whether a lookup finds it.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The two can disagree. The context keeps its variables in a list and, on recent editors,
        /// answers lookups from an index built over that list. A variable that is in the list but
        /// that the lookup misses points at the index; one that is not in the list was dropped
        /// before any lookup ran.
        /// </para>
        /// <para>
        /// Everything read here is internal to UI Toolkit, so it goes through reflection and any
        /// part that is missing on the running editor reads as "unreadable". The lookup is the
        /// engine's own and can build the index as a side effect, which is why the index state is
        /// read first.
        /// </para>
        /// </remarks>
        static string DescribeVariable(VisualElement element, string variableName)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            try
            {
                var context = typeof(VisualElement).GetField("variableContext", flags)?.GetValue(element);
                if (context == null)
                    return "variable context unreadable";

                object property = new CustomStyleProperty<VectorImage>(variableName);
                var nameIdProperty = property.GetType().GetProperty("nameId", flags);
                if (nameIdProperty == null)
                    return "name id unreadable";

                var nameId = (int)nameIdProperty.GetValue(property);
                var contextType = context.GetType();
                var indexed = contextType.GetProperty("isIndexed", flags)?.GetValue(context);
                var indexState = indexed is bool isIndexed ? (isIndexed ? "built" : "not built") : "unreadable";

                var listState = "unreadable";
                if (contextType.GetProperty("variables", flags)?.GetValue(context) is IList variables)
                {
                    FieldInfo nameIdField = null;
                    var matches = 0;
                    var lastIndex = -1;
                    for (var i = 0; i < variables.Count; i++)
                    {
                        var variable = variables[i];
                        nameIdField ??= variable.GetType().GetField("nameId", flags);
                        if (nameIdField == null)
                            break;

                        if ((int)nameIdField.GetValue(variable) != nameId)
                            continue;

                        matches++;
                        lastIndex = i;
                    }

                    if (nameIdField != null)
                        listState = matches > 0
                            ? $"{matches} at index {lastIndex} of {variables.Count}"
                            : $"none among {variables.Count} ({DescribeDroppedVariable(variables, variableName, nameId)})";
                }

                var lookupState = "unreadable";
                foreach (var method in contextType.GetMethods(flags))
                {
                    if (method.Name != "TryFindVariable")
                        continue;

                    var parameters = method.GetParameters();
                    if (parameters.Length != 2 || parameters[0].ParameterType != typeof(int))
                        continue;

                    var found = (bool)method.Invoke(context, new object[] { nameId, null });
                    lookupState = found ? "finds it" : "misses it";
                    break;
                }

                return $"name id {nameId}, entries in the context list {listState}, lookup {lookupState}, index {indexState}";
            }
            catch (Exception e)
            {
                return $"unreadable ({e.GetType().Name})";
            }
        }

        /// <summary>
        /// Looks for the reason a declared variable is absent from a variable context.
        /// </summary>
        /// <remarks>
        /// The context refuses duplicates, and it recognizes one by a 32-bit hash of the variable's
        /// name id, sheet, value handles and tier, without comparing the names. Two different
        /// variables with the same hash therefore cannot both stay in the list. This finds the
        /// variable's declaration in the sheets the context reads, recomputes that hash the way
        /// <c>StyleVariable</c> does, and names whichever variable in the list already holds it.
        /// The formula is copied from the engine, so if the engine changes it this reports no
        /// holder rather than a wrong one.
        /// </remarks>
        static string DescribeDroppedVariable(IList variables, string variableName, int nameId)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            if (variables.Count == 0)
                return "the context is empty";

            var variableType = variables[0].GetType();
            var nameIdField = variableType.GetField("nameId", flags);
            var hashField = variableType.GetField("hash", flags);
            var sheetField = variableType.GetField("sheet", flags);
            var handlesField = variableType.GetField("handles", flags);
            var tierField = variableType.GetField("tier", flags);
            if (nameIdField == null || hashField == null || sheetField == null || handlesField == null || tierField == null)
                return "variable fields unreadable";

            var sheets = new List<StyleSheet>();
            var tiers = new List<int>();
            foreach (var variable in variables)
            {
                var sheet = sheetField.GetValue(variable) as StyleSheet;
                if (sheet != null && !sheets.Contains(sheet))
                    sheets.Add(sheet);

                var tier = Convert.ToInt32(tierField.GetValue(variable));
                if (!tiers.Contains(tier))
                    tiers.Add(tier);
            }

            foreach (var sheet in sheets)
            {
                var values = FindProperty(sheet, variableName, null, out _);
                if (values == null)
                    continue;

                foreach (var tier in tiers)
                {
                    int hash;
                    unchecked
                    {
                        hash = nameId;
                        hash = (hash * 397) ^ sheet.GetHashCode();
                        hash = (hash * 397) ^ values.GetHashCode();
                        hash = (hash * 397) ^ tier;
                    }

                    foreach (var variable in variables)
                    {
                        if ((int)hashField.GetValue(variable) != hash)
                            continue;

                        var holderSheet = sheetField.GetValue(variable) as StyleSheet;
                        FindProperty(holderSheet, null, handlesField.GetValue(variable), out var holderName);
                        return $"declared in {sheet.name}, and its hash {hash} is already held by " +
                            $"{holderName ?? "an unnamed variable"} (name id {(int)nameIdField.GetValue(variable)}" +
                            $"{(holderSheet != null ? $", from {holderSheet.name}" : string.Empty)})";
                    }
                }

                return $"declared in {sheet.name}, and no variable in the list holds its hash";
            }

            return $"not declared in any of the {sheets.Count} sheets the list reads";
        }

        /// <summary>
        /// Finds a property in a sheet, by name or by the value handles it owns.
        /// </summary>
        /// <returns>The property's value handles, or null when the sheet has no such property.</returns>
        static object FindProperty(StyleSheet sheet, string name, object handles, out string foundName)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foundName = null;
            if (sheet == null)
                return null;

            if (!(typeof(StyleSheet).GetProperty("rules", flags)?.GetValue(sheet) is Array rules))
                return null;

            PropertyInfo propertiesProperty = null;
            PropertyInfo nameProperty = null;
            PropertyInfo valuesProperty = null;
            foreach (var rule in rules)
            {
                if (rule == null)
                    continue;

                propertiesProperty ??= rule.GetType().GetProperty("properties", flags);
                if (!(propertiesProperty?.GetValue(rule) is Array properties))
                    continue;

                foreach (var property in properties)
                {
                    if (property == null)
                        continue;

                    nameProperty ??= property.GetType().GetProperty("name", flags);
                    valuesProperty ??= property.GetType().GetProperty("values", flags);
                    if (nameProperty == null || valuesProperty == null)
                        return null;

                    var values = valuesProperty.GetValue(property);
                    var propertyName = nameProperty.GetValue(property) as string;
                    var match = handles != null ? ReferenceEquals(values, handles) : propertyName == name;
                    if (!match)
                        continue;

                    foundName = propertyName;
                    return values;
                }
            }

            return null;
        }

        /// <summary>The vertex count of a vector image, or -1 when there is none to read.</summary>
        static int VertexCount(VectorImage vectorImage)
        {
            if (vectorImage == null || k_VectorImageVertices == null)
                return -1;

            try
            {
                return k_VectorImageVertices.GetValue(vectorImage) is Array vertices ? vertices.Length : -1;
            }
            catch (Exception)
            {
                return -1;
            }
        }

        /// <summary>
        /// Writes the list next to the captures and to the player log.
        /// </summary>
        /// <remarks>
        /// The file is written even when the list is empty, so a missing file means the fixture did
        /// not run to the end rather than that every icon was fine.
        /// </remarks>
        void WriteDiagnostics()
        {
            var lines = new List<string>
            {
                $"Icon contact sheet diagnostics, Unity {Application.unityVersion}",
                m_Diagnostics.Count == 0
                    ? "Every icon resolved an image with geometry."
                    : $"{m_Diagnostics.Count} cells have nothing to draw:",
            };
            lines.AddRange(m_Diagnostics);

            File.WriteAllLines(Utils.SnapshotOutputPath(k_DiagnosticsFileName), lines);

            if (m_Diagnostics.Count > 0)
                Debug.LogWarning(string.Join("\n", lines));
        }

        IEnumerator CaptureSheet(Sheet sheet, string theme)
        {
#if !UNITY_EDITOR
            Screen.SetResolution(1200, 600, FullScreenMode.Windowed);
            m_TestUI.rootVisualElement.styleSheets.Add(Resources.Load<ThemeStyleSheet>("Themes/App UI"));
#else
            m_TestUI.rootVisualElement.styleSheets.Add(UnityEditor.AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(
                "Packages/com.unity.dt.app-ui/PackageResources/Styles/Themes/App UI.tss"));
#endif

            // Panel adds the dark/light context class itself, suffix-matched on the theme name.
            // That is what selects the `d_*` artwork for the icons that ship a distinct dark
            // drawing, so the theme loop is not merely a tint change.
            var panel = new Panel
            {
                theme = theme,
                density = "normal",
                layoutDirection = Dir.Ltr,
                lang = "en",
            };
            panel.styleSheets.Add(m_Catalogue);
            panel.style.backgroundColor = k_Background;

            m_TestUI.rootVisualElement.Clear();
            m_TestUI.rootVisualElement.style.backgroundColor = k_Background;
            m_TestUI.rootVisualElement.Add(panel);

            // No padded container here, unlike the component harness: the grid has to start at the
            // panel's origin or the cells no longer line up with the oracle's.
            var inset = (m_Manifest.cell - m_Manifest.glyph) / 2f;
            var icons = new Icon[sheet.icons.Length];
            for (var i = 0; i < sheet.icons.Length; i++)
            {
                var icon = new Icon
                {
                    iconName = sheet.icons[i],
                    variant = IconVariant.Regular,
                };
                icons[i] = icon;
                // Pins the tint to white, through IconSheetCatalogue.uss. It has to go through USS
                // rather than assigning Image.tintColor here: Image re-reads the tint from the
                // --unity-image-tint-color custom property on every custom-style resolution, so a
                // value set in C# is clobbered as soon as styles resolve.
                icon.AddToClassList(k_CellUssClassName);
                icon.style.position = Position.Absolute;
                icon.style.left = i % m_Manifest.cols * m_Manifest.cell + inset;
                icon.style.top = i / m_Manifest.cols * m_Manifest.cell + inset;
                icon.style.width = m_Manifest.glyph;
                icon.style.height = m_Manifest.glyph;
                panel.Add(icon);
            }

            yield return null;
            const int waitFrames = 3;
            for (var i = 0; i < waitFrames; i++)
            {
                yield return null;
            }

            CollectDiagnostics(sheet, theme, icons);

            yield return new WaitForEndOfFrame();
            var outputFilePath = Utils.SnapshotOutputPath($"IconSheet.{sheet.index:D2}.{theme}.png");
            ScreenCapture.CaptureScreenshot(outputFilePath);
            yield return null;
            yield return new WaitUntilOrTimeOut(
                () => Utils.FileAvailable(outputFilePath),
                false,
                TimeSpan.FromSeconds(10));
            Assert.IsTrue(Utils.FileAvailable(outputFilePath), $"No capture written for {outputFilePath}");
        }

        /// <summary>The layout contract shared with the oracle rasterizer.</summary>
        [Serializable]
        class SheetManifest
        {
#pragma warning disable CS0649
            public int cell;
            public int glyph;
            public int cols;
            public int rows;
            public Sheet[] sheets;
#pragma warning restore CS0649
        }

        [Serializable]
        class Sheet
        {
#pragma warning disable CS0649
            public int index;
            public string[] icons;
#pragma warning restore CS0649
        }
    }
}
