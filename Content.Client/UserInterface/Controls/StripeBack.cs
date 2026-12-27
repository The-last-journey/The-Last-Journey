using System;
using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controls;
using System.Numerics;

namespace Content.Client.UserInterface.Controls
{
    public sealed class StripeBack : Container
    {
        private const float PadSize = 4;
        private const float EdgeSize = 2;
        private static readonly Color EdgeColor = Color.FromHex("#525252ff");

        private bool _hasTopEdge = true;
        private bool _hasBottomEdge = true;
        private bool _hasMargins = true;

        public const string StylePropertyBackground = "background";

        public bool HasTopEdge
        {
            get => _hasTopEdge;
            set
            {
                _hasTopEdge = value;
                InvalidateMeasure();
            }
        }

        public bool HasBottomEdge
        {
            get => _hasBottomEdge;
            set
            {
                _hasBottomEdge = value;
                InvalidateMeasure();
            }
        }

        public bool HasMargins
        {
            get => _hasMargins;
            set
            {
                _hasMargins = value;
                InvalidateMeasure();
            }
        }

        protected override Vector2 MeasureOverride(Vector2 availableSize)
        {
            var padSize = HasMargins ? PadSize : 0;
            var padSizeTotal = 0f;

            if (HasBottomEdge)
                padSizeTotal += padSize + EdgeSize;
            if (HasTopEdge)
                padSizeTotal += padSize + EdgeSize;

            var size = Vector2.Zero;

            availableSize.Y -= padSizeTotal;

            foreach (var child in Children)
            {
                child.Measure(availableSize);
                size = Vector2.Max(size, child.DesiredSize);
            }

            return size + new Vector2(0, padSizeTotal);
        }

        protected override Vector2 ArrangeOverride(Vector2 finalSize)
        {
            var padSize = HasMargins ? PadSize : 0;
            var topOffset = HasTopEdge ? padSize + EdgeSize : 0f;
            var bottomOffset = HasBottomEdge ? padSize + EdgeSize : 0f;

            var top = MathF.Min(topOffset, finalSize.Y);
            var bottom = MathF.Max(top, finalSize.Y - bottomOffset);
            var box = new UIBox2(0f, top, finalSize.X, bottom);

            foreach (var child in Children)
            {
                child.Arrange(box);
            }

            return finalSize;
        }


        protected override void Draw(DrawingHandleScreen handle)
        {
            var padSize = HasMargins ? PadSize : 0;
            var padPx = padSize * UIScale;
            var edgePx = EdgeSize * UIScale;
            var offsetPx = padPx + edgePx;

            var top = HasTopEdge ? MathF.Min(offsetPx, PixelHeight) : 0f;
            var bottom = HasBottomEdge ? MathF.Max(top, PixelHeight - offsetPx) : PixelHeight;
            var centerBox = new UIBox2(0f, top, PixelWidth, bottom);

            if (HasTopEdge)
            {
                var topRectTop = MathF.Min(padPx, top);
                handle.DrawRect(new UIBox2(0f, topRectTop, PixelWidth, top), EdgeColor);
            }

            if (HasBottomEdge)
            {
                var bottomRectBottom = MathF.Max(bottom, PixelHeight - padPx);
                handle.DrawRect(new UIBox2(0f, bottom, PixelWidth, bottomRectBottom), EdgeColor);
            }

            GetActualStyleBox()?.Draw(handle, centerBox, UIScale);
        }

        private StyleBox? GetActualStyleBox()
        {
            return TryGetStyleProperty(StylePropertyBackground, out StyleBox? box) ? box : null;
        }
    }
}
