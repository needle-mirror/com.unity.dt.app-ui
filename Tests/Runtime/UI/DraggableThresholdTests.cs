using System.Collections;
using NUnit.Framework;
using Unity.AppUI.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Unity.AppUI.Tests.UI
{
    /// <summary>
    /// Tests for the units of <see cref="Draggable.threshold"/>: panel pixels, whatever scale the UI Document's
    /// root or the target carries, on a screen-space panel and on a world-space one.
    /// </summary>
    [TestFixture]
    [TestOf(typeof(Draggable))]
    [PrebuildSetup(typeof(ThemeResourceSetup))]
    [PostBuildCleanup(typeof(ThemeResourceSetup))]
    class DraggableThresholdTests
    {
        UIDocument m_TestUI;

        VisualElement m_Target;

        int m_Drags;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (!m_TestUI)
            {
                var scene = SceneManager.CreateScene("DraggableThresholdTestScene-" + Random.Range(1, 1000000));
                while (!SceneManager.SetActiveScene(scene))
                {
                    yield return null;
                }
                m_TestUI = Utils.ConstructTestUI();
                Screen.SetResolution(1200, 600, FullScreenMode.Windowed);
            }

            var root = m_TestUI.rootVisualElement;
            root.Clear();
            root.style.scale = StyleKeyword.Null;

            m_Drags = 0;
            m_Target = new VisualElement { style = { width = 200, height = 100 } };
            m_Target.AddManipulator(new Draggable(null, _ => m_Drags++, null));
            root.Add(m_Target);
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (m_TestUI)
            {
                m_TestUI.rootVisualElement.Clear();
                m_TestUI.rootVisualElement.style.scale = StyleKeyword.Null;
            }

            yield return null;
        }

        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            if (m_TestUI)
                Object.Destroy(m_TestUI.gameObject);

            m_TestUI = null;
#pragma warning disable CS0618
            SceneManager.UnloadScene(SceneManager.GetActiveScene());
#pragma warning restore CS0618
        }

        [UnityTest]
        public IEnumerator Draggable_MoveUnderTheThreshold_ShouldNotDrag()
        {
            PressMoveRelease(m_Target, 2f);
            yield return null;

            Assert.AreEqual(0, m_Drags, "A 2-pixel move is under the 4-pixel threshold and should not drag.");
        }

        [UnityTest]
        public IEnumerator Draggable_MovePastTheThreshold_ShouldDrag()
        {
            PressMoveRelease(m_Target, 5f);
            yield return null;

            Assert.Greater(m_Drags, 0, "A 5-pixel move is past the 4-pixel threshold and should drag.");
        }

        [UnityTest]
        public IEnumerator Draggable_Threshold_WhenTheDocumentRootIsScaledDown_ShouldNotFollowItsScale()
        {
            // On a screen-space panel, the pointer's position is in panel pixels and the root's scale is the app's
            // own. Measured in the root's space, this 2-pixel move would be 40 pixels and would drag.
            m_TestUI.rootVisualElement.style.scale = new Scale(new Vector3(0.05f, 0.05f, 1f));
            yield return null;
            yield return null;

            Assert.AreEqual(0.05f, DrawnScale(m_Target), 0.001f, "The target should be drawn at the root's scale.");

            PressMoveRelease(m_Target, 2f);
            yield return null;

            Assert.AreEqual(0, m_Drags, "A 2-panel-pixel move should not drag under a root scaled to 0.05.");
        }

        [UnityTest]
        public IEnumerator Draggable_Threshold_WhenTheDocumentRootIsScaledUp_ShouldNotFollowItsScale()
        {
            // Measured in the root's space, this 5-pixel move would be 1.25 pixels and would not drag.
            m_TestUI.rootVisualElement.style.scale = new Scale(new Vector3(4f, 4f, 1f));
            yield return null;
            yield return null;

            Assert.AreEqual(4f, DrawnScale(m_Target), 0.01f, "The target should be drawn at the root's scale.");

            PressMoveRelease(m_Target, 5f);
            yield return null;

            Assert.Greater(m_Drags, 0, "A 5-panel-pixel move should drag under a root scaled to 4.");
        }

        [UnityTest]
        public IEnumerator Draggable_Threshold_WhenTheTargetIsScaledDown_ShouldNotFollowItsScale()
        {
            // The target's own scale is not a change of pointer units. Measured in the target's own pixels, this
            // 2-pixel move would be 40 pixels and would drag.
            m_Target.style.scale = new Scale(new Vector3(0.05f, 0.05f, 1f));
            yield return null;
            yield return null;

            Assert.AreEqual(0.05f, DrawnScale(m_Target), 0.001f, "The target should be drawn at its own scale.");

            PressMoveRelease(m_Target, 2f);
            yield return null;

            Assert.AreEqual(0, m_Drags, "A 2-panel-pixel move should not drag a target scaled to 0.05.");
        }

        [UnityTest]
        public IEnumerator Draggable_Threshold_WhenTheTargetIsScaledUp_ShouldNotFollowItsScale()
        {
            // Measured in the target's own pixels, this 6-pixel move would be 1.5 pixels and would not drag.
            m_Target.style.scale = new Scale(new Vector3(4f, 4f, 1f));
            yield return null;
            yield return null;

            Assert.AreEqual(4f, DrawnScale(m_Target), 0.01f, "The target should be drawn at its own scale.");

            PressMoveRelease(m_Target, 6f);
            yield return null;

            Assert.Greater(m_Drags, 0, "A 6-panel-pixel move should drag a target scaled to 4.");
        }

#if UNITY_6000_2_OR_NEWER
        // The World Space render mode exists from Unity 6000.2. There, the pointer's position is in world units,
        // about 100 panel pixels each, so none of these moves comes anywhere near 4 position units: measured
        // from the position, no drag would start.
        [UnityTest]
        public IEnumerator Draggable_Threshold_OnAWorldSpacePanel_ShouldBeMeasuredInPanelPixels()
        {
            const float defaultPixelsPerUnit = 100f;

            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.renderMode = PanelRenderMode.WorldSpace;
            var go = new GameObject("DraggableThresholdTests-WorldSpaceDocument");
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = settings;

            var drags = 0;
            var handle = new VisualElement { style = { width = 200, height = 100 } };
            var draggable = new Draggable(null, _ => drags++, null);
            handle.AddManipulator(draggable);
            document.rootVisualElement.Add(handle);

            // The document applies its world-space transform on update.
            for (var i = 0; i < 5; i++)
                yield return null;

            try
            {
                var tree = handle.panel.visualTree;
                Assert.AreSame(tree, document.rootVisualElement.hierarchy.parent,
                    "The document's root should sit directly under the panel's visual tree.");
                Assert.AreEqual(1f, PixelsPerPositionUnit(tree), 0.01f,
                    "The panel's visual tree should carry no scale: a position is in world units there.");
                var pixelsPerPositionUnit = PixelsPerPositionUnit(document.rootVisualElement);
                Assert.AreEqual(defaultPixelsPerUnit, pixelsPerPositionUnit, 0.5f,
                    "The document's root should map one position unit to the panel's pixels per unit.");

                foreach (var (panelPixels, expectDrag) in new[] { (2f, false), (3.5f, false), (4.5f, true), (15f, true) })
                {
                    drags = 0;

                    // A world-space panel picks with the pointer's ray, which a hand-made event doesn't carry,
                    // so the handle takes the pointer capture to receive the press.
                    handle.CapturePointer(PointerId.mousePointerId);
                    try
                    {
                        PressMoveRelease(handle, panelPixels / pixelsPerPositionUnit);
                    }
                    finally
                    {
                        handle.ReleasePointer(PointerId.mousePointerId);
                    }

                    Assert.AreEqual(expectDrag, drags > 0,
                        $"On a world-space panel, a {panelPixels}-panel-pixel move should {(expectDrag ? "" : "not ")}start a drag.");
                }
            }
            finally
            {
                Object.Destroy(go);
                Object.Destroy(settings);
            }
        }

        static float PixelsPerPositionUnit(VisualElement element) =>
            (element.WorldToLocal(new Vector2(1f, 0f)) - element.WorldToLocal(Vector2.zero)).magnitude;
#endif

        // The layout width can be snapped to the pixel grid, so the drawn scale is read against it.
        static float DrawnScale(VisualElement element) => element.worldBound.width / element.layout.width;

        // Presses the target at its centre, moves once by the given distance along x, in the panel's position
        // units, then releases. A single move
        // keeps the distance exact: the threshold is crossed by this move or not at all.
        static void PressMoveRelease(VisualElement target, float distance)
        {
            var from = target.worldBound.center;
            var to = from + new Vector2(distance, 0f);

            using (var down = PointerDownEvent.GetPooled(new Event
                   {
                       type = EventType.MouseDown,
                       button = 0,
                       mousePosition = from
                   }))
            {
                down.target = target;
                target.SendEvent(down);
            }

            using (var move = PointerMoveEvent.GetPooled(new Event
                   {
                       type = EventType.MouseDrag,
                       button = 0,
                       mousePosition = to,
                       delta = to - from
                   }))
            {
                move.target = target;
                target.SendEvent(move);
            }

            using (var up = PointerUpEvent.GetPooled(new Event
                   {
                       type = EventType.MouseUp,
                       button = 0,
                       mousePosition = to
                   }))
            {
                up.target = target;
                target.SendEvent(up);
            }
        }
    }
}
