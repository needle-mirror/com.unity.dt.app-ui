using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.AppUI.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Unity.AppUI.Tests.UI
{
    /// <summary>
    /// Tests for the outside-click check of popups that use <see cref="OutsideClickStrategy.Pick"/>.
    /// </summary>
    [TestFixture]
    [PrebuildSetup(typeof(ThemeResourceSetup))]
    [PostBuildCleanup(typeof(ThemeResourceSetup))]
    class PopupOutsideClickTests
    {
        UIDocument m_TestUI;

        Panel m_Panel;

        ActionButton m_Anchor;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (!m_TestUI)
            {
                var scene = SceneManager.CreateScene("PopupOutsideClickTestScene-" + Random.Range(1, 1000000));
                while (!SceneManager.SetActiveScene(scene))
                {
                    yield return null;
                }
                yield return Utils.WaitForLocalizationPreloaded();
                m_TestUI = Utils.ConstructTestUI();
                Screen.SetResolution(1200, 600, FullScreenMode.Windowed);
            }

            m_TestUI.rootVisualElement.Clear();
            m_Panel = new Panel();
            m_Anchor = new ActionButton { label = "Anchor" };
            m_Panel.Add(m_Anchor);
            m_TestUI.rootVisualElement.Add(m_Panel);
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
        public IEnumerator Menu_PressInsideMenu_WhenItsPositionPicksElsewhere_ShouldKeepMenuOpen()
        {
            // On a world-space panel shared by several UIDocuments, an XR controller's press is targeted by its ray,
            // but its position can pick an element of another document. If the menu's outside-click check trusts
            // that position over the event target, the menu closes on the press and the release never selects the
            // item. Sending the press to the menu with a position outside it reproduces the mismatch. The press
            // targets the menu rather than an item so that it doesn't move focus.
            var menu = CreateMenu();
            var menuBuilder = MenuBuilder.Build(m_Anchor, menu);
            var shown = false;
            var dismissed = false;
            menuBuilder.shown += _ => shown = true;
            menuBuilder.dismissed += (_, _) => dismissed = true;
            menuBuilder.Show();
            yield return new WaitUntilOrTimeOut(() => shown);

            Press(menu, PointOutside(menu, m_Anchor));
            yield return new WaitForSeconds(0.5f);

            Assert.IsFalse(dismissed, "A press that targets the menu must not close it as an outside click.");

            menuBuilder.Dismiss();
            yield return new WaitUntilOrTimeOut(() => dismissed);
        }

        [UnityTest]
        public IEnumerator Menu_PressOnBackdrop_ShouldDismiss()
        {
            // The menu's popover fills the panel behind the menu, so a press elsewhere in the panel targets it. That
            // press is outside the menu and must still close it. The panel also closes popups when focus leaves it,
            // so the popover is made focusable here: the press focuses it and focus stays in the panel, which leaves
            // the outside-click check as the only thing that can close the menu.
            var menu = CreateMenu();
            var menuBuilder = MenuBuilder.Build(m_Anchor, menu);
            var shown = false;
            var dismissed = false;
            menuBuilder.shown += _ => shown = true;
            menuBuilder.dismissed += (_, _) => dismissed = true;
            menuBuilder.Show();
            yield return new WaitUntilOrTimeOut(() => shown);
            menuBuilder.view.focusable = true;

            Press(menuBuilder.view, PointOutside(menu, m_Anchor));
            yield return new WaitUntilOrTimeOut(() => dismissed, false);

            Assert.IsTrue(dismissed, "A press on the popover behind the menu is outside the menu and should close it.");
        }

        [UnityTest]
        public IEnumerator Popover_PressOnModalBackdrop_WithPickStrategy_ShouldDismiss()
        {
            // With a modal backdrop, the popover's view fills the panel behind the popover, so a press that targets it
            // is outside the popover and must close it. The backdrop is made focusable for the same reason as in the
            // menu test above.
            var content = new VisualElement { style = { width = 100, height = 50 } };
            var popover = Popover.Build(m_Anchor, content)
                .SetModalBackdrop(true)
                .SetOutsideClickDismiss(true)
                .SetOutsideClickStrategy(OutsideClickStrategy.Pick);
            var shown = false;
            var dismissed = false;
            popover.shown += _ => shown = true;
            popover.dismissed += (_, _) => dismissed = true;
            popover.Show();
            yield return new WaitUntilOrTimeOut(() => shown);
            popover.view.focusable = true;

            Press(popover.view, PointOutside(content, m_Anchor));
            yield return new WaitUntilOrTimeOut(() => dismissed, false);

            Assert.IsTrue(dismissed, "A press on the modal backdrop is outside the popover and should close it.");
        }

        [UnityTest]
        public IEnumerator Modal_PressOnBackdrop_WithPickStrategy_ShouldDismiss()
        {
            // The modal's view is its backdrop: it fills the panel behind the content, so a press that targets it is
            // outside the content and must close the modal. The backdrop is made focusable for the same reason as in
            // the menu test above.
            var content = new VisualElement { style = { width = 200, height = 100 } };
            var modal = Modal.Build(m_Anchor, content)
                .SetOutsideClickDismiss(true)
                .SetOutsideClickStrategy(OutsideClickStrategy.Pick);
            var shown = false;
            var dismissed = false;
            modal.shown += _ => shown = true;
            modal.dismissed += (_, _) => dismissed = true;
            modal.Show();
            yield return new WaitUntilOrTimeOut(() => shown);
            modal.view.focusable = true;

            Press(modal.view, PointOutside(content));
            yield return new WaitUntilOrTimeOut(() => dismissed, false);

            Assert.IsTrue(dismissed, "A press on the modal's backdrop is outside its content and should close the modal.");
        }

        static Menu CreateMenu()
        {
            var menu = new Menu();
            menu.Add(new MenuItem { label = "Menu Item 1" });
            menu.Add(new MenuItem { label = "Menu Item 2" });
            return menu;
        }

        // Sends a press and its release to the target at the given position, whatever element the position picks.
        // This reproduces a tracked-device press, whose target and position can disagree. The release keeps the
        // button from staying pressed into the next test.
        static void Press(VisualElement target, Vector2 position)
        {
            using (var down = PointerDownEvent.GetPooled(new Event
                   {
                       type = EventType.MouseDown,
                       button = 0,
                       mousePosition = position
                   }))
            {
                down.target = target;
                target.SendEvent(down);
            }

            using (var up = PointerUpEvent.GetPooled(new Event
                   {
                       type = EventType.MouseUp,
                       button = 0,
                       mousePosition = position
                   }))
            {
                up.target = target;
                target.SendEvent(up);
            }
        }

        // A point in the panel that is in none of the given elements, for a press that should land outside a popup.
        Vector2 PointOutside(params VisualElement[] elements)
        {
            var bounds = m_Panel.worldBound;
            var candidates = new[]
            {
                new Vector2(bounds.xMax - 2, bounds.yMax - 2),
                new Vector2(bounds.xMax - 2, bounds.yMin + 2),
                new Vector2(bounds.xMin + 2, bounds.yMax - 2),
            };
            foreach (var point in candidates)
            {
                if (elements.All(e => !e.worldBound.Contains(point)))
                    return point;
            }

            Assert.Fail("No point in the panel lies outside the given elements.");
            return default;
        }
    }
}
