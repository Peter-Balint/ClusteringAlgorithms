using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Clustering.WPF.View.Components
{
    public class SpatialGridCanvas : Canvas
    {
        public static readonly DependencyProperty WorldToCanvasProperty = DependencyProperty.Register(
            nameof(WorldToCanvas), typeof(Matrix), typeof(SpatialGridCanvas),
            new FrameworkPropertyMetadata(Matrix.Identity, FrameworkPropertyMetadataOptions.AffectsRender));

        public Matrix WorldToCanvas
        {
            get => (Matrix)GetValue(WorldToCanvasProperty);
            set => SetValue(WorldToCanvasProperty, value);
        }

        private static readonly Pen GridPen = new Pen(new SolidColorBrush(Colors.Gray) { Opacity = 0.75 }, 1);
        private static readonly Typeface LabelTypeface = new Typeface(SystemFonts.MessageFontFamily.Source);

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            Matrix transform = WorldToCanvas;
            double zoom = transform.M11;
            if (zoom <= 0) return;

            double worldStep = 50;
            while (worldStep * zoom < 24) worldStep *= 2;
            double spacing = worldStep * zoom;
            double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;

            DrawAxis(true, transform.OffsetX, ActualWidth, spacing, worldStep, pixelsPerDip, dc);
            DrawAxis(false, transform.OffsetY, ActualHeight, spacing, worldStep, pixelsPerDip, dc);
        }

        private void DrawAxis(bool horizontalAxis, double origin, double extent, double spacing, double worldStep, double pixelsPerDip, DrawingContext dc)
        {
            long first = (long)Math.Ceiling(-origin / spacing);
            long last = (long)Math.Floor((extent - origin) / spacing);
            for (long index = first; index <= last; index++)
            {
                double position = origin + index * spacing;
                if (horizontalAxis)
                    dc.DrawLine(GridPen, new Point(position, 0), new Point(position, ActualHeight));
                else
                    dc.DrawLine(GridPen, new Point(0, position), new Point(ActualWidth, position));

                if (index % 3 != 0) continue;
                var culture = CultureInfo.CurrentCulture;
                var label = new FormattedText((index * worldStep).ToString("0", culture), culture,
                    FlowDirection.LeftToRight, LabelTypeface, 12, Brushes.Black, pixelsPerDip);
                const double padding = 2;
                Point location = horizontalAxis
                    ? new Point(position + padding, padding)
                    : new Point(padding, position + padding);
                // Reserve the top row for x labels and omit partially visible labels.
                if (!horizontalAxis && position < label.Height + padding) continue;
                if (location.X + label.Width <= ActualWidth && location.Y + label.Height <= ActualHeight)
                    dc.DrawText(label, location);
            }
        }
    }
}
