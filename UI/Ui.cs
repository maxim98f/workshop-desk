using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace WorkshopApp.UI;

public static class Ui
{
    public static readonly Brush Ink = Brush("#E5EDF2");
    public static readonly Brush Navy = Brush("#1A2B38");
    public static readonly Brush Teal = Brush("#42C6B3");
    public static readonly Brush Paper = Brush("#111A22");
    public static readonly Brush Surface = Brush("#1B2A36");
    public static readonly Brush Raised = Brush("#233441");
    public static readonly Brush Muted = Brush("#9DAFBA");
    public static readonly Brush Outline = Brush("#354A57");

    private static Brush Brush(string value) => new BrushConverter().ConvertFromString(value) as Brush ?? Brushes.Black;
    public static TextBlock Text(string text, double size = 14, bool bold = false, Brush? color = null) =>
        new() { Text = text, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Foreground = color ?? Ink, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    public static Button Button(string text, Action action, bool primary = false)
    {
        var b = new Button { Content = text, Margin = new Thickness(4), Padding = new Thickness(14, 9, 14, 9), FontSize = 13, FontWeight = FontWeights.SemiBold,
            Foreground = primary ? Brush("#09231F") : Ink, Background = primary ? Teal : Raised,
            BorderBrush = Outline, BorderThickness = new Thickness(1), Cursor = System.Windows.Input.Cursors.Hand,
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
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        var hover = new Trigger { Property = System.Windows.Controls.Button.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Control.OpacityProperty, .95));
        var down = new Trigger { Property = System.Windows.Controls.Button.IsPressedProperty, Value = true };
        down.Setters.Add(new Setter(Control.OpacityProperty, .86));
        style.Triggers.Add(hover); style.Triggers.Add(down);
        b.Style = style;
        var enter = new DoubleAnimation(1.018, TimeSpan.FromMilliseconds(150))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTargetProperty(enter, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleX)"));
        var enterY = new DoubleAnimation(1.018, TimeSpan.FromMilliseconds(150))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTargetProperty(enterY, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleY)"));
        var leave = new DoubleAnimation(1, TimeSpan.FromMilliseconds(170))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTargetProperty(leave, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleX)"));
        var leaveY = new DoubleAnimation(1, TimeSpan.FromMilliseconds(170))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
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
        Padding = new Thickness(8, 5, 8, 5), FontSize = 14, VerticalContentAlignment = VerticalAlignment.Center,
        Background = Raised, Foreground = Ink, BorderBrush = Outline, CaretBrush = Teal
    };

    public static DataGrid Grid()
    {
        var grid = new DataGrid { AutoGenerateColumns = true, IsReadOnly = true, CanUserSortColumns = true,
            CanUserAddRows = false, SelectionMode = DataGridSelectionMode.Single, HeadersVisibility = DataGridHeadersVisibility.Column,
            Background = Surface, Foreground = Ink, RowBackground = Surface, AlternatingRowBackground = Raised,
            HorizontalGridLinesBrush = Outline, VerticalGridLinesBrush = Outline,
            GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
            BorderBrush = Outline, BorderThickness = new Thickness(1), Margin = new Thickness(0, 8, 0, 8), FontSize = 13 };
        grid.ColumnHeaderStyle = new Style(typeof(DataGridColumnHeader));
        grid.ColumnHeaderStyle.Setters.Add(new Setter(Control.BackgroundProperty, Navy));
        grid.ColumnHeaderStyle.Setters.Add(new Setter(Control.ForegroundProperty, Ink));
        grid.ColumnHeaderStyle.Setters.Add(new Setter(Control.BorderBrushProperty, Outline));
        grid.ColumnHeaderStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 7, 8, 7)));
        grid.CellStyle = new Style(typeof(DataGridCell));
        grid.CellStyle.Setters.Add(new Setter(Control.ForegroundProperty, Ink));
        grid.CellStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(6, 4, 6, 4)));
        var selectedCell = new Trigger { Property = DataGridCell.IsSelectedProperty, Value = true };
        selectedCell.Setters.Add(new Setter(Control.BackgroundProperty, Brush("#245C58")));
        selectedCell.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.White));
        grid.CellStyle.Triggers.Add(selectedCell);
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
        Background = Surface, BorderBrush = Outline, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14),
        Padding = new Thickness(16), Margin = margin ?? new Thickness(7),
        Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 20, ShadowDepth = 2, Opacity = .16 },
        Child = child
    };

    public static void FadeIn(Window window)
    {
        window.Opacity = 0;
        window.Loaded += (_, _) =>
        {
            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(280));
            window.BeginAnimation(UIElement.OpacityProperty, fade);
            if (window.Content is UIElement content)
            {
                var transform = new TranslateTransform(0, 12);
                content.RenderTransform = transform;
                transform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(12, 0, TimeSpan.FromMilliseconds(320)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            }
        };
    }

    public static void FadeInElement(FrameworkElement element, int delayMilliseconds = 0)
    {
        var transform = new TranslateTransform(0, 7);
        element.Opacity = 0;
        element.RenderTransform = transform;
        element.Loaded += (_, _) =>
        {
            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260))
            {
                BeginTime = TimeSpan.FromMilliseconds(delayMilliseconds),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            element.BeginAnimation(UIElement.OpacityProperty, fade);
            transform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(7, 0, TimeSpan.FromMilliseconds(320))
            {
                BeginTime = TimeSpan.FromMilliseconds(delayMilliseconds),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
        };
    }

    public static void Header(Panel panel, string title, string breadcrumb, string user, Action home)
    {
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 14), LastChildFill = true };
        var labels = new StackPanel();
        if (breadcrumb.StartsWith("Главная / ", StringComparison.Ordinal))
        {
            var path = new StackPanel { Orientation = Orientation.Horizontal };
            var homeLink = new Button
            {
                Content = "Главная",
                Margin = new Thickness(0),
                Padding = new Thickness(0),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = Ink,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center
            };
            homeLink.Click += (_, _) => home();
            path.Children.Add(homeLink);
            path.Children.Add(Text(" / " + breadcrumb.Substring("Главная / ".Length), 11, true, Teal));
            labels.Children.Add(path);
        }
        else
        {
            labels.Children.Add(Text(breadcrumb, 11, true, Teal));
        }
        labels.Children.Add(Text(title, 23, true));
        DockPanel.SetDock(labels, Dock.Left); header.Children.Add(labels);
        panel.Children.Add(header);
    }

    public static void Footer(Panel panel, string user) =>
        panel.Children.Add(Text($"© Workshop Desk  •  {DateTime.Now:yyyy}     |     Пользователь: {user}", 11, false, Muted));
}
