using UnityEngine.UIElements;

namespace ContourUI
{
    // A slanted roster card for one unit: initial, thin HP bar and a gold mark while it can still act.
    [UxmlElement]
    public partial class UnitChip : Shape
    {
        readonly Label portrait = new Label();
        readonly VisualElement face = new VisualElement();
        readonly HpBar hpBar = new HpBar();
        readonly VisualElement ready = new VisualElement();

        public UnitChip()
        {
            kind = ShapeKind.Slant;
            AddToClassList("unit-chip");

            var band = new VisualElement();
            band.AddToClassList("unit-chip__band");
            portrait.AddToClassList("unit-chip__portrait");
            portrait.AddToClassList("font-display");
            face.AddToClassList("unit-chip__face");
            ready.AddToClassList("unit-chip__ready");
            hpBar.AddToClassList("unit-chip__hp");

            Add(band);
            Add(portrait);
            Add(face);
            Add(ready);
            Add(hpBar);
        }

        public void Show(UnitData unit, int hp, int maxHp, bool canAct)
        {
            Portrait.Show(face, portrait, unit);
            hpBar.SetHp(hp, maxHp);
            ready.EnableInClassList("hidden", !canAct);
            EnableInClassList("unit-chip--done", !canAct);
        }

        public void SetSelected(bool selected) => EnableInClassList("unit-chip--selected", selected);
    }
}
