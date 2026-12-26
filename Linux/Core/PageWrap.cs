using Avalonia.Controls;
using Avalonia.Media;

namespace DynamicIsland
{
    /// <summary>
    /// Raster mit echter Layout-Skalierung (wie WPF-LayoutTransform): innen in voller Größe angeordnet,
    /// außen verkleinert. Die RenderTransform des Containers bleibt frei für Einblend- und Wischanimationen –
    /// sie wirkt wie in WPF nach der Layout-Skalierung.
    /// </summary>
    public sealed class PageWrap : LayoutTransformControl
    {
        public readonly Grid Inner = new Grid();

        public PageWrap() { Child = Inner; }

        public PageWrap(double factor, double innerWidth, double innerHeight) : this()
        {
            Inner.Width = innerWidth;
            Inner.Height = innerHeight;
            Factor = factor;
        }

        /// <summary>Vergrößerung oder Verkleinerung (1 = keine).</summary>
        public double Factor
        {
            set => LayoutTransform = System.Math.Abs(value - 1) > 0.001 ? new ScaleTransform(value, value) : null;
        }

        public double InnerWidth { get => Inner.Width; set => Inner.Width = value; }
        public double InnerHeight { get => Inner.Height; set => Inner.Height = value; }

        public Controls Children => Inner.Children;
        public ColumnDefinitions ColumnDefinitions => Inner.ColumnDefinitions;
        public RowDefinitions RowDefinitions => Inner.RowDefinitions;
        public IBrush Background { get => Inner.Background; set => Inner.Background = value; }
    }
}
