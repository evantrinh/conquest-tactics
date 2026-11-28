using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace ContourUI
{
    public enum ShapeKind { Rect, Slant, CutRight, CutLeft, Torn, Notch, Diamond, Trapezoid, Wedge, Star }

    // A flat polygon behind its children, used for every slanted or jagged shape.
    // Its colour comes from -unity-background-image-tint-color, so it is styled and hovered from USS.
    [UxmlElement]
    public partial class Shape : VisualElement
    {
        ShapeKind kindValue = ShapeKind.Rect;
        float slantValue = 12f;

        [UxmlAttribute]
        public ShapeKind kind
        {
            get => kindValue;
            set { kindValue = value; MarkDirtyRepaint(); }
        }

        [UxmlAttribute]
        public float slant
        {
            get => slantValue;
            set { slantValue = value; MarkDirtyRepaint(); }
        }

        public Shape()
        {
            AddToClassList("shape");
            generateVisualContent += Draw;
        }

        public Shape(ShapeKind shapeKind, string classNames, float shapeSlant = 12f) : this()
        {
            kindValue = shapeKind;
            slantValue = shapeSlant;
            foreach (var name in classNames.Split(' ')) AddToClassList(name);
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = layout.width;
            float h = layout.height;
            if (float.IsNaN(w) || w < 1f || h < 1f) return;

            var color = resolvedStyle.unityBackgroundImageTintColor;
            if (color.a <= 0f) return;

            var points = Points(w, h);
            var painter = ctx.painter2D;
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(points[0]);
            for (int i = 1; i < points.Count; i++) painter.LineTo(points[i]);
            painter.ClosePath();
            painter.Fill();
        }

        List<Vector2> Points(float w, float h)
        {
            float s = Mathf.Min(slantValue, w * 0.5f);
            switch (kindValue)
            {
                case ShapeKind.Slant:
                    return Make(s, 0, w, 0, w - s, h, 0, h);
                case ShapeKind.CutRight:
                    return Make(0, 0, w, 0, w - s, h, 0, h);
                case ShapeKind.CutLeft:
                    return Make(s, 0, w, 0, w, h, 0, h);
                case ShapeKind.Torn:
                    return Make(0, 0, w, 0, w - 14, h * 0.22f, w - 2, h * 0.38f, w - 18, h * 0.62f,
                        w - 8, h * 0.78f, w - 20, h, 0, h);
                case ShapeKind.Notch:
                    return Make(0, 0, w - s, 0, w, s, w, h, 0, h);
                case ShapeKind.Diamond:
                    return Make(w / 2, 0, w, h / 2, w / 2, h, 0, h / 2);
                case ShapeKind.Trapezoid:
                    return Make(0, 0, w, 0, w - s, h, s, h);
                case ShapeKind.Wedge:
                    return Make(0, 0, w, 0, w * 0.78f, h, 0, h);
                case ShapeKind.Star:
                    return Make(w * 0.5f, 0, w * 0.62f, h * 0.35f, w * 0.98f, h * 0.35f, w * 0.69f, h * 0.57f,
                        w * 0.79f, h * 0.92f, w * 0.5f, h * 0.71f, w * 0.21f, h * 0.92f, w * 0.31f, h * 0.57f,
                        w * 0.02f, h * 0.35f, w * 0.38f, h * 0.35f);
                default:
                    return Make(0, 0, w, 0, w, h, 0, h);
            }
        }

        static List<Vector2> Make(params float[] xy)
        {
            var list = new List<Vector2>(xy.Length / 2);
            for (int i = 0; i + 1 < xy.Length; i += 2) list.Add(new Vector2(xy[i], xy[i + 1]));
            return list;
        }
    }
}
