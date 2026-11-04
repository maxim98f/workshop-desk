using System.Data;
using System.Windows;
using System.Windows.Controls;
using WorkshopApp.Data;
using WorkshopApp.UI;

namespace WorkshopApp;

public sealed class AdminWindow : Window
{
    private readonly int _userId;
    private readonly string _name;
    private readonly DataGrid _users = Ui.Grid();
    private readonly DataGrid _categories = Ui.Grid();
    private readonly DataGrid _logs = Ui.Grid();
    private readonly TextBox _logSearch = Ui.Input();

    public AdminWindow(int userId, string name, bool admin)
    {
        if (!admin) throw new UnauthorizedAccessException("Доступ к администрированию разрешён только администратору.");
        _userId = userId; _name = name;
        Title = "Workshop Desk — Администрирование"; Width = 1120; Height = 720; MinWidth = 900; MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = Ui.Paper;
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI"); Ui.FadeIn(this);
        var root = new DockPanel { Margin = new Thickness(26) };
        var footer = new StackPanel(); Ui.Footer(footer, name); DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
        var content = new StackPanel();
        Ui.Header(content, "Администрирование", "Главная / Администрирование", name, Home);
        var tabs = new TabControl { FontSize = 14, Height = 520 };
        var userTab = new TabItem { Header = "Пользователи" };
        var userPanel = new DockPanel { Margin = new Thickness(10) };
        var userButtons = new WrapPanel();
        userButtons.Children.Add(Ui.Button("＋ Создать пользователя", AddUser, true));
        userButtons.Children.Add(Ui.Button("Изменить", EditUser));
        userButtons.Children.Add(Ui.Button("Включить / отключить", ToggleUser));
        DockPanel.SetDock(userButtons, Dock.Bottom); userPanel.Children.Add(userButtons); userPanel.Children.Add(_users); userTab.Content = userPanel;
        var categoryTab = new TabItem { Header = "Справочник категорий" };
        var categoryPanel = new DockPanel { Margin = new Thickness(10) };
        var categoryButtons = new WrapPanel();
        categoryButtons.Children.Add(Ui.Button("＋ Добавить категорию", AddCategory, true));
        categoryButtons.Children.Add(Ui.Button("Удалить категорию", DeleteCategory));
        DockPanel.SetDock(categoryButtons, Dock.Bottom); categoryPanel.Children.Add(categoryButtons); categoryPanel.Children.Add(_categories); categoryTab.Content = categoryPanel;
        var logTab = new TabItem { Header = "Журнал действий" };
        var logPanel = new DockPanel { Margin = new Thickness(10) };
        var find = Ui.Button("Фильтр", LoadLogs, true); DockPanel.SetDock(find, Dock.Right);
        var searchRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) }; searchRow.Children.Add(find); searchRow.Children.Add(_logSearch);
        DockPanel.SetDock(searchRow, Dock.Top); logPanel.Children.Add(searchRow); logPanel.Children.Add(_logs); logTab.Content = logPanel;
        tabs.Items.Add(userTab); tabs.Items.Add(categoryTab); tabs.Items.Add(logTab); content.Children.Add(tabs); root.Children.Add(content); Content = root;
        _logSearch.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) LoadLogs(); };
        LoadUsers(); LoadCategories(); LoadLogs();
    }

    private void LoadUsers()
    {
        using var db = Database.Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT u.id AS ID,u.login AS Логин,u.full_name AS ФИО,r.name AS Роль,CASE u.active WHEN 1 THEN 'Активна' ELSE 'Отключена' END AS Состояние FROM users u JOIN roles r ON r.id=u.role_id ORDER BY u.id";
        var table = new DataTable(); using var reader = cmd.ExecuteReader(); table.Load(reader); _users.ItemsSource = table.DefaultView;
    }
    private void AddUser()
    {
        var form = FormDialog.Show(this, "Новый пользователь",
            new("login", "Логин"), new("name", "ФИО"),
            new("password", "Пароль (не менее 8 символов)", IsPassword: true),
            new("role", "Роль", "Мастер", ["Мастер", "Администратор"]));
        if (form is null) return;
        if (form["login"].Length is < 2 or > 40 || form["name"].Length is < 3 or > 100 || form["password"].Length is < 8 or > 128)
        { MessageBox.Show("Проверьте логин (2–40), ФИО (3–100) и пароль (8–128 символов)."); return; }
        try
        {
            using var db = Database.Open();
            Database.Execute(db, "INSERT INTO users(login,password_hash,full_name,role_id) VALUES($l,$p,$n,(SELECT id FROM roles WHERE name=$r))",
                ("$l", form["login"]), ("$p", Database.HashPassword(form["password"])), ("$n", form["name"]), ("$r", form["role"]));
            Database.Log(db, _userId, "Создание пользователя", form["login"]); LoadUsers();
        }
        catch (Exception ex) { MessageBox.Show("Не удалось создать пользователя: " + ex.Message); }
    }
    private void EditUser()
    {
        if (_users.SelectedItem is not DataRowView row) { MessageBox.Show("Выберите пользователя."); return; }
        var form = FormDialog.Show(this, "Изменить пользователя",
            new("name", "ФИО", row["ФИО"].ToString()!),
            new("role", "Роль", row["Роль"].ToString()!, ["Мастер", "Администратор"]),
            new("password", "Новый пароль (оставьте пустым, чтобы не менять)", IsPassword: true));
        if (form is null) return;
        if (form["name"].Length is < 3 or > 100 || (form["password"].Length > 0 && form["password"].Length < 8))
        { MessageBox.Show("Проверьте ФИО и пароль (не менее 8 символов)."); return; }
        var id = Convert.ToInt32(row["ID"]);
        using var db = Database.Open();
        if (form["password"].Length == 0)
            Database.Execute(db, "UPDATE users SET full_name=$n,role_id=(SELECT id FROM roles WHERE name=$r) WHERE id=$id",
                ("$n", form["name"]), ("$r", form["role"]), ("$id", id));
        else
            Database.Execute(db, "UPDATE users SET full_name=$n,role_id=(SELECT id FROM roles WHERE name=$r),password_hash=$p WHERE id=$id",
                ("$n", form["name"]), ("$r", form["role"]), ("$p", Database.HashPassword(form["password"])), ("$id", id));
        Database.Log(db, _userId, "Изменение пользователя", row["Логин"].ToString()!); LoadUsers();
    }
    private void ToggleUser()
    {
        if (_users.SelectedItem is not DataRowView row) { MessageBox.Show("Выберите пользователя."); return; }
        var id = Convert.ToInt32(row["ID"]);
        if (id == _userId) { MessageBox.Show("Нельзя отключить свою учётную запись."); return; }
        var active = row["Состояние"].ToString() == "Активна";
        if (MessageBox.Show($"{(active ? "Отключить" : "Включить")} пользователя {row["Логин"]}?", "Подтверждение", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        using var db = Database.Open(); Database.Execute(db, "UPDATE users SET active=$a WHERE id=$id", ("$a", active ? 0 : 1), ("$id", id));
        Database.Log(db, _userId, "Изменение доступа пользователя", row["Логин"].ToString()!); LoadUsers();
    }
    private void LoadCategories()
    {
        using var db = Database.Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT c.id AS ID,c.name AS Категория,COUNT(e.id) AS Оборудования FROM categories c LEFT JOIN equipment e ON e.category_id=c.id GROUP BY c.id ORDER BY c.name";
        var table = new DataTable(); using var reader = cmd.ExecuteReader(); table.Load(reader); _categories.ItemsSource = table.DefaultView;
    }
    private void AddCategory()
    {
        var form = FormDialog.Show(this, "Новая категория", new FieldSpec("name", "Название категории"));
        if (form is null) return;
        if (form["name"].Length is < 2 or > 60) { MessageBox.Show("Название должно содержать от 2 до 60 символов."); return; }
        try
        {
            using var db = Database.Open(); Database.Execute(db, "INSERT INTO categories(name) VALUES($n)", ("$n", form["name"]));
            Database.Log(db, _userId, "Добавление категории", form["name"]); LoadCategories();
        }
        catch (Exception ex) { MessageBox.Show("Не удалось добавить категорию: " + ex.Message); }
    }
    private void DeleteCategory()
    {
        if (_categories.SelectedItem is not DataRowView row) { MessageBox.Show("Выберите категорию."); return; }
        if (Convert.ToInt32(row["Оборудования"]) > 0) { MessageBox.Show("Нельзя удалить категорию, к которой привязано оборудование."); return; }
        if (MessageBox.Show($"Удалить категорию «{row["Категория"]}»?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        using var db = Database.Open(); Database.Execute(db, "DELETE FROM categories WHERE id=$id", ("$id", Convert.ToInt32(row["ID"])));
        Database.Log(db, _userId, "Удаление категории", row["Категория"].ToString()!); LoadCategories();
    }
    private void LoadLogs()
    {
        using var db = Database.Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT l.id AS ID,COALESCE(u.login,'Система') AS Пользователь,l.action AS Действие,l.details AS Подробности,l.created_at AS Дата
            FROM action_logs l LEFT JOIN users u ON u.id=l.user_id
            WHERE u.login LIKE $q OR l.action LIKE $q OR l.details LIKE $q ORDER BY l.id DESC LIMIT 500
            """;
        cmd.Parameters.AddWithValue("$q", "%" + _logSearch.Text.Trim() + "%");
        var table = new DataTable(); using var reader = cmd.ExecuteReader(); table.Load(reader); _logs.ItemsSource = table.DefaultView;
    }
    private void Home() { new MainWindow(_userId, _name, true).Show(); Close(); }
}
