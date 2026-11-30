using UnityEngine;
using UnityEngine.UIElements;

namespace ContourUI
{
    // A slanted HP bar. The pale ghost behind the fill drains late, so a hit reads clearly.
    // Use it in any UXML as <c:HpBar hp="14" max-hp="20" />.
    [UxmlElement]
    public partial class HpBar : VisualElement
    {
        const float LowThreshold = 0.3f;

        readonly Shape ghost = new Shape(ShapeKind.Slant, "hp-bar__ghost", 4f);
        readonly Shape fill = new Shape(ShapeKind.Slant, "hp-bar__fill", 4f);
        int hpValue = 10;
        int maxHpValue = 10;

        [UxmlAttribute]
        public int hp
        {
            get => hpValue;
            set { hpValue = value; Refresh(); }
        }

        [UxmlAttribute]
        public int maxHp
        {
            get => maxHpValue;
            set { maxHpValue = value; Refresh(); }
        }

        public HpBar()
        {
            AddToClassList("hp-bar");
            var track = new Shape(ShapeKind.Slant, "hp-bar__track", 4f);
            track.Add(ghost);
            track.Add(fill);
            Add(track);
            Refresh();
        }

        public void SetHp(int current, int max)
        {
            if (current == hpValue && max == maxHpValue) return;
            hpValue = current;
            maxHpValue = max;
            Refresh();
        }

        void Refresh()
        {
            float t = maxHpValue > 0 ? Mathf.Clamp01((float)hpValue / maxHpValue) : 0f;
            fill.style.width = Length.Percent(t * 100f);
            ghost.style.width = Length.Percent(t * 100f);
            EnableInClassList("hp-bar--low", t <= LowThreshold);
        }
    }
}
