using System.Windows;
using System.Windows.Controls;
using WorkshopApp.UI;

namespace WorkshopApp.UI;

public sealed record FieldSpec(string Name, string Label, string Value = "", string[]? Options = null, bool IsPassword = false);

public static class FormDialog
{
    public static Dictionary<string, string>? Show(Window owner, string title, params FieldSpec[] fields)
    {
        var dialog = new Window
        {
            Title = title, Owner = owner, Width = 480, Height = Math.Min(760, 190 + fields.Length * 74),
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize,
            Background = Ui.Paper, FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
        };
        var stack = new StackPanel { Margin = new Thickness(22) };
        stack.Children.Add(Ui.Text(title, 20, true));
        var controls = new Dictionary<string, Control>();
        foreach (var field in fields)
        {
            stack.Children.Add(Ui.Text(field.Label, 12, true));
            Control control;
            if (field.IsPassword)
            {
                var password = new PasswordBox { Height = 36, Margin = new Thickness(3), Padding = new Thickness(8, 5, 8, 5), FontSize = 14 };
                password.Password = field.Value;
                control = password;
            }
            else if (field.Options is { Length: > 0 } options)
            {
                var combo = new ComboBox { ItemsSource = options, Height = 34, Margin = new Thickness(3), FontSize = 14 };
                combo.SelectedItem = options.Contains(field.Value) ? field.Value : options[0];
                control = combo;
            }
            else control = Ui.Input(field.Value, field.Label);
            controls[field.Name] = control;
            stack.Children.Add(control);
        }
        var result = new Dictionary<string, string>();
        var buttons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        buttons.Children.Add(Ui.Button("Отмена", () => { dialog.DialogResult = false; }));
        buttons.Children.Add(Ui.Button("Сохранить", () =>
        {
            foreach (var (key, control) in controls)
                result[key] = control switch { TextBox text => text.Text.Trim(), PasswordBox password => password.Password, ComboBox combo => combo.SelectedItem?.ToString() ?? "", _ => "" };
            dialog.DialogResult = true;
        }, true));
        stack.Children.Add(buttons);
        dialog.Content = new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        return dialog.ShowDialog() == true ? result : null;
    }
}
