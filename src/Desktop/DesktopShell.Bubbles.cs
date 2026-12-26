using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Animation;

namespace Shitie
{
    internal sealed partial class DesktopShell
    {
        private FrameworkElement anchor;
        private ContentControl bubble;

        private void WireBubbles()
        {
            bubble = Find<ContentControl>("Bubble");
            Window.SizeChanged += delegate { PositionBubble(); };
            bubble.SizeChanged += delegate { PositionBubble(); };
            Window.IsVisibleChanged += delegate { if (!Window.IsVisible) CloseBubble(); };
            Window.PreviewMouseDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (anchor == null || bubble.IsMouseOver || anchor.IsMouseOver) return;
                // 连续整理时，直接换到下一条，保留表单入口。
                if (bubbleKind == "organize" && e.OriginalSource is DependencyObject &&
                    ItemsControl.ContainerFromElement(History, (DependencyObject)e.OriginalSource) is ListBoxItem) return;
                CloseBubble();
            };
        }

        private void PositionBubble()
        {
            if (anchor == null) return;
            FrameworkElement canvas = (FrameworkElement)bubble.Parent;
            Point p = anchor.TranslatePoint(new Point(), canvas);
            bool top = bubbleKind == "settings";
            bool group = bubbleKind == "group-delete";
            double x = group ? p.X + anchor.ActualWidth + 10 : p.X + anchor.ActualWidth - bubble.ActualWidth;
            double y = top ? p.Y + anchor.ActualHeight + 9 : p.Y - bubble.ActualHeight - 10;
            if (group) y = p.Y;
            Canvas.SetLeft(bubble, Math.Max(12, Math.Min(x, canvas.ActualWidth - bubble.ActualWidth - 12)));
            Canvas.SetTop(bubble, Math.Max(10, Math.Min(y, canvas.ActualHeight - bubble.ActualHeight - 46)));
        }

        private void ShowBubble(string title, string kind, UIElement body, string target)
        {
            bubbleKind = kind;
            anchor = Find<FrameworkElement>(target);
            var root = new DockPanel();
            var header = new DockPanel { Margin = new Thickness(0,0,0,14) };
            var close = new Button { Content="×", ToolTip="关闭", Padding=new Thickness(7,0,7,0), FontSize=19 };
            close.Click += delegate { CloseBubble(); };
            DockPanel.SetDock(close, Dock.Right);
            header.Children.Add(close);
            header.Children.Add(new TextBlock { Text=title, FontSize=15, FontWeight=FontWeights.SemiBold,
                Foreground=Brushes.DarkSlateGray, VerticalAlignment=VerticalAlignment.Center, TextTrimming=TextTrimming.CharacterEllipsis });
            DockPanel.SetDock(header, Dock.Top);
            root.Children.Add(header);
            root.Children.Add(new ScrollViewer { Content=body, VerticalScrollBarVisibility=ScrollBarVisibility.Auto });
            bubble.Width = 306;
            bubble.MaxHeight = 334;
            bubble.Content = new Border {
                Child=root, Background=Brushes.White, BorderThickness=new Thickness(1),
                BorderBrush=new SolidColorBrush(Color.FromRgb(218,229,222)), CornerRadius=new CornerRadius(13),
                Padding=new Thickness(18,14,18,18),
                Effect=new DropShadowEffect { BlurRadius=20, ShadowDepth=4, Opacity=.15 }
            };
            bubble.Visibility = Visibility.Visible;
            bubble.UpdateLayout();
            PositionBubble();
            bubble.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.65,1,TimeSpan.FromMilliseconds(105)));
        }

        private void CloseBubble()
        {
            anchor=null;
            bubbleKind=null;
            organizingId=null;
            TagInput=null;
            bubble.Visibility=Visibility.Collapsed;
            bubble.Content=null;
        }
    }
}
