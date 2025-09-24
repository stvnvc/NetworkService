using NetworkService.VirtualKeyboard;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace NetworkService.Behaviors
{
    public static class VirtualKeyboardBehavior
    {
        public static bool GetEnableVirtualKeyboard(DependencyObject obj) => (bool)obj.GetValue(EnableVirtualKeyboardProperty);
        public static void SetEnableVirtualKeyboard(DependencyObject obj, bool value) => obj.SetValue(EnableVirtualKeyboardProperty, value);

        public static readonly DependencyProperty EnableVirtualKeyboardProperty =
            DependencyProperty.RegisterAttached("EnableVirtualKeyboard", typeof(bool), typeof(VirtualKeyboardBehavior), new PropertyMetadata(false, OnEnableChanged));

        public static bool GetNumericMode(DependencyObject obj) => (bool)obj.GetValue(NumericModeProperty);
        public static void SetNumericMode(DependencyObject obj, bool value) => obj.SetValue(NumericModeProperty, value);

        public static readonly DependencyProperty NumericModeProperty =
            DependencyProperty.RegisterAttached("NumericMode", typeof(bool), typeof(VirtualKeyboardBehavior), new PropertyMetadata(false));

        private static Popup _popup;
        private static VirtualKeyboardControl _keyboard;
        private static TextBox _currentTextBox;

        private static void EnsureKeyboard()
        {
            if (_popup != null) return;
            _keyboard = new VirtualKeyboardControl();
            _keyboard.KeyPressed += (s, c) => InsertChar(c);
            _keyboard.BackspacePressed += (s, e) => Backspace();
            _keyboard.EnterPressed += (s, e) => Hide();

            _popup = new Popup
            {
                Child = _keyboard,
                Placement = PlacementMode.Bottom,
                StaysOpen = true,
                AllowsTransparency = true
            };
        }

        private static void OnEnableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TextBox tb)
            {
                if ((bool)e.NewValue)
                {
                    tb.GotKeyboardFocus += Tb_Focus;
                    tb.GotFocus += Tb_Focus;
                    tb.LostKeyboardFocus += Tb_LostKeyboardFocus;
                    tb.LostFocus += Tb_LostKeyboardFocus;
                }
                else
                {
                    tb.GotKeyboardFocus -= Tb_Focus;
                    tb.GotFocus -= Tb_Focus;
                    tb.LostKeyboardFocus -= Tb_LostKeyboardFocus;
                    tb.LostFocus -= Tb_LostKeyboardFocus;
                }
            }
        }

        private static void Tb_Focus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox tb)
            {
                EnsureKeyboard();
                _currentTextBox = tb;
                _keyboard.Mode = GetNumericMode(tb) ? VirtualKeyboardControl.KeyboardMode.Numeric : VirtualKeyboardControl.KeyboardMode.AlphaNumeric;
                _popup.PlacementTarget = tb;
                _popup.IsOpen = true;
            }
        }

        private static void Tb_LostKeyboardFocus(object sender, RoutedEventArgs e)
        {
            // Ako se fokus prebacio na tastaturu, ne zatvaraj
            if (_popup == null) return;
            if (_popup.IsKeyboardFocusWithin) return;
            // Kada izadje iz TextBox-a, sakrij tastaturu
            Hide();
        }

        private static void InsertChar(char c)
        {
            if (_currentTextBox == null) return;
            var selStart = _currentTextBox.SelectionStart;
            var text = _currentTextBox.Text ?? string.Empty;
            if (_currentTextBox.SelectionLength > 0)
            {
                text = text.Remove(selStart, _currentTextBox.SelectionLength);
            }
            text = text.Insert(selStart, c.ToString());
            _currentTextBox.Text = text;
            _currentTextBox.SelectionStart = selStart + 1;
            _currentTextBox.SelectionLength = 0;
        }

        private static void Backspace()
        {
            if (_currentTextBox == null) return;
            var selStart = _currentTextBox.SelectionStart;
            var text = _currentTextBox.Text ?? string.Empty;
            if (_currentTextBox.SelectionLength > 0)
            {
                text = text.Remove(selStart, _currentTextBox.SelectionLength);
            }
            else if (selStart > 0)
            {
                text = text.Remove(selStart - 1, 1);
                selStart--;
            }
            _currentTextBox.Text = text;
            _currentTextBox.SelectionStart = selStart;
            _currentTextBox.SelectionLength = 0;
        }

        private static void Hide()
        {
            if (_popup != null)
            {
                _popup.IsOpen = false;
                _currentTextBox = null;
            }
        }
    }
}
