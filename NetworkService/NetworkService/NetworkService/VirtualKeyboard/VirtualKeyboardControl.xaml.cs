using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace NetworkService.VirtualKeyboard
{
    public partial class VirtualKeyboardControl : UserControl
    {
        public event EventHandler<char> KeyPressed;
        public event EventHandler BackspacePressed;
        public event EventHandler EnterPressed;

        public VirtualKeyboardControl()
        {
            InitializeComponent();
            BuildAlphaNumeric();
        }

        public enum KeyboardMode { AlphaNumeric, Numeric }

        public KeyboardMode Mode
        {
            get { return (KeyboardMode)GetValue(ModeProperty); }
            set { SetValue(ModeProperty, value); }
        }

        public static readonly DependencyProperty ModeProperty =
            DependencyProperty.Register("Mode", typeof(KeyboardMode), typeof(VirtualKeyboardControl), new PropertyMetadata(KeyboardMode.AlphaNumeric, OnModeChanged));

        private static void OnModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var kb = (VirtualKeyboardControl)d;
            kb.Rebuild();
        }

        private void Rebuild()
        {
            RowsPanel.Items.Clear();
            if (Mode == KeyboardMode.Numeric)
                BuildNumeric();
            else
                BuildAlphaNumeric();
        }

        private void BuildAlphaNumeric()
        {
            string[] rows = new[]
            {
                "1234567890",
                "qwertyuiop",
                "asdfghjkl",
                "zxcvbnm"
            };
            foreach (var r in rows)
            {
                var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0,2,0,2) };
                foreach (var c in r)
                {
                    sp.Children.Add(MakeKeyButton(c));
                }
                RowsPanel.Items.Add(sp);
            }
            var bottom = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0,2,0,0) };
            bottom.Children.Add(MakeActionButton("Space", () => KeyPressed?.Invoke(this, ' ')));
            bottom.Children.Add(MakeActionButton("Back", () => BackspacePressed?.Invoke(this, EventArgs.Empty)));
            bottom.Children.Add(MakeActionButton("Enter", () => EnterPressed?.Invoke(this, EventArgs.Empty)));
            RowsPanel.Items.Add(bottom);
        }

        private void BuildNumeric()
        {
            string[] rows = new[]
            {
                "123",
                "456",
                "789",
                "0"
            };
            foreach (var r in rows)
            {
                var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0,2,0,2), HorizontalAlignment = HorizontalAlignment.Center };
                foreach (var c in r)
                {
                    sp.Children.Add(MakeKeyButton(c));
                }
                RowsPanel.Items.Add(sp);
            }
            var bottom = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0,2,0,0), HorizontalAlignment = HorizontalAlignment.Center };
            bottom.Children.Add(MakeActionButton("Back", () => BackspacePressed?.Invoke(this, EventArgs.Empty)));
            bottom.Children.Add(MakeActionButton("Enter", () => EnterPressed?.Invoke(this, EventArgs.Empty)));
            RowsPanel.Items.Add(bottom);
        }

        private Button MakeKeyButton(char c)
        {
            return new Button
            {
                Content = c.ToString(),
                Width = 32,
                Height = 32,
                Margin = new Thickness(2),
                Tag = c
            }.Also(b => b.Click += (s, e) => KeyPressed?.Invoke(this, (char)((Button)s).Tag));
        }

        private Button MakeActionButton(string text, Action action)
        {
            return new Button
            {
                Content = text,
                Height = 32,
                Margin = new Thickness(4,2,4,2),
                MinWidth = 50,
            }.Also(b => b.Click += (s,e)=> action());
        }
    }

    internal static class FluentExt
    {
        public static T Also<T>(this T obj, Action<T> act)
        {
            act(obj);
            return obj;
        }
    }
}
