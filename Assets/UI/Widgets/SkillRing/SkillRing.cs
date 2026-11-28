using UnityEngine;
using UnityEngine.UIElements;

namespace ContourUI
{
    // A ring cut into segments, some filled, with the count in the middle.
    // Use it for skill points: <c:SkillRing total="6" filled="3" />.
    [UxmlElement]
    public partial class SkillRing : VisualElement
    {
        const float LineWidth = 7f;
        const float GapDegrees = 10f;

        readonly Label count = new Label();
        int totalValue = 6;
        int filledValue = 3;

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

        [UxmlAttribute] public Color filledColor { get; set; } = new Color(0.247f, 0.651f, 0.627f);
        [UxmlAttribute] public Color emptyColor { get; set; } = new Color(0.165f, 0.157f, 0.188f);

        public SkillRing()
        {
            AddToClassList("skill-ring");
            count.AddToClassList("skill-ring__count");
            count.AddToClassList("font-bold");
            var label = new Label("SP");
            label.AddToClassList("skill-ring__label");
            Add(count);
            Add(label);
            generateVisualContent += Draw;
            Refresh();
        }

        public void SetPoints(int filledCount, int totalCount)
        {
            if (filledCount == filledValue && totalCount == totalValue) return;
            filledValue = filledCount;
            totalValue = totalCount;
            Refresh();
        }

        void Refresh()
        {
            count.text = filledValue.ToString();
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = layout.width;
            float h = layout.height;
            if (float.IsNaN(w) || w < 1f || h < 1f || totalValue < 1) return;

            var painter = ctx.painter2D;
            var center = new Vector2(w / 2f, h / 2f);
            float radius = Mathf.Min(w, h) / 2f - LineWidth / 2f;
            float step = 360f / totalValue;

            painter.lineWidth = LineWidth;
            for (int i = 0; i < totalValue; i++)
            {
                float start = -90f + i * step + GapDegrees / 2f;
                painter.strokeColor = i < filledValue ? filledColor : emptyColor;
                painter.BeginPath();
                painter.Arc(center, radius, Angle.Degrees(start), Angle.Degrees(start + step - GapDegrees), ArcDirection.Clockwise);
                painter.Stroke();
            }
        }
    }
}
