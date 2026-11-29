using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WorkshopApp.UI;

namespace WorkshopApp.UI;

public abstract class DataScreen : Window
{
    protected readonly int UserId;
    protected readonly string UserName;
    protected readonly bool IsAdmin;
    protected readonly DataGrid Table = Ui.Grid();
    protected readonly TextBox SearchBox = Ui.Input();
    protected readonly StackPanel PageContent = new();
    protected string SearchTerm => SearchBox.Text.Trim();

    protected DataScreen(int userId, string userName, bool admin, string title, string breadcrumb)
    {
        UserId = userId; UserName = userName; IsAdmin = admin;
        Title = $"Workshop Desk — {title}"; Width = 1120; Height = 720; MinWidth = 900; MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = Ui.Paper;
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
        Ui.FadeIn(this);
        var root = new DockPanel { Margin = new Thickness(26) };
        var footer = new StackPanel(); Ui.Footer(footer, userName);
        DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
        Ui.Header(PageContent, title, breadcrumb, userName, ReturnHome);
        var searchRow = new DockPanel { Margin = new Thickness(0, 2, 0, 8) };
        var find = Ui.Button("Поиск", Reload, true); DockPanel.SetDock(find, Dock.Right); searchRow.Children.Add(find);
        SearchBox.ToolTip = "Введите фрагмент для фильтрации; нажмите Enter";
        SearchBox.KeyDown += (_, e) => { if (e.Key == Key.Enter) Reload(); };
        SearchBox.TextChanged += (_, _) => Reload();
        searchRow.Children.Add(SearchBox); PageContent.Children.Add(searchRow);
        Table.Height = 430;
        PageContent.Children.Add(Table);
        root.Children.Add(PageContent);
        Content = root;
    }

    protected void AddActions(params Button[] buttons)
    {
        var actions = new WrapPanel { Margin = new Thickness(0, 4, 0, 4) };
        foreach (var button in buttons) actions.Children.Add(button);
        PageContent.Children.Insert(1, actions);
    }
    protected void Bind(DataTable data) => Table.ItemsSource = data.DefaultView;
    protected abstract void Reload();
    protected void ReturnHome()
    {
        new MainWindow(UserId, UserName, IsAdmin).Show(); Close();
    }
}
