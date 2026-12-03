using UnityEngine.UIElements;

namespace ContourUI
{
    // A row of slanted pips, some filled. Use it for action points:
    // <c:Pips total="6" filled="3" />.
    [UxmlElement]
    public partial class Pips : VisualElement
    {
        int totalValue = 3;
        int filledValue = 2;

        [UxmlAttribute]
        public int total
        {
            get => totalValue;
            set { totalValue = value; Refresh(); }
        }

        [UxmlAttribute]
        public int filled
        {
            get => filledValue;
            set { filledValue = value; Refresh(); }
        }

        public Pips()
        {
            AddToClassList("pips");
            Refresh();
        }

        public void SetPips(int filledCount, int totalCount)
        {
            filledValue = filledCount;
            totalValue = totalCount;
            Refresh();
        }

        void Refresh()
        {
            while (childCount < totalValue) Add(new Shape(ShapeKind.Slant, "pips__pip", 7f));
            while (childCount > totalValue) RemoveAt(childCount - 1);

            for (int i = 0; i < childCount; i++)
            {
                bool fill = i < filledValue;
                if (this[i].ClassListContains("pips__pip--filled") == fill) continue;
                this[i].EnableInClassList("pips__pip--filled", fill);
                if (panel != null) this[i].Bump();   // only changes on screen swell
            }
        }
    }
}
