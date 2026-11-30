using UnityEngine;
using UnityEngine.UIElements;

namespace ShadowTan.UI
{
    // Декор окон меню: уголки-скобы по углам карточки и ромб-маркер у пунктов главного меню.
    public static class MenuDecor
    {
        public const string FocusedClass = "is-focused";
        public const string OutlinedClass = "st-outlined";

        public static void Corners(VisualElement card, Color color, float size, float width)
        {
            for (int i = 0; i < 4; i++)
            {
                bool top = i < 2, left = i % 2 == 0;
                var corner = new VisualElement { pickingMode = PickingMode.Ignore };
                corner.AddToClassList("st-corner");
                corner.style.position = Position.Absolute;
                corner.style.width = corner.style.height = size;
                if (top) corner.style.top = -width; else corner.style.bottom = -width;
                if (left) corner.style.left = -width; else corner.style.right = -width;
                if (top) { corner.style.borderTopWidth = width; corner.style.borderTopColor = color; }
                else { corner.style.borderBottomWidth = width; corner.style.borderBottomColor = color; }
                if (left) { corner.style.borderLeftWidth = width; corner.style.borderLeftColor = color; }
                else { corner.style.borderRightWidth = width; corner.style.borderRightColor = color; }
                card.Add(corner);
            }
        }

        public static void Marker(Button button, Color color, float size)
        {
            var marker = new VisualElement { pickingMode = PickingMode.Ignore };
            marker.AddToClassList("menu-marker");
            marker.style.width = marker.style.height = size;
            marker.style.marginTop = -size * 0.5f;
            marker.style.backgroundColor = color;
            button.Add(marker);
        }

        public static void Outline(Button button, Color color)
        {
            button.AddToClassList(OutlinedClass);
            button.style.borderTopWidth = button.style.borderBottomWidth = button.style.borderLeftWidth = button.style.borderRightWidth = 1;
            SetBorder(button, color);
        }

        public static void SetBorder(VisualElement element, Color color)
        {
            element.style.borderTopColor = element.style.borderBottomColor = element.style.borderLeftColor = element.style.borderRightColor = color;
        }
    }
}
