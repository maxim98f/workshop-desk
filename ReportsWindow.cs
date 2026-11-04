using System.Data;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.Win32;
using WorkshopApp.Data;
using WorkshopApp.UI;

namespace WorkshopApp;

public sealed class ReportsWindow : Window
{
    private readonly int _userId;
    private readonly string _name;
    private readonly bool _admin;
    private readonly DataGrid _preview = Ui.Grid();
    public ReportsWindow(int userId, string name, bool admin)
    {
        _userId = userId; _name = name; _admin = admin;
        Title = "Workshop Desk — Отчёты"; Width = 1100; Height = 700; MinWidth = 900; MinHeight = 580;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = Ui.Paper; FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
        Ui.FadeIn(this);
        var root = new DockPanel { Margin = new Thickness(26) };
        var footer = new StackPanel(); Ui.Footer(footer, name); DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
        var content = new StackPanel();
        Ui.Header(content, "Отчёты и резервное копирование", "Главная / Отчёты", name, Home);
        content.Children.Add(Ui.Text("Сформируйте таблицу для просмотра, выгрузите её в CSV или сохраните резервную копию базы SQLite.", 13, false, Brushes.Gray));
        var actions = new WrapPanel { Margin = new Thickness(0, 12, 0, 8) };
        actions.Children.Add(Ui.Button("Отчёт: оборудование", () => ShowReport(EquipmentReport()), true));
        actions.Children.Add(Ui.Button("Отчёт: заявки по статусам", () => ShowReport(RequestReport())));
        actions.Children.Add(Ui.Button("Экспорт текущего отчёта в CSV", ExportCsv));
        actions.Children.Add(Ui.Button("Создать резервную копию БД", BackupDatabase));
        content.Children.Add(actions);
        _preview.Height = 430;
        content.Children.Add(_preview); root.Children.Add(content); Content = root;
        ShowReport(EquipmentReport());
    }
    private DataTable EquipmentReport()
    {
        using var db = Database.Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT e.inventory_no AS Инвентарный_номер,e.name AS Оборудование,c.name AS Категория,
            e.owner AS Клиент,e.phone AS Телефон,e.received_at AS Дата_приёма,e.status AS Состояние
            FROM equipment e JOIN categories c ON c.id=e.category_id ORDER BY c.name,e.name
            """;
        var table = new DataTable(); using var reader = cmd.ExecuteReader(); table.Load(reader); return table;
    }
    private DataTable RequestReport()
    {
        using var db = Database.Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT r.status AS Статус,COUNT(*) AS Количество,ROUND(SUM(r.cost),2) AS Общая_стоимость,
            ROUND(AVG(r.cost),2) AS Средняя_стоимость FROM repair_requests r GROUP BY r.status
            UNION ALL SELECT 'ИТОГО',COUNT(*),ROUND(SUM(cost),2),ROUND(AVG(cost),2) FROM repair_requests
            """;
        var table = new DataTable(); using var reader = cmd.ExecuteReader(); table.Load(reader); return table;
    }
    private DataTable? _currentReport;
    private void ShowReport(DataTable table) { _currentReport = table; _preview.ItemsSource = table.DefaultView; }
    private void ExportCsv()
    {
        if (_currentReport is null || _currentReport.Rows.Count == 0) { MessageBox.Show("Нет данных для экспорта."); return; }
        var dialog = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = $"workshop-report-{DateTime.Now:yyyyMMdd-HHmm}.csv" };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            var builder = new StringBuilder();
            builder.AppendLine(string.Join(";", _currentReport.Columns.Cast<DataColumn>().Select(c => Csv(c.ColumnName))));
            foreach (DataRow row in _currentReport.Rows)
                builder.AppendLine(string.Join(";", row.ItemArray.Select(value => Csv(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? ""))));
            File.WriteAllText(dialog.FileName, builder.ToString(), new UTF8Encoding(true));
            using var db = Database.Open(); Database.Log(db, _userId, "Экспорт CSV", Path.GetFileName(dialog.FileName));
            MessageBox.Show("Отчёт сохранён:\n" + dialog.FileName, "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { MessageBox.Show("Не удалось сохранить CSV: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
    private static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
    private void BackupDatabase()
    {
        var dialog = new SaveFileDialog { Filter = "База SQLite (*.db)|*.db", FileName = $"workshop-backup-{DateTime.Now:yyyyMMdd-HHmm}.db" };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            using (var source = Database.Open())
            using (var destination = new SqliteConnection($"Data Source={dialog.FileName}"))
            {
                destination.Open();
                source.BackupDatabase(destination);
            }
            using var db = Database.Open(); Database.Log(db, _userId, "Резервное копирование", Path.GetFileName(dialog.FileName));
            MessageBox.Show("Резервная копия создана:\n" + dialog.FileName, "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { MessageBox.Show("Не удалось создать копию: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
    private void Home() { new MainWindow(_userId, _name, _admin).Show(); Close(); }
}
