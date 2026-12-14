using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using DS4WinWPF.DS4Forms.ViewModels;

namespace DS4WinWPF.DS4Forms
{
    public partial class StatusPopup : Window
    {
        private static StatusPopup current;
        private readonly DoubleAnimationUsingKeyFrames fade;

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int value);

        private StatusPopup(string title, string text, CompositeDeviceModel controller)
        {
            InitializeComponent();
            titleBlock.Text = title;
            textBlock.Text = text;
            if (controller != null)
            {
                picture.DualShock4 = controller.DualShock4Picture;
                picture.LightbarBrush = (Brush)new BrushConverter().ConvertFromString(controller.LightColor);
                picture.Visibility = Visibility.Visible;
            }
            fade = new DoubleAnimationUsingKeyFrames();
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(150))));
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(4150))));
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(4300))));
            fade.Completed += FadeCompleted;
        }

        public static void ShowMessage(string title, string text) => ShowMessage(title, text, null);

        public static void ShowMessage(string title, string text, CompositeDeviceModel controller)
        {
            var app = Application.Current;
            if (app == null || app.Dispatcher.HasShutdownStarted) return;
            if (!app.Dispatcher.CheckAccess())
            {
                app.Dispatcher.BeginInvoke(new Action(() => ShowMessage(title, text, controller)));
                return;
            }

            current?.Close();
            current = new StatusPopup(title, text, controller);
            current.Show();
            current.BeginAnimation(OpacityProperty, current.fade);
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var handle = new WindowInteropHelper(this).Handle;
            const int extendedStyle = -20;
            const int noActivateToolTransparent = 0x08000000 | 0x00000080 | 0x00000020;
            SetWindowLong(handle, extendedStyle, GetWindowLong(handle, extendedStyle) | noActivateToolTransparent);
        }

        protected override void OnContentRendered(EventArgs e)
        {
            base.OnContentRendered(e);
            var area = SystemParameters.WorkArea;
            Left = area.Left + 16;
            Top = area.Bottom - ActualHeight - 16;
        }

        private void FadeCompleted(object sender, EventArgs e)
        {
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            BeginAnimation(OpacityProperty, null);
            fade.Completed -= FadeCompleted;
            if (ReferenceEquals(current, this)) current = null;
            base.OnClosed(e);
        }
    }
}
