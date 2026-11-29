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
    private readonly DataGrid _equipment = Ui.Grid();
    private readonly TextBox _equipmentSearch = Ui.Input();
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
        var tabs = new TabControl { FontSize = 14, Height = 520, Background = Ui.Surface, BorderBrush = Ui.Outline };
        var tabStyle = new Style(typeof(TabItem));
        tabStyle.Setters.Add(new Setter(Control.BackgroundProperty, Ui.Raised));
        tabStyle.Setters.Add(new Setter(Control.ForegroundProperty, Ui.Ink));
        tabStyle.Setters.Add(new Setter(Control.BorderBrushProperty, Ui.Outline));
        tabStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(12, 7, 12, 7)));
        var selectedTab = new Trigger { Property = TabItem.IsSelectedProperty, Value = true };
        selectedTab.Setters.Add(new Setter(Control.BackgroundProperty, Ui.Teal));
        selectedTab.Setters.Add(new Setter(Control.ForegroundProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(9, 35, 31))));
        tabStyle.Triggers.Add(selectedTab);
        tabs.ItemContainerStyle = tabStyle;
        var userTab = new TabItem { Header = "Пользователи" };
        var userPanel = new DockPanel { Margin = new Thickness(10) };
        var userButtons = new WrapPanel();
        userButtons.Children.Add(Ui.Button("＋ Создать пользователя", AddUser, true));
        userButtons.Children.Add(Ui.Button("Изменить", EditUser));
        userButtons.Children.Add(Ui.Button("Включить / отключить", ToggleUser));
        DockPanel.SetDock(userButtons, Dock.Top); userPanel.Children.Add(userButtons); userPanel.Children.Add(_users); userTab.Content = userPanel;
        var categoryTab = new TabItem { Header = "Справочник категорий" };
        var categoryPanel = new DockPanel { Margin = new Thickness(10) };
        var categoryButtons = new WrapPanel();
        categoryButtons.Children.Add(Ui.Button("＋ Добавить категорию", AddCategory, true));
        categoryButtons.Children.Add(Ui.Button("Удалить категорию", DeleteCategory));
        DockPanel.SetDock(categoryButtons, Dock.Top); categoryPanel.Children.Add(categoryButtons); categoryPanel.Children.Add(_categories); categoryTab.Content = categoryPanel;
        var equipmentTab = new TabItem { Header = "Оборудование" };
        var equipmentPanel = new DockPanel { Margin = new Thickness(10) };
        var equipmentButtons = new WrapPanel();
        equipmentButtons.Children.Add(Ui.Button("＋ Добавить оборудование", AddEquipment, true));
        equipmentButtons.Children.Add(Ui.Button("Изменить", EditEquipment));
        equipmentButtons.Children.Add(Ui.Button("Удалить", DeleteEquipment));
        DockPanel.SetDock(equipmentButtons, Dock.Top);
        equipmentPanel.Children.Add(equipmentButtons);
        var equipmentSearchRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        var findEquipment = Ui.Button("Поиск", LoadEquipment, true);
        DockPanel.SetDock(findEquipment, Dock.Right);
        equipmentSearchRow.Children.Add(findEquipment);
        equipmentSearchRow.Children.Add(_equipmentSearch);
        DockPanel.SetDock(equipmentSearchRow, Dock.Top);
        equipmentPanel.Children.Add(equipmentSearchRow);
        equipmentPanel.Children.Add(_equipment);
        equipmentTab.Content = equipmentPanel;
        var logTab = new TabItem { Header = "Журнал действий" };
        var logPanel = new DockPanel { Margin = new Thickness(10) };
        var find = Ui.Button("Фильтр", LoadLogs, true); DockPanel.SetDock(find, Dock.Right);
        var searchRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) }; searchRow.Children.Add(find); searchRow.Children.Add(_logSearch);
        DockPanel.SetDock(searchRow, Dock.Top); logPanel.Children.Add(searchRow); logPanel.Children.Add(_logs); logTab.Content = logPanel;
        tabs.Items.Add(userTab); tabs.Items.Add(categoryTab); tabs.Items.Add(equipmentTab); tabs.Items.Add(logTab); content.Children.Add(tabs); root.Children.Add(content); Content = root;
        _logSearch.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) LoadLogs(); };
        _equipmentSearch.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) LoadEquipment(); };
        _equipmentSearch.TextChanged += (_, _) => LoadEquipment();
        LoadUsers(); LoadCategories(); LoadEquipment(); LoadLogs();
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
    private void LoadEquipment()
    {
        using var db = Database.Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT e.id AS ID,e.inventory_no AS Инвентарный_номер,e.name AS Оборудование,c.name AS Категория,
            e.owner AS Клиент,e.phone AS Телефон,e.received_at AS Принято,e.status AS Состояние,e.notes AS Примечание
            FROM equipment e JOIN categories c ON c.id=e.category_id
            WHERE e.inventory_no LIKE $q OR e.name LIKE $prefix OR e.owner LIKE $q OR e.phone LIKE $q
            ORDER BY e.id DESC
            """;
        cmd.Parameters.AddWithValue("$q", "%" + _equipmentSearch.Text.Trim() + "%");
        cmd.Parameters.AddWithValue("$prefix", _equipmentSearch.Text.Trim() + "%");
        var table = new DataTable(); using var reader = cmd.ExecuteReader(); table.Load(reader); _equipment.ItemsSource = table.DefaultView;
    }
    private void AddEquipment()
    {
        var form = FormDialog.Show(this, "Новое оборудование",
            new("inventory", "Инвентарный номер"), new("name", "Наименование"),
            new("category", "Категория", "Ноутбук", EquipmentCategories()),
            new("owner", "Клиент"), new("phone", "Телефон"),
            new("date", "Дата приёма", DateTime.Today.ToString("yyyy-MM-dd")),
            new("status", "Состояние", "На складе", ["На складе", "В ремонте", "Готово", "Выдано"]),
            new("notes", "Примечание"));
        if (form is null || !ValidAdminEquipment(form)) return;
        try
        {
            using var db = Database.Open();
            Database.Execute(db, "INSERT INTO equipment(inventory_no,name,category_id,owner,phone,received_at,status,notes) VALUES($i,$n,(SELECT id FROM categories WHERE name=$c),$o,$p,$d,$s,$x)",
                ("$i", form["inventory"]), ("$n", form["name"]), ("$c", form["category"]), ("$o", form["owner"]),
                ("$p", form["phone"]), ("$d", form["date"]), ("$s", form["status"]), ("$x", form["notes"]));
            Database.Log(db, _userId, "Добавление оборудования", form["inventory"]);
            LoadEquipment(); LoadCategories();
        }
        catch (Exception ex) { MessageBox.Show("Не удалось сохранить: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
    private void EditEquipment()
    {
        if (_equipment.SelectedItem is not DataRowView row) { MessageBox.Show("Выберите оборудование."); return; }
        var form = FormDialog.Show(this, "Изменить оборудование",
            new("inventory", "Инвентарный номер", row["Инвентарный_номер"].ToString()!),
            new("name", "Наименование", row["Оборудование"].ToString()!),
            new("category", "Категория", row["Категория"].ToString()!, EquipmentCategories()),
            new("owner", "Клиент", row["Клиент"].ToString()!), new("phone", "Телефон", row["Телефон"].ToString()!),
            new("date", "Дата приёма", row["Принято"].ToString()!),
            new("status", "Состояние", row["Состояние"].ToString()!, ["На складе", "В ремонте", "Готово", "Выдано"]),
            new("notes", "Примечание", row["Примечание"].ToString()!));
        if (form is null || !ValidAdminEquipment(form)) return;
        try
        {
            using var db = Database.Open();
            Database.Execute(db, """
                UPDATE equipment SET inventory_no=$i,name=$n,category_id=(SELECT id FROM categories WHERE name=$c),
                owner=$o,phone=$p,received_at=$d,status=$s,notes=$x WHERE id=$id
                """, ("$i", form["inventory"]), ("$n", form["name"]), ("$c", form["category"]),
                ("$o", form["owner"]), ("$p", form["phone"]), ("$d", form["date"]), ("$s", form["status"]),
                ("$x", form["notes"]), ("$id", Convert.ToInt32(row["ID"])));
            Database.Log(db, _userId, "Изменение оборудования", form["inventory"]); LoadEquipment();
        }
        catch (Exception ex) { MessageBox.Show("Не удалось изменить запись: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
    private void DeleteEquipment()
    {
        if (_equipment.SelectedItem is not DataRowView row) { MessageBox.Show("Выберите оборудование."); return; }
        if (MessageBox.Show($"Удалить «{row["Оборудование"]}»? Связанное заявками оборудование удалить нельзя.", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            using var db = Database.Open();
            Database.Execute(db, "DELETE FROM equipment WHERE id=$id", ("$id", Convert.ToInt32(row["ID"])));
            Database.Log(db, _userId, "Удаление оборудования", row["Инвентарный_номер"].ToString()!);
            LoadEquipment(); LoadCategories();
        }
        catch (Exception ex) { MessageBox.Show("Нельзя удалить: оборудование связано с заявками.\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
    private static string[] EquipmentCategories()
    {
        using var db = Database.Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT name FROM categories ORDER BY name";
        using var reader = cmd.ExecuteReader(); var values = new List<string>();
        while (reader.Read()) values.Add(reader.GetString(0));
        return values.ToArray();
    }
    private static bool ValidAdminEquipment(Dictionary<string, string> d)
    {
        if (d["inventory"].Length is < 2 or > 40 || d["name"].Length is < 2 or > 120 || d["owner"].Length is < 2 or > 100)
        { MessageBox.Show("Инвентарный номер, наименование или имя клиента заполнены некорректно."); return false; }
        if (d["phone"].Length > 30 || d["notes"].Length > 500 || !DateTime.TryParse(d["date"], out _))
        { MessageBox.Show("Проверьте телефон (до 30 символов), примечание (до 500) и дату."); return false; }
        return true;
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
