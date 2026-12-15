using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Project1.UI.Controls
{
    public class Project1UIModal : ContentControl
    {
        private const double TargetMaskOpacity = 0.4;
        private static readonly TimeSpan AnimationDuration = TimeSpan.FromSeconds(0.2);

        /// <summary>
        /// 点击关闭
        /// </summary>
        public bool ClickClose
        {
            get { return (bool)GetValue(ClickCloseProperty); }
            set { SetValue(ClickCloseProperty, value); }
        }
        public static readonly DependencyProperty ClickCloseProperty =
            DependencyProperty.Register("ClickClose", typeof(bool), typeof(Project1UIModal), new PropertyMetadata(true));

        /// <summary>
        /// 持续时间
        /// </summary>
        public int Duration
        {
            get { return (int)GetValue(DurationProperty); }
            set { SetValue(DurationProperty, value); }
        }
        public static readonly DependencyProperty DurationProperty =
            DependencyProperty.Register("Duration", typeof(int), typeof(Project1UIModal), new PropertyMetadata((int)3));

        /// <summary>
        /// 遮罩层透明度
        /// </summary>
        public double MaskLayerOpacity
        {
            get { return (double)GetValue(MaskLayerOpacityProperty); }
            set { SetValue(MaskLayerOpacityProperty, value); }
        }
        public static readonly DependencyProperty MaskLayerOpacityProperty =
            DependencyProperty.Register("MaskLayerOpacity", typeof(double), typeof(Project1UIModal), new PropertyMetadata((double)0));

        public bool Show
        {
            get { return (bool)GetValue(ShowProperty); }
            set { SetValue(ShowProperty, value); }
        }
        public static readonly DependencyProperty ShowProperty =
            DependencyProperty.Register("Show", typeof(bool), typeof(Project1UIModal), new PropertyMetadata(false, new PropertyChangedCallback(OnShowPropertyChanged)));

        private readonly DispatcherTimer closeTimer;
        private bool isClosingImmediately;

        private static void OnShowPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            Project1UIModal obj = d as Project1UIModal;
            if (obj == null)
            {
                return;
            }

            bool value = (bool)e.NewValue;
            if (value)
            {
                obj.StartShow();
            }
            else if (!obj.isClosingImmediately)
            {
                obj.StartCloseAnimation();
            }
        }

        public Project1UIModal()
        {
            DefaultStyleKey = typeof(Project1UIModal);
            Visibility = Visibility.Hidden;
            closeTimer = new DispatcherTimer();
            closeTimer.Tick += CloseTimer_Tick;
        }

        private void StartShow()
        {
            closeTimer.Stop();
            Visibility = Visibility.Visible;

            var showAnimation = new DoubleAnimation
            {
                To = TargetMaskOpacity,
                Duration = new Duration(AnimationDuration)
            };
            BeginAnimation(MaskLayerOpacityProperty, showAnimation);

            if (Duration > 0)
            {
                closeTimer.Interval = TimeSpan.FromSeconds(Duration);
                closeTimer.Start();
            }
        }

        private void StartCloseAnimation()
        {
            closeTimer.Stop();
            if (Visibility != Visibility.Visible)
            {
                BeginAnimation(MaskLayerOpacityProperty, null);
                MaskLayerOpacity = 0;
                return;
            }

            var closeAnimation = new DoubleAnimation
            {
                To = 0,
                Duration = new Duration(AnimationDuration)
            };
            closeAnimation.Completed += (s, args) =>
            {
                if (!Show)
                {
                    BeginAnimation(MaskLayerOpacityProperty, null);
                    MaskLayerOpacity = 0;
                    Visibility = Visibility.Hidden;
                }
            };
            BeginAnimation(MaskLayerOpacityProperty, closeAnimation);
        }

        private void CloseImmediately()
        {
            closeTimer.Stop();
            isClosingImmediately = true;
            try
            {
                BeginAnimation(MaskLayerOpacityProperty, null);
                MaskLayerOpacity = 0;
                Visibility = Visibility.Hidden;
                if (Show)
                {
                    SetCurrentValue(ShowProperty, false);
                }
            }
            finally
            {
                isClosingImmediately = false;
            }
        }

        private void CloseTimer_Tick(object sender, EventArgs e)
        {
            closeTimer.Stop();
            SetCurrentValue(ShowProperty, false);
        }

        protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseDown(e);
            if (!ClickClose || Visibility != Visibility.Visible)
            {
                return;
            }
            e.Handled = true;
            CloseImmediately();
        }
    }
}
