using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DS4WinWPF.DS4Forms
{
    public class SpotCard : Border
    {
        public static readonly DependencyProperty IsSelectedProperty =
            DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(SpotCard),
                new PropertyMetadata(false, OnIsSelectedChanged));

        private RadialGradientBrush hoverBrush;

        public bool IsSelected
        {
            get => (bool)GetValue(IsSelectedProperty);
            set => SetValue(IsSelectedProperty, value);
        }

        public SpotCard()
        {
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(13);
            SetResourceReference(BackgroundProperty, "SurfaceBrush");
            ApplyRestingBorder();
        }

        private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var card = (SpotCard)d;
            if (!card.IsMouseOver)
            {
                card.ApplyRestingBorder();
            }
        }

        private void ApplyRestingBorder()
        {
            SetResourceReference(BorderBrushProperty, IsSelected ? "PrimaryLineBrush" : "LineBrush");
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            Color primary = TryFindResource("PrimaryColor") is Color pc ? pc : Colors.CornflowerBlue;
            Color line = TryFindResource("LineColor") is Color lc ? lc : Colors.Gray;
            Point pos = e.GetPosition(this);
            hoverBrush = new RadialGradientBrush(primary, line)
            {
                MappingMode = BrushMappingMode.Absolute,
                RadiusX = 230,
                RadiusY = 230,
                Center = pos,
                GradientOrigin = pos
            };
            BorderBrush = hoverBrush;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (hoverBrush != null)
            {
                Point pos = e.GetPosition(this);
                hoverBrush.Center = pos;
                hoverBrush.GradientOrigin = pos;
            }
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            hoverBrush = null;
            ApplyRestingBorder();
        }
    }
}
