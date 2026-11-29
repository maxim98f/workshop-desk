using Microsoft.Data.Sqlite;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using WorkshopApp.Data;
using WorkshopApp.UI;

namespace WorkshopApp;

public partial class MainWindow : Window
{
    private readonly int _userId;
    private readonly string _name;
    private readonly bool _admin;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(45) };
    private readonly List<(Ellipse Shape, double Speed)> _orbs = [];
    public MainWindow(int userId, string name, bool admin)
    {
        InitializeComponent();
        _userId = userId; _name = name; _admin = admin;
        Ui.FadeIn(this);
        BuildDashboard();
        BuildBackgroundAnimation();
    }

    private void BuildDashboard()
    {
        ContentPanel.Children.Clear();
        Ui.Header(ContentPanel, "Панель мастерской", "Главная", _name, () => { });

        var nav = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) };
        if (!_admin) nav.Children.Add(Ui.Button("▣  Оборудование", () => Open(new EquipmentWindow(_userId, _name, _admin)), true));
        if (!_admin) nav.Children.Add(Ui.Button("⚙  Заявки на ремонт", () => Open(new RequestsWindow(_userId, _name, _admin))));
        nav.Children.Add(Ui.Button("▤  Отчёты и резервная копия", () => Open(new ReportsWindow(_userId, _name, _admin))));
        if (_admin) nav.Children.Add(Ui.Button("♙  Администрирование", () => Open(new AdminWindow(_userId, _name, _admin))));
        nav.Children.Add(Ui.Button("ⓘ  О программе / Контакты", () => Open(new AboutWindow(_userId, _name, _admin))));
        nav.Children.Add(Ui.Button("Выйти", () => { new LoginWindow().Show(); Close(); }));
        ContentPanel.Children.Add(nav);

        var welcome = Ui.Card(new StackPanel
        {
            Children =
            {
                Ui.Text($"Добрый день, {_name}!", 25, true, Brushes.White),
                Ui.Text("Все процессы мастерской — в одном месте. Выберите раздел или найдите запись.", 14, false, Brushes.White)
            }
        });
        welcome.Background = new LinearGradientBrush(Color.FromRgb(29,45,57), Color.FromRgb(23,68,63), 15);
        welcome.Padding = new Thickness(24); welcome.Margin = new Thickness(6, 2, 6, 14);
        ContentPanel.Children.Add(welcome);

        using (var db = Database.Open())
        {
            var stats = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 10) };
            var cards = new[]
            {
                StatCard("Оборудование", Database.Scalar(db, "SELECT COUNT(*) FROM equipment").ToString(), "единиц на учёте"),
                StatCard("Активные заявки", Database.Scalar(db, "SELECT COUNT(*) FROM repair_requests WHERE status NOT IN ('Готова','Закрыта')").ToString(), "требуют внимания"),
                StatCard("Ожидают выдачи", Database.Scalar(db, "SELECT COUNT(*) FROM repair_requests WHERE status='Готова'").ToString(), "завершённых ремонтов")
            };
            for (var i = 0; i < cards.Length; i++)
            {
                Ui.FadeInElement(cards[i], i * 70);
                stats.Children.Add(cards[i]);
            }
            ContentPanel.Children.Add(stats);
        }

        var searchCard = new StackPanel();
        searchCard.Children.Add(Ui.Text("Сквозной поиск", 18, true));
        searchCard.Children.Add(Ui.Text("Поиск по названию техники или инвентарному номеру.", 12, false, Ui.Muted));
        var row = new DockPanel { Margin = new Thickness(0, 8, 0, 4) };
        var search = Ui.Input(hint: "Например, Lenovo или WS-2026001"); search.MinWidth = 250;
        var results = new ListBox { Height = 150, BorderThickness = new Thickness(0), Background = Ui.Surface, FontSize = 13 };
        var find = Ui.Button("Найти", () => Search(search.Text), true);
        DockPanel.SetDock(find, Dock.Right); row.Children.Add(find); row.Children.Add(search);
        searchCard.Children.Add(row);
        searchCard.Children.Add(results);
        search.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) Search(search.Text); };
        search.TextChanged += (_, _) => Search(search.Text);
        ContentPanel.Children.Add(Ui.Card(searchCard));
        FooterPanel.Children.Clear(); Ui.Footer(FooterPanel, _name);

        void Search(string term)
        {
            results.Items.Clear();
            if (string.IsNullOrWhiteSpace(term)) return;
            using var db = Database.Open(); using var cmd = db.CreateCommand();
            cmd.CommandText = """
                SELECT 'Оборудование · '||inventory_no||' · '||name FROM equipment
                WHERE name LIKE $prefix OR inventory_no LIKE $q
                UNION ALL
                SELECT 'Заявка №'||r.id||' · '||e.name||' · '||r.description FROM repair_requests r
                JOIN equipment e ON e.id=r.equipment_id
                WHERE e.name LIKE $prefix
                ORDER BY 1 LIMIT 30
                """;
            cmd.Parameters.AddWithValue("$q", "%" + term.Trim() + "%");
            cmd.Parameters.AddWithValue("$prefix", term.Trim() + "%");
            using var reader = cmd.ExecuteReader();
            while (reader.Read()) results.Items.Add(reader.GetString(0));
            if (results.Items.Count == 0) results.Items.Add("Совпадений не найдено");
        }
    }

    private static Border StatCard(string title, string value, string subtitle)
    {
        var p = new StackPanel();
        p.Children.Add(Ui.Text(title, 13, true, Ui.Ink));
        p.Children.Add(Ui.Text(value, 34, true, Ui.Teal));
        p.Children.Add(Ui.Text(subtitle, 11, false, Ui.Muted));
        return Ui.Card(p, new Thickness(6));
    }

    private void Open(Window next) { next.Show(); Close(); }
    private void BuildBackgroundAnimation()
    {
        for (int i = 0; i < 7; i++)
        {
            var size = 20 + i * 7;
            var orb = new Ellipse { Width = size, Height = size, Fill = new SolidColorBrush(i % 2 == 0 ? Color.FromRgb(28,128,121) : Color.FromRgb(37,59,80)) };
            _orbs.Add((orb, .18 + i * .06)); MotionCanvas.Children.Add(orb);
            Canvas.SetLeft(orb, i * 170); Canvas.SetTop(orb, 60 + i * 40);
        }
        _timer.Tick += (_, _) =>
        {
            foreach (var (shape, speed) in _orbs)
            {
                var x = Canvas.GetLeft(shape) + speed;
                if (x > ActualWidth + shape.Width) x = -shape.Width;
                Canvas.SetLeft(shape, x);
            }
        };
        Loaded += (_, _) => _timer.Start();
        Closed += (_, _) => _timer.Stop();
    }
}
