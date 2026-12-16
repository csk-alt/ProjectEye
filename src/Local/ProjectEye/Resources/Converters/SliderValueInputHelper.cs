using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace ProjectEye.Resources.Converters
{
    /// <summary>
    /// 为 Slider 模板中的数值框提供可编辑数字输入、范围钳制与双向同步能力。
    /// </summary>
    public static class SliderValueInputHelper
    {
        public static readonly DependencyProperty TargetSliderProperty =
            DependencyProperty.RegisterAttached(
                "TargetSlider",
                typeof(Slider),
                typeof(SliderValueInputHelper),
                new PropertyMetadata(null, OnTargetSliderChanged));

        private static readonly DependencyProperty StateProperty =
            DependencyProperty.RegisterAttached(
                "State",
                typeof(InputState),
                typeof(SliderValueInputHelper),
                new PropertyMetadata(null));

        public static Slider GetTargetSlider(DependencyObject obj)
        {
            return (Slider)obj.GetValue(TargetSliderProperty);
        }

        public static void SetTargetSlider(DependencyObject obj, Slider value)
        {
            obj.SetValue(TargetSliderProperty, value);
        }

        private static InputState GetState(DependencyObject obj)
        {
            return (InputState)obj.GetValue(StateProperty);
        }

        private static void SetState(DependencyObject obj, InputState value)
        {
            obj.SetValue(StateProperty, value);
        }

        private sealed class InputState
        {
            public Slider Slider;
            public Track Track;
            public bool IsSyncing;
            public bool IsSubscribed;
            public RoutedPropertyChangedEventHandler<double> SliderValueChangedHandler;
            public MouseEventHandler TrackMouseEnterHandler;
            public MouseEventHandler TrackMouseLeaveHandler;
            public MouseButtonEventHandler TrackPreviewMouseLeftButtonDownHandler;
        }

        private static void OnTargetSliderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var textBox = d as TextBox;
            if (textBox == null)
            {
                return;
            }

            var oldState = GetState(textBox);
            if (oldState != null)
            {
                DetachTextBoxHandlers(textBox);
                UnsubscribeSliderAndTrack(oldState);
                SetState(textBox, null);
            }

            var slider = e.NewValue as Slider;
            if (slider == null)
            {
                return;
            }

            var state = new InputState
            {
                Slider = slider
            };

            state.SliderValueChangedHandler = (sender, args) =>
            {
                if (state.IsSyncing)
                {
                    return;
                }
                SyncTextFromSlider(textBox, state);
                if (textBox.IsKeyboardFocusWithin)
                {
                    Keyboard.ClearFocus();
                }
            };

            state.TrackMouseEnterHandler = (sender, args) =>
            {
                state.Slider.IsMoveToPointEnabled = true;
            };

            state.TrackMouseLeaveHandler = (sender, args) =>
            {
                state.Slider.IsMoveToPointEnabled = false;
            };

            state.TrackPreviewMouseLeftButtonDownHandler = (sender, args) =>
            {
                if (textBox.IsKeyboardFocusWithin)
                {
                    Keyboard.ClearFocus();
                }
            };

            SetState(textBox, state);
            AttachTextBoxHandlers(textBox);
            SubscribeSliderAndTrack(textBox, state);
            SyncTextFromSlider(textBox, state);
        }

        private static void AttachTextBoxHandlers(TextBox textBox)
        {
            textBox.Loaded += OnTextBoxLoaded;
            textBox.PreviewMouseLeftButtonDown += OnTextBoxPreviewMouseLeftButtonDown;
            textBox.GotKeyboardFocus += OnTextBoxGotKeyboardFocus;
            textBox.LostKeyboardFocus += OnTextBoxLostKeyboardFocus;
            textBox.PreviewTextInput += OnTextBoxPreviewTextInput;
            textBox.PreviewKeyDown += OnTextBoxPreviewKeyDown;
            textBox.TextChanged += OnTextBoxTextChanged;
            DataObject.AddPastingHandler(textBox, OnTextBoxPasting);
        }

        private static void DetachTextBoxHandlers(TextBox textBox)
        {
            textBox.Loaded -= OnTextBoxLoaded;
            textBox.PreviewMouseLeftButtonDown -= OnTextBoxPreviewMouseLeftButtonDown;
            textBox.GotKeyboardFocus -= OnTextBoxGotKeyboardFocus;
            textBox.LostKeyboardFocus -= OnTextBoxLostKeyboardFocus;
            textBox.PreviewTextInput -= OnTextBoxPreviewTextInput;
            textBox.PreviewKeyDown -= OnTextBoxPreviewKeyDown;
            textBox.TextChanged -= OnTextBoxTextChanged;
            DataObject.RemovePastingHandler(textBox, OnTextBoxPasting);
        }

        private static void SubscribeSliderAndTrack(TextBox textBox, InputState state)
        {
            if (state == null || state.Slider == null)
            {
                return;
            }

            if (!state.IsSubscribed)
            {
                state.Slider.ValueChanged += state.SliderValueChangedHandler;
                state.IsSubscribed = true;
            }

            if (state.Track == null && state.Slider.Template != null)
            {
                state.Track = state.Slider.Template.FindName("PART_Track", state.Slider) as Track;
                if (state.Track != null)
                {
                    state.Track.MouseEnter += state.TrackMouseEnterHandler;
                    state.Track.MouseLeave += state.TrackMouseLeaveHandler;
                    state.Track.AddHandler(
                        UIElement.PreviewMouseLeftButtonDownEvent,
                        state.TrackPreviewMouseLeftButtonDownHandler,
                        true);
                    state.Slider.IsMoveToPointEnabled = state.Track.IsMouseOver;
                }
            }
        }

        private static void UnsubscribeSliderAndTrack(InputState state)
        {
            if (state == null)
            {
                return;
            }

            if (state.Slider != null && state.IsSubscribed)
            {
                state.Slider.ValueChanged -= state.SliderValueChangedHandler;
                state.IsSubscribed = false;
            }

            if (state.Track != null)
            {
                state.Track.MouseEnter -= state.TrackMouseEnterHandler;
                state.Track.MouseLeave -= state.TrackMouseLeaveHandler;
                state.Track.RemoveHandler(
                    UIElement.PreviewMouseLeftButtonDownEvent,
                    state.TrackPreviewMouseLeftButtonDownHandler);
                state.Track = null;
            }
        }

        private static void OnTextBoxLoaded(object sender, RoutedEventArgs e)
        {
            var textBox = sender as TextBox;
            var state = textBox != null ? GetState(textBox) : null;
            if (state == null)
            {
                return;
            }

            SubscribeSliderAndTrack(textBox, state);
            SyncTextFromSlider(textBox, state);
        }

        private static void OnTextBoxPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var textBox = sender as TextBox;
            if (textBox != null && !textBox.IsKeyboardFocusWithin)
            {
                textBox.Focus();
                e.Handled = true;
            }
        }

        private static void OnTextBoxGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            var textBox = sender as TextBox;
            if (textBox != null)
            {
                textBox.SelectAll();
            }
        }

        private static void OnTextBoxLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            var textBox = sender as TextBox;
            var state = textBox != null ? GetState(textBox) : null;
            if (state != null)
            {
                CommitText(textBox, state);
            }
        }

        private static void OnTextBoxPreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (!IsDigitsOnly(e.Text))
            {
                e.Handled = true;
            }
        }

        private static void OnTextBoxPasting(object sender, DataObjectPastingEventArgs e)
        {
            if (!e.DataObject.GetDataPresent(DataFormats.UnicodeText) &&
                !e.DataObject.GetDataPresent(DataFormats.Text))
            {
                e.CancelCommand();
                return;
            }

            string pasted = e.DataObject.GetDataPresent(DataFormats.UnicodeText)
                ? e.DataObject.GetData(DataFormats.UnicodeText) as string
                : e.DataObject.GetData(DataFormats.Text) as string;

            if (string.IsNullOrEmpty(pasted))
            {
                e.CancelCommand();
                return;
            }

            string trimmed = pasted.Trim();
            if (!IsDigitsOnly(trimmed))
            {
                e.CancelCommand();
                return;
            }

            if (trimmed != pasted)
            {
                e.DataObject = new DataObject(DataFormats.UnicodeText, trimmed);
            }
        }

        private static void OnTextBoxPreviewKeyDown(object sender, KeyEventArgs e)
        {
            var textBox = sender as TextBox;
            var state = textBox != null ? GetState(textBox) : null;
            if (state == null)
            {
                return;
            }

            if (e.Key == Key.Space)
            {
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Enter)
            {
                CommitText(textBox, state);
                Keyboard.ClearFocus();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Escape)
            {
                SyncTextFromSlider(textBox, state);
                Keyboard.ClearFocus();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Up || e.Key == Key.Down)
            {
                int step = (int)Math.Round(state.Slider.SmallChange);
                if (step < 1)
                {
                    step = 1;
                }

                long current = long.TryParse(textBox.Text, out long parsed)
                    ? parsed
                    : (long)Math.Round(state.Slider.Value);

                long next = e.Key == Key.Up ? current + step : current - step;
                ApplyClampedValue(textBox, state, next);
                textBox.SelectAll();
                e.Handled = true;
            }
        }

        private static void OnTextBoxTextChanged(object sender, TextChangedEventArgs e)
        {
            var textBox = sender as TextBox;
            var state = textBox != null ? GetState(textBox) : null;
            if (state == null || state.IsSyncing)
            {
                return;
            }

            if (long.TryParse(textBox.Text, out long parsed))
            {
                GetRange(state.Slider, out int min, out int max);
                if (parsed >= min && parsed <= max)
                {
                    state.IsSyncing = true;
                    try
                    {
                        state.Slider.Value = parsed;
                    }
                    finally
                    {
                        state.IsSyncing = false;
                    }
                }
            }
        }

        private static void CommitText(TextBox textBox, InputState state)
        {
            if (state.IsSyncing)
            {
                return;
            }

            if (long.TryParse(textBox.Text, out long parsed))
            {
                ApplyClampedValue(textBox, state, parsed);
            }
            else
            {
                SyncTextFromSlider(textBox, state);
            }
        }

        private static void ApplyClampedValue(TextBox textBox, InputState state, long value)
        {
            GetRange(state.Slider, out int min, out int max);
            int clamped = value < min ? min : (value > max ? max : (int)value);

            state.IsSyncing = true;
            try
            {
                state.Slider.Value = clamped;
                string formatted = clamped.ToString();
                if (textBox.Text != formatted)
                {
                    textBox.Text = formatted;
                }
            }
            finally
            {
                state.IsSyncing = false;
            }
        }

        private static void SyncTextFromSlider(TextBox textBox, InputState state)
        {
            state.IsSyncing = true;
            try
            {
                string formatted = FormatValue(state.Slider.Value);
                if (textBox.Text != formatted)
                {
                    textBox.Text = formatted;
                }
            }
            finally
            {
                state.IsSyncing = false;
            }
        }

        private static void GetRange(Slider slider, out int min, out int max)
        {
            min = (int)Math.Ceiling(slider.Minimum);
            max = (int)Math.Floor(slider.Maximum);
            if (max < min)
            {
                max = min;
            }
        }

        private static string FormatValue(double value)
        {
            return ((int)Math.Round(value)).ToString();
        }

        private static bool IsDigitsOnly(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch < '0' || ch > '9')
                {
                    return false;
                }
            }

            return true;
        }
    }
}
