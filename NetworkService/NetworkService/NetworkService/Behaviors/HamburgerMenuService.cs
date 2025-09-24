using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Media;

namespace NetworkService.Behaviors
{
    public static class HamburgerMenuService
    {
        public static readonly DependencyProperty MenuElementNameProperty = DependencyProperty.RegisterAttached(
            "MenuElementName", typeof(string), typeof(HamburgerMenuService), new PropertyMetadata(null, OnAttachChanged));
        public static void SetMenuElementName(DependencyObject element, string value) => element.SetValue(MenuElementNameProperty, value);
        public static string GetMenuElementName(DependencyObject element) => (string)element.GetValue(MenuElementNameProperty);

        public static readonly DependencyProperty CloseMenuOnClickProperty = DependencyProperty.RegisterAttached(
            "CloseMenuOnClick", typeof(bool), typeof(HamburgerMenuService), new PropertyMetadata(false, OnCloseAttach));
        public static void SetCloseMenuOnClick(DependencyObject element, bool value) => element.SetValue(CloseMenuOnClickProperty, value);
        public static bool GetCloseMenuOnClick(DependencyObject element) => (bool)element.GetValue(CloseMenuOnClickProperty);

        private static void OnAttachChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is Button btn)
            {
                btn.Click -= Toggle_Click;
                if (GetMenuElementName(btn) != null)
                {
                    btn.Click += Toggle_Click;
                }
            }
        }

        private static void OnCloseAttach(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is Button btn)
            {
                btn.Click -= Close_Click;
                if ((bool)e.NewValue)
                {
                    btn.Click += Close_Click;
                }
            }
        }

        private static void Toggle_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                var menuName = GetMenuElementName(btn);
                if (string.IsNullOrWhiteSpace(menuName)) return;
                var root = FindParent<Grid>(btn);
                if (root == null) return;
                var menu = root.FindName(menuName) as Border;
                if (menu == null) return;
                var overlay = FindOverlay(root);
                bool isOpen = (menu.Tag as string) == "open";
                if (isOpen) CloseMenu(menu, overlay); else OpenMenu(menu, overlay);
            }
        }

        private static void Close_Click(object sender, RoutedEventArgs e)
        {
            var grid = FindParent<Grid>(sender as DependencyObject);
            if (grid == null) return;
            var overlay = FindOverlay(grid);
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(grid); i++)
            {
                if (VisualTreeHelper.GetChild(grid, i) is Border b && (b.Tag as string) == "open")
                {
                    CloseMenu(b, overlay);
                    break;
                }
            }
        }

        private static Border FindOverlay(Grid root)
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                if (VisualTreeHelper.GetChild(root, i) is Border b && b.Name.StartsWith("Overlay"))
                    return b;
            }
            return null;
        }

        private static void OpenMenu(Border menu, Border overlay)
        {
            if (overlay != null)
            {
                overlay.Visibility = Visibility.Visible;
                overlay.Opacity = 0;
                overlay.MouseLeftButtonDown -= Overlay_MouseLeftButtonDown;
                overlay.MouseLeftButtonDown += Overlay_MouseLeftButtonDown;
                overlay.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150)));
            }
            if (menu.Child is FrameworkElement child) child.Visibility = Visibility.Visible;
            var anim = new DoubleAnimation { From = menu.ActualWidth == 0 ? 0 : menu.ActualWidth, To = 260, Duration = TimeSpan.FromMilliseconds(220), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            menu.BeginAnimation(FrameworkElement.WidthProperty, anim);
            menu.Tag = "open";
        }

        private static void CloseMenu(Border menu, Border overlay)
        {
            var anim = new DoubleAnimation { From = menu.ActualWidth, To = 0, Duration = TimeSpan.FromMilliseconds(180), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
            anim.Completed += (s, _) => { if (menu.Child is FrameworkElement child) child.Visibility = Visibility.Collapsed; };
            menu.BeginAnimation(FrameworkElement.WidthProperty, anim);
            menu.Tag = "closed";
            if (overlay != null)
            {
                var fade = new DoubleAnimation(overlay.Opacity, 0, TimeSpan.FromMilliseconds(150));
                fade.Completed += (s, _) => overlay.Visibility = Visibility.Collapsed;
                overlay.BeginAnimation(UIElement.OpacityProperty, fade);
            }
        }

        private static void Overlay_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border overlay)
            {
                var grid = FindParent<Grid>(overlay);
                if (grid == null) return;
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(grid); i++)
                {
                    if (VisualTreeHelper.GetChild(grid, i) is Border b && (b.Tag as string) == "open")
                    {
                        CloseMenu(b, overlay);
                        break;
                    }
                }
            }
        }

        private static T FindParent<T>(DependencyObject current) where T : DependencyObject
        {
            while (current != null)
            {
                if (current is T t) return t;
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }
    }
}
