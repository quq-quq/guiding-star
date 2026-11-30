using System.Collections.Generic;
using UnityEngine.UIElements;

namespace ShadowTan.UI
{
    public sealed class UIRouter
    {
        private sealed class Entry
        {
            public VisualElement screen;
            public VisualElement focus;
        }
        private readonly Stack<Entry> screens = new Stack<Entry>();
        public VisualElement Current => screens.Count > 0 ? screens.Peek().screen : null;
        public int Count => screens.Count;

        public void Push(VisualElement screen, VisualElement firstFocus, bool modal = false)
        {
            if (screens.Count > 0)
            {
                var old = screens.Peek();
                old.focus = old.screen.panel?.focusController.focusedElement as VisualElement;
                old.screen.SetEnabled(false);
                if (!modal) old.screen.style.display = DisplayStyle.None;
            }
            screens.Push(new Entry { screen = screen, focus = firstFocus });
            screen.SetEnabled(true);
            screen.style.display = DisplayStyle.Flex;
            firstFocus?.schedule.Execute(firstFocus.Focus);
        }

        public void Pop()
        {
            if (screens.Count <= 1) return;
            screens.Pop().screen.style.display = DisplayStyle.None;
            var previous = screens.Peek();
            previous.screen.SetEnabled(true);
            previous.screen.style.display = DisplayStyle.Flex;
            previous.focus?.Focus();
        }
    }
}
