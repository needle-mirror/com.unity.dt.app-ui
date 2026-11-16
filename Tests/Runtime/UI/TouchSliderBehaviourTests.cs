#if APPUI_UITF_PRESENT
using NUnit.Framework;
using Unity.AppUI.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.AppUI.Tests.UI
{
    [TestFixture]
    [TestOf(typeof(TouchSliderFloat))]
    class TouchSliderFloatBehaviourTests : UIComponentTests<TouchSliderFloat>
    {
        TouchSliderFloat MountSlider() => MountElement(new TouchSliderFloat
        {
            lowValue = 0f,
            highValue = 100f,
            value = 0f,
            style = { width = 400 },
        });

        /// <summary>
        /// Drags horizontally from the centre of <paramref name="slider"/> by
        /// <paramref name="distance"/> panel pixels.
        /// </summary>
        void DragBy(VisualElement slider, float distance)
        {
            var from = slider.worldBound.center;
            simulate.DragAndDrop(from, from + new Vector2(distance, 0f));
            simulate.FrameUpdate();
        }

        [Test]
        public void TouchSlider_HorizontalDrag_ShouldIncreaseValue()
        {
            var slider = MountSlider();
            Assert.Greater(slider.worldBound.width, 0f, "The slider needs a resolved layout to be draggable.");

            DragBy(slider, 100f);

            Assert.Greater(slider.value, 0f, "Dragging right should raise the value.");
            Assert.LessOrEqual(slider.value, slider.highValue);
        }

        [Test]
        public void TouchSlider_HorizontalDrag_ShouldNotifyValueChanged()
        {
            var slider = MountSlider();
            var notifications = 0;
            slider.RegisterValueChangedCallback(_ => notifications++);

            DragBy(slider, 100f);

            Assert.Greater(notifications, 0, "A drag should notify at least once.");
        }

        /// <summary>
        /// Presses at the centre of <paramref name="slider"/>, moves the pointer once by <paramref name="distance"/>
        /// panel pixels and releases. Unlike <see cref="DragBy"/>, the move is a single event of exactly that size.
        /// </summary>
        void PressMoveRelease(VisualElement slider, float distance)
        {
            var from = slider.worldBound.center;
            var to = from + new Vector2(distance, 0f);
            simulate.MouseDown(from);
            simulate.MouseMove(to);
            simulate.MouseUp(to);
            simulate.FrameUpdate();
        }

        [Test]
        public void TouchSlider_MoveUnderTheDragThreshold_ShouldNotDrag()
        {
            var slider = MountSlider();

            PressMoveRelease(slider, 2f);

            Assert.AreEqual(0f, slider.value, "A move under the 4-pixel threshold is a press, not a drag.");
        }

        // On a screen-space panel, the pointer's position is in panel pixels already, and a scale the app sets on
        // the document root is a scale like any other. Measured in the root's own pixels, the threshold would be
        // 0.2 panel pixels at scale 0.05 and 6 at scale 1.5. Only a world-space panel's root converts pointer
        // units: see DraggableWorldSpacePanelTests.
        [TestCase(0.05f, 2f, false)]
        [TestCase(0.05f, 3.5f, false)]
        [TestCase(1.5f, 4.5f, true)]
        [TestCase(1.5f, 5.5f, true)]
        public void TouchSlider_DragThreshold_ShouldNotFollowTheDocumentRootsScale(float scale, float panelPixels, bool expectDrag)
        {
            var slider = MountSlider();
            var root = DocumentRootOf(slider);
            root.style.transformOrigin = new TransformOrigin(0f, 0f);
            root.style.scale = new Scale(new Vector2(scale, scale));
            simulate.FrameUpdate();
            simulate.FrameUpdate();

            try
            {
                Assert.AreEqual(400f * scale, slider.worldBound.width, 0.5f, "The slider should be drawn at the root's scale.");
                Assert.IsTrue(slider.panel.visualTree.worldBound.Contains(slider.worldBound.center),
                    "The press should land inside the panel.");

                PressMoveRelease(slider, panelPixels);

                Assert.AreEqual(expectDrag, slider.value > 0f,
                    $"With the document root scaled by {scale}, a {panelPixels}-panel-pixel move should {(expectDrag ? "" : "not ")}drag the slider.");
            }
            finally
            {
                root.style.scale = StyleKeyword.Null;
                root.style.transformOrigin = StyleKeyword.Null;
            }
        }

        [Test]
        public void TouchSlider_DragThreshold_ShouldNotFollowTheSlidersOwnScale()
        {
            // A scale on the slider itself is not a change of pointer units: 2 panel pixels stay under the
            // threshold, even though they are 40 of the scaled slider's own pixels.
            var slider = MountSlider();
            slider.style.scale = new Scale(new Vector2(0.05f, 0.05f));
            simulate.FrameUpdate();

            PressMoveRelease(slider, 2f);

            Assert.AreEqual(0f, slider.value, "A move under the threshold in panel pixels is a press, not a drag.");
        }

        /// <summary>
        /// The ancestor of <paramref name="element"/> directly under the panel's visual tree.
        /// </summary>
        static VisualElement DocumentRootOf(VisualElement element)
        {
            var tree = element.panel.visualTree;
            while (element.hierarchy.parent != null && element.hierarchy.parent != tree)
                element = element.hierarchy.parent;
            return element;
        }

        [Test]
        public void TouchSlider_WhenDisabled_Drag_ShouldNotChangeValue()
        {
            var slider = MountSlider();
            slider.SetEnabled(false);
            simulate.FrameUpdate();

            DragBy(slider, 100f);

            Assert.AreEqual(0f, slider.value);
        }
    }
}
#endif
