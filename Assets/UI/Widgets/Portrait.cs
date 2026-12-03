using UnityEngine.UIElements;

namespace ContourUI
{
    // Shows a unit's face in an image element, or its initial in a label when it has no portrait
    public static class Portrait
    {
        public static void Show(VisualElement image, Label initial, UnitData unit)
        {
            var sprite = unit == null ? null : unit.portrait;
            image.EnableInClassList("hidden", sprite == null);
            image.style.backgroundImage = sprite == null ? new StyleBackground() : new StyleBackground(sprite);

            string name = unit == null ? null : unit.displayName;
            initial.text = sprite != null || string.IsNullOrEmpty(name) ? "" : name.Substring(0, 1);
        }
    }
}
