using System.Collections;
using NUnit.Framework;
using Unity.AppUI.UI;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Unity.AppUI.Tests.UI
{
    /// <summary>
    /// On a world-space panel, <see cref="Draggable"/> measures its threshold in the space of the target's
    /// ancestor directly under the panel's visual tree. These tests hold what that relies on: that ancestor is
    /// the UI Document's root, it maps the pointer's world units to panel pixels, and a drag starts after 4 of
    /// those pixels.
    /// </summary>
    [TestFixture]
    [TestOf(typeof(Draggable))]
    class DraggableWorldSpacePanelTests
    {
        const float k_DefaultPixelsPerUnit = 100f;

        PanelSettings m_Settings;

        Camera m_Camera;

        UIDocument m_Document;

        static float PixelsPerPositionUnit(VisualElement element) =>
            (element.WorldToLocal(new Vector2(1f, 0f)) - element.WorldToLocal(Vector2.zero)).magnitude;

        [SetUp]
        public void SetUp()
        {
            m_Settings = ScriptableObject.CreateInstance<PanelSettings>();
            m_Settings.renderMode = PanelRenderMode.WorldSpace;
            m_Camera = new GameObject("DraggableWorldSpacePanelTests-Camera").AddComponent<Camera>();
            m_Document = new GameObject("DraggableWorldSpacePanelTests-Document").AddComponent<UIDocument>();
            m_Document.panelSettings = m_Settings;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(m_Document.gameObject);
            Object.Destroy(m_Camera.gameObject);
            Object.Destroy(m_Settings);
        }

        /// <summary>
        /// The document applies its world-space transform on update.
        /// </summary>
        static IEnumerator WaitForTheDocumentTransform()
        {
            for (var i = 0; i < 5; i++)
                yield return null;
        }

        [UnityTest]
        public IEnumerator WorldSpacePanel_DocumentRoot_ShouldMapPositionUnitsToPanelPixels()
        {
            var child = new VisualElement { style = { width = 200, height = 100 } };
            var zoomed = new VisualElement { style = { width = 100, height = 100, scale = new Scale(new Vector2(4f, 4f)) } };
            var zoomedChild = new VisualElement { style = { width = 50, height = 50 } };
            zoomed.Add(zoomedChild);
            m_Document.rootVisualElement.Add(child);
            m_Document.rootVisualElement.Add(zoomed);

            yield return WaitForTheDocumentTransform();

            var tree = zoomedChild.panel.visualTree;
            VisualElement root = zoomedChild;
            while (root.hierarchy.parent != null && root.hierarchy.parent != tree)
                root = root.hierarchy.parent;

            Assert.AreSame(m_Document.rootVisualElement, root,
                "The ancestor directly under the panel's visual tree should be the document's root.");
            Assert.AreEqual(1f, PixelsPerPositionUnit(tree), 0.01f,
                "The panel's visual tree should carry no scale: a position is in world units there.");
            Assert.AreEqual(k_DefaultPixelsPerUnit, PixelsPerPositionUnit(root), 0.5f,
                "The document's root should map one position unit to the panel's pixels per unit.");
            Assert.AreEqual(k_DefaultPixelsPerUnit / 4f, PixelsPerPositionUnit(zoomedChild), 0.5f,
                "A scaled subtree's own pixels differ from panel pixels, so the threshold is not measured there.");
        }

        // The pointer's position is in world units here, about 100 panel pixels each, so none of these moves
        // comes anywhere near 4 position units: measured from the position, no drag would start.
        [UnityTest]
        public IEnumerator WorldSpacePanel_DragThreshold_ShouldBeMeasuredInPanelPixels()
        {
            var drags = 0;
            var handle = new VisualElement { style = { width = 200, height = 100 } };
            var draggable = new Draggable(null, _ => drags++, null);
            handle.AddManipulator(draggable);
            m_Document.rootVisualElement.Add(handle);

            yield return WaitForTheDocumentTransform();

            var pixelsPerPositionUnit = PixelsPerPositionUnit(m_Document.rootVisualElement);
            Assert.AreEqual(k_DefaultPixelsPerUnit, pixelsPerPositionUnit, 0.5f,
                "The document's root should map one position unit to the panel's pixels per unit.");

            foreach (var (panelPixels, expectDrag) in new[] { (2f, false), (3.5f, false), (4.5f, true), (15f, true) })
            {
                drags = 0;
                var from = handle.worldBound.center;
                var to = from + new Vector2(panelPixels / pixelsPerPositionUnit, 0f);

                // A world-space panel picks with the pointer's ray, which a hand-made event doesn't carry, so
                // the handle takes the pointer capture to receive the press.
                handle.CapturePointer(PointerId.mousePointerId);
                try
                {
                    SendPointerEvent<PointerDownEvent>(handle, EventType.MouseDown, from);
                    Assert.IsTrue(draggable.isDown, "The press should reach the handle.");
                    SendPointerEvent<PointerMoveEvent>(handle, EventType.MouseDrag, to);
                }
                finally
                {
                    // Whatever the outcome, the next test starts with the button up and the pointer free.
                    SendPointerEvent<PointerUpEvent>(handle, EventType.MouseUp, to);
                    handle.ReleasePointer(PointerId.mousePointerId);
                }

                Assert.AreEqual(expectDrag, drags > 0,
                    $"On a world-space panel, a {panelPixels}-panel-pixel move should {(expectDrag ? "" : "not ")}start a drag.");
            }
        }

        /// <summary>
        /// Sends a mouse pointer event at <paramref name="position"/>, which is in the panel's position units.
        /// </summary>
        static void SendPointerEvent<T>(VisualElement element, EventType type, Vector2 position)
            where T : PointerEventBase<T>, new()
        {
            using var evt = PointerEventBase<T>.GetPooled(new Event { type = type, mousePosition = position, button = 0 });
            element.SendEvent(evt);
        }
    }
}
