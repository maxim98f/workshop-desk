using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace WorkshopApp.UI;

public static class Ui
{
    public static readonly Brush Ink = Brush("#182838");
    public static readonly Brush Navy = Brush("#203B55");
    public static readonly Brush Teal = Brush("#149B91");
    public static readonly Brush Paper = Brush("#F3F7F8");

    private static Brush Brush(string value) => new BrushConverter().ConvertFromString(value) as Brush ?? Brushes.Black;
    public static TextBlock Text(string text, double size = 14, bool bold = false, Brush? color = null) =>
        new() { Text = text, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Foreground = color ?? Ink, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    public static Button Button(string text, Action action, bool primary = false)
    {
        var b = new Button { Content = text, Margin = new Thickness(4), Padding = new Thickness(14, 9, 14, 9), FontSize = 13, FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White, Background = primary ? Teal : Navy, BorderThickness = new Thickness(0), Cursor = System.Windows.Input.Cursors.Hand,
        };
        AnimateButton(b);
        b.Click += (_, _) => action();
        return b;
    }

    public static void AnimateButton(Button b)
    {
        b.Cursor = System.Windows.Input.Cursors.Hand;
        b.RenderTransform = new ScaleTransform(1, 1);
        b.RenderTransformOrigin = new Point(.5, .5);
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        var hover = new Trigger { Property = System.Windows.Controls.Button.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Control.OpacityProperty, .88));
        var down = new Trigger { Property = System.Windows.Controls.Button.IsPressedProperty, Value = true };
        down.Setters.Add(new Setter(Control.OpacityProperty, .72));
        style.Triggers.Add(hover); style.Triggers.Add(down);
        b.Style = style;
        var enter = new DoubleAnimation(1.045, TimeSpan.FromMilliseconds(120));
        Storyboard.SetTargetProperty(enter, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleX)"));
        var enterY = new DoubleAnimation(1.045, TimeSpan.FromMilliseconds(120));
        Storyboard.SetTargetProperty(enterY, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleY)"));
        var leave = new DoubleAnimation(1, TimeSpan.FromMilliseconds(120));
        Storyboard.SetTargetProperty(leave, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleX)"));
        var leaveY = new DoubleAnimation(1, TimeSpan.FromMilliseconds(120));
        Storyboard.SetTargetProperty(leaveY, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleY)"));
        var enterStory = new Storyboard(); enterStory.Children.Add(enter); enterStory.Children.Add(enterY);
        var leaveStory = new Storyboard(); leaveStory.Children.Add(leave); leaveStory.Children.Add(leaveY);
        var enterTrigger = new EventTrigger(System.Windows.Input.Mouse.MouseEnterEvent); enterTrigger.Actions.Add(new BeginStoryboard { Storyboard = enterStory });
        var leaveTrigger = new EventTrigger(System.Windows.Input.Mouse.MouseLeaveEvent); leaveTrigger.Actions.Add(new BeginStoryboard { Storyboard = leaveStory });
        b.Triggers.Add(enterTrigger); b.Triggers.Add(leaveTrigger);
    }

    public static TextBox Input(string? value = null, string? hint = null) => new()
    {
        Text = value ?? "", ToolTip = hint, Height = 36, Margin = new Thickness(3),
        Padding = new Thickness(8, 5, 8, 5), FontSize = 14, VerticalContentAlignment = VerticalAlignment.Center
    };

    public static DataGrid Grid()
    {
        var grid = new DataGrid { AutoGenerateColumns = true, IsReadOnly = true, CanUserSortColumns = true,
            CanUserAddRows = false, SelectionMode = DataGridSelectionMode.Single, HeadersVisibility = DataGridHeadersVisibility.Column,
            RowBackground = Brushes.White, AlternatingRowBackground = Brush("#F1F7F7"), GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
            BorderThickness = new Thickness(0), Margin = new Thickness(0, 8, 0, 8), FontSize = 13 };
        grid.AutoGeneratingColumn += (_, e) =>
        {
            if (e.PropertyName is "Инвентарный_номер" or "№" or "Логин" && e.Column is DataGridTextColumn textColumn)
            {
                var style = new Style(typeof(TextBlock));
                style.Setters.Add(new Setter(TextBlock.FontFamilyProperty, new FontFamily("Consolas")));
                textColumn.ElementStyle = style;
            }
        };
        return grid;
    }

    public static Border Card(UIElement child, Thickness? margin = null) => new()
    {
        Background = Brushes.White, CornerRadius = new CornerRadius(12),
        Padding = new Thickness(16), Margin = margin ?? new Thickness(7),
        Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 14, ShadowDepth = 2, Opacity = .08 },
        Child = child
    };

    public static void FadeIn(Window window)
    {
        window.Opacity = 0;
        var transform = new TranslateTransform(0, 12);
        window.RenderTransform = transform;
        window.Loaded += (_, _) =>
        {
            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(280));
            window.BeginAnimation(UIElement.OpacityProperty, fade);
            transform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(12, 0, TimeSpan.FromMilliseconds(320)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        };
    }

    public static void Header(Panel panel, string title, string breadcrumb, string user, Action home)
    {
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 14), LastChildFill = true };
        var back = Button("⌂ Главная", home);
        DockPanel.SetDock(back, Dock.Right); header.Children.Add(back);
        var labels = new StackPanel();
        labels.Children.Add(Text("WORKSHOP DESK    /    " + breadcrumb, 11, true, Teal));
        labels.Children.Add(Text(title, 23, true));
        DockPanel.SetDock(labels, Dock.Left); header.Children.Add(labels);
        panel.Children.Add(header);
    }

    public static void Footer(Panel panel, string user) =>
        panel.Children.Add(Text($"© Workshop Desk  •  {DateTime.Now:yyyy}     |     Пользователь: {user}", 11, false, Brush("#71818C")));
}
