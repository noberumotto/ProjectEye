using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace ProjectEye.Views
{
    internal sealed class SnoozeBall : Window
    {
        private readonly DispatcherTimer timer = new DispatcherTimer();
        private readonly Stopwatch elapsed = Stopwatch.StartNew();
        private readonly TextBlock clock = new TextBlock();
        private readonly Action resume;
        private readonly int seconds;
        private Point origin;
        private bool dismissing;

        internal SnoozeBall(int minutes, Action resume)
        {
            this.resume = resume;
            seconds = minutes * 60;
            Width = Height = 82;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = ShowActivated = false;
            Left = SystemParameters.WorkArea.Right - Width - 24;
            Top = SystemParameters.WorkArea.Bottom - Height - 24;
            Cursor = Cursors.Hand;
            Title = (string)FindResource("Lang_RestNow");
            var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            clock.FontSize = 19;
            clock.FontWeight = FontWeights.SemiBold;
            clock.TextAlignment = TextAlignment.Center;
            panel.Children.Add(clock);
            panel.Children.Add(new TextBlock { Text = Title, FontSize = 12, TextAlignment = TextAlignment.Center });
            Foreground = Brushes.White;
            var circle = new Border
            {
                Background = new LinearGradientBrush(Color.FromRgb(53, 84, 200), Color.FromRgb(34, 39, 91), 65),
                BorderBrush = Brushes.LightSkyBlue,
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(41),
                Child = panel
            };
            Content = circle;
            circle.MouseEnter += (s, e) => circle.BorderBrush = Brushes.White;
            circle.MouseLeave += (s, e) => circle.BorderBrush = Brushes.LightSkyBlue;
            MouseLeftButtonDown += (s, e) => { origin = e.GetPosition(this); CaptureMouse(); };
            MouseMove += (s, e) =>
            {
                if (IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed &&
                    (e.GetPosition(this) - origin).Length >= SystemParameters.MinimumHorizontalDragDistance)
                {
                    ReleaseMouseCapture();
                    DragMove();
                }
            };
            MouseLeftButtonUp += (s, e) =>
            {
                if (!IsMouseCaptured) return;
                ReleaseMouseCapture();
                resume();
            };
            KeyDown += (s, e) => { if (e.Key == Key.Enter || e.Key == Key.Space) resume(); };
            Closing += (s, e) =>
            {
                if (dismissing) return;
                e.Cancel = true;
                Dispatcher.BeginInvoke(resume);
            };
            timer.Interval = TimeSpan.FromMilliseconds(250);
            timer.Tick += UpdateClock;
            UpdateClock(null, EventArgs.Empty);
            timer.Start();
        }

        private void UpdateClock(object sender, EventArgs e)
        {
            int left = seconds - (int)elapsed.Elapsed.TotalSeconds;
            if (left <= 0) resume();
            else clock.Text = string.Format("{0:00}:{1:00}", left / 60, left % 60);
        }

        internal void Dismiss()
        {
            dismissing = true;
            timer.Stop();
            Close();
        }
    }
}
