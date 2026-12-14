using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using DS4Windows;
using DS4Windows.InputDevices;

namespace DS4WinWPF.DS4Forms
{
    /// <summary>
    /// Drawing of a DualSense or DualShock 4 that reports which control the mouse is on
    /// </summary>
    public partial class ControllerPicture : UserControl
    {
        public static readonly DependencyProperty LightbarBrushProperty = DependencyProperty.Register(
            nameof(LightbarBrush), typeof(Brush), typeof(ControllerPicture), new PropertyMetadata(Brushes.Blue));

        public static readonly DependencyProperty DualShock4Property = DependencyProperty.Register(
            nameof(DualShock4), typeof(bool), typeof(ControllerPicture), new PropertyMetadata(false, DualShock4Changed));

        public Brush LightbarBrush
        {
            get => (Brush)GetValue(LightbarBrushProperty);
            set => SetValue(LightbarBrushProperty, value);
        }

        /// <summary>
        /// False shows the DualSense
        /// </summary>
        public bool DualShock4
        {
            get => (bool)GetValue(DualShock4Property);
            set => SetValue(DualShock4Property, value);
        }

        public event EventHandler<DS4Controls> ControlHovered;
        public event EventHandler<DS4Controls> ControlClicked;
        public event EventHandler<DS4Controls> ControlRightClicked;
        public event EventHandler LightbarHovered;
        public event EventHandler LightbarLeft;
        public event EventHandler LightbarClicked;

        public ControllerPicture()
        {
            InitializeComponent();
        }

        /// <summary>
        /// DualSense, or no controller: DualSense drawing. All others: DualShock 4 drawing
        /// </summary>
        public static bool UsesDualShock4(DS4Device device) =>
            device != null && device.DeviceType != InputDeviceType.DualSense;

        /// <summary>
        /// Keep the ring on this control. A control that is not on the drawing clears the ring
        /// </summary>
        public void SelectControl(DS4Controls control)
        {
            foreach (Canvas areas in new[] { dualSenseAreas, dualShock4Areas })
            {
                foreach (object child in areas.Children)
                {
                    if (child is Path { Tag: DS4Controls areaControl } area)
                    {
                        area.Style = (Style)Resources[areaControl == control ? "SelectedHitArea" : "HitArea"];
                    }
                }
            }
        }

        private static void DualShock4Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ControllerPicture picture = (ControllerPicture)d;
            bool dualShock4 = (bool)e.NewValue;
            picture.dualSenseCanvas.Visibility = dualShock4 ? Visibility.Collapsed : Visibility.Visible;
            picture.dualShock4Canvas.Visibility = dualShock4 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void HitArea_MouseEnter(object sender, MouseEventArgs e) =>
            ControlHovered?.Invoke(this, (DS4Controls)((Path)sender).Tag);

        private void HitArea_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) =>
            ControlClicked?.Invoke(this, (DS4Controls)((Path)sender).Tag);

        private void HitArea_MouseRightButtonUp(object sender, MouseButtonEventArgs e) =>
            ControlRightClicked?.Invoke(this, (DS4Controls)((Path)sender).Tag);

        private void LightbarArea_MouseEnter(object sender, MouseEventArgs e) =>
            LightbarHovered?.Invoke(this, EventArgs.Empty);

        private void LightbarArea_MouseLeave(object sender, MouseEventArgs e) =>
            LightbarLeft?.Invoke(this, EventArgs.Empty);

        private void LightbarArea_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) =>
            LightbarClicked?.Invoke(this, EventArgs.Empty);
    }
}
