using System.Data;
using System.Windows;
using System.Windows.Controls;
using WorkshopApp.Data;
using WorkshopApp.UI;

namespace WorkshopApp;

public sealed class AboutWindow : Window
{
    private readonly int _userId;
    private readonly string _name;
    private readonly bool _admin;
    private readonly TextBox _student = Ui.Input();
    private readonly TextBox _group = Ui.Input();
    public AboutWindow(int userId, string name, bool admin)
    {
        _userId = userId; _name = name; _admin = admin;
        Title = "Workshop Desk — О программе"; Width = 820; Height = 650; MinWidth = 700;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = Ui.Paper; FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
        Ui.FadeIn(this);
        var root = new DockPanel { Margin = new Thickness(26) };
        var footer = new StackPanel(); Ui.Footer(footer, name); DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
        var content = new StackPanel(); Ui.Header(content, "О программе и контакты", "Главная / О программе", name, Home);
        content.Children.Add(Ui.Card(new StackPanel
        {
            Children =
            {
                Ui.Text("Workshop Desk", 23, true, Ui.Navy),
                Ui.Text("Настольная система для учёта техники, ремонта и работы сервисной мастерской.", 14),
                Ui.Text("Стек: C# · WPF · SQLite. Пароли хранятся как PBKDF2-хэши с индивидуальной солью.", 13),
                Ui.Text("Цветовая схема: тёмно-синий задаёт ощущение надёжности и контраст для рабочих данных; бирюзовый выделяет действия и статусные акценты; светлый фон снижает зрительную нагрузку. Segoe UI выбран за хорошую читаемость интерфейса на Windows.", 13),
                Ui.Text("Демо-доступ: admin / admin123 (администратор), master / master123 (мастер). Смените демо-пароли перед реальной эксплуатацией.", 12, false, System.Windows.Media.Brushes.DimGray)
            }
        }));
        content.Children.Add(Ui.Text("Контактные данные студента / автора проекта", 18, true));
        content.Children.Add(Ui.Text("Укажите фактические ФИО и группу перед сдачей проекта.", 12, false, System.Windows.Media.Brushes.Gray));
        content.Children.Add(Ui.Text("ФИО", 12, true)); content.Children.Add(_student);
        content.Children.Add(Ui.Text("Группа", 12, true)); content.Children.Add(_group);
        var save = Ui.Button("Сохранить данные", Save, true); save.HorizontalAlignment = HorizontalAlignment.Left; content.Children.Add(save);
        LoadProfile();
        root.Children.Add(new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }); Content = root;
    }
    private void LoadProfile()
    {
        using var db = Database.Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT key,value FROM app_settings WHERE key IN ('student_name','student_group')";
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) { if (reader.GetString(0) == "student_name") _student.Text = reader.GetString(1); else _group.Text = reader.GetString(1); }
    }
    private void Save()
    {
        if (_student.Text.Trim().Length is < 3 or > 100 || _group.Text.Trim().Length is < 1 or > 30)
        { MessageBox.Show("Введите ФИО (3–100 символов) и группу (1–30 символов)."); return; }
        using var db = Database.Open();
        Database.Execute(db, "INSERT INTO app_settings(key,value) VALUES('student_name',$v) ON CONFLICT(key) DO UPDATE SET value=excluded.value", ("$v", _student.Text.Trim()));
        Database.Execute(db, "INSERT INTO app_settings(key,value) VALUES('student_group',$v) ON CONFLICT(key) DO UPDATE SET value=excluded.value", ("$v", _group.Text.Trim()));
        Database.Log(db, _userId, "Изменение контактов", _student.Text.Trim() + ", " + _group.Text.Trim());
        MessageBox.Show("Контактные данные сохранены.");
    }
    private void Home() { new MainWindow(_userId, _name, _admin).Show(); Close(); }
}
