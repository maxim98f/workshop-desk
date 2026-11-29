using System.Data;
using System.Globalization;
using System.Windows;
using WorkshopApp.Data;
using WorkshopApp.UI;

namespace WorkshopApp;

public sealed class RequestsWindow : DataScreen
{
    public RequestsWindow(int userId, string userName, bool admin) : base(userId, userName, admin, "Заявки на ремонт", "Главная / Заявки")
    {
        if (admin) throw new UnauthorizedAccessException("Доступ к заявкам разрешён только мастеру.");
        AddActions(
            Ui.Button("＋ Новая заявка", Add, true),
            Ui.Button("Изменить стадию", ChangeStatus),
            Ui.Button("Изменить выбранную", Edit),
            Ui.Button("Удалить выбранную", Delete));
        Reload();
        Table.FrozenColumnCount = 2;
    }
    protected override void Reload()
    {
        using var db = Database.Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT r.id AS №,r.status AS Стадия,e.inventory_no AS Инвентарный_номер,
            e.name AS Оборудование,r.description AS Неисправность,r.priority AS Приоритет,
            COALESCE(u.full_name,'Не назначен') AS Мастер,r.created_at AS Создана,
            COALESCE(r.completed_at,'') AS Завершена,r.cost AS Стоимость
            FROM repair_requests r JOIN equipment e ON e.id=r.equipment_id
            LEFT JOIN users u ON u.id=r.assigned_to
            WHERE e.name LIKE $q OR e.inventory_no LIKE $q OR r.description LIKE $q OR r.status LIKE $q OR r.priority LIKE $q
            ORDER BY r.id DESC
            """;
        cmd.Parameters.AddWithValue("$q", "%" + SearchTerm + "%");
        var table = new DataTable(); using var reader = cmd.ExecuteReader(); table.Load(reader); Bind(table);
    }
    private void Add()
    {
        var equipment = EquipmentList();
        if (equipment.Length == 0) { MessageBox.Show("Сначала добавьте оборудование."); return; }
        var form = FormDialog.Show(this, "Новая заявка",
            new("equipment", "Оборудование", equipment[0], equipment),
            new("description", "Описание неисправности"), new("status", "Статус", "Новая", ["Новая", "В работе", "Ожидает запчасть", "Готова", "Закрыта"]),
            new("priority", "Приоритет", "Обычный", ["Обычный", "Срочный"]), new("cost", "Стоимость ремонта", "0"));
        if (form is null || !Valid(form)) return;
        try
        {
            using var db = Database.Open();
            var equipmentId = int.Parse(form["equipment"].Split(" · ")[0], CultureInfo.InvariantCulture);
            Database.Execute(db, "INSERT INTO repair_requests(equipment_id,assigned_to,description,status,priority,created_at,cost) VALUES($e,$u,$d,$s,$p,$t,$c)",
                ("$e", equipmentId), ("$u", UserId), ("$d", form["description"]), ("$s", form["status"]), ("$p", form["priority"]),
                ("$t", DateTime.Today.ToString("yyyy-MM-dd")), ("$c", decimal.Parse(form["cost"], CultureInfo.InvariantCulture)));
            Database.Log(db, UserId, "Создание заявки", form["description"]); Reload();
        }
        catch (Exception ex) { MessageBox.Show("Не удалось создать заявку: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
    private void Edit()
    {
        if (Table.SelectedItem is not DataRowView row) { MessageBox.Show("Выберите заявку."); return; }
        var current = row["Стадия"].ToString()!;
        var form = FormDialog.Show(this, "Изменить заявку",
            new("description", "Описание неисправности", row["Неисправность"].ToString()!),
            new("status", "Статус", current, ["Новая", "В работе", "Ожидает запчасть", "Готова", "Закрыта"]),
            new("priority", "Приоритет", row["Приоритет"].ToString()!, ["Обычный", "Срочный"]),
            new("cost", "Стоимость ремонта", Convert.ToDecimal(row["Стоимость"]).ToString(CultureInfo.InvariantCulture)));
        if (form is null || !Valid(form)) return;
        try
        {
            using var db = Database.Open();
            var completed = form["status"] is "Готова" or "Закрыта" ? DateTime.Today.ToString("yyyy-MM-dd") : null;
            Database.Execute(db, "UPDATE repair_requests SET description=$d,status=$s,priority=$p,cost=$c,completed_at=$t WHERE id=$id",
                ("$d", form["description"]), ("$s", form["status"]), ("$p", form["priority"]),
                ("$c", decimal.Parse(form["cost"], CultureInfo.InvariantCulture)), ("$t", completed), ("$id", Convert.ToInt32(row["№"])));
            Database.Log(db, UserId, "Изменение заявки", $"№{row["№"]}: {form["status"]}"); Reload();
        }
        catch (Exception ex) { MessageBox.Show("Не удалось изменить заявку: " + ex.Message); }
    }
    private void ChangeStatus()
    {
        if (Table.SelectedItem is not DataRowView row) { MessageBox.Show("Выберите заявку."); return; }
        var current = row["Стадия"].ToString()!;
        var form = FormDialog.Show(this, $"Стадия заявки №{row["№"]}",
            new FieldSpec("status", "Стадия ремонта", current, ["Новая", "В работе", "Ожидает запчасть", "Готова", "Закрыта"]));
        if (form is null) return;
        try
        {
            using var db = Database.Open();
            var completed = form["status"] is "Готова" or "Закрыта" ? DateTime.Today.ToString("yyyy-MM-dd") : null;
            Database.Execute(db, "UPDATE repair_requests SET status=$s,completed_at=$t WHERE id=$id",
                ("$s", form["status"]), ("$t", completed), ("$id", Convert.ToInt32(row["№"])));
            Database.Log(db, UserId, "Изменение стадии заявки", $"№{row["№"]}: {current} -> {form["status"]}");
            Reload();
        }
        catch (Exception ex) { MessageBox.Show("Не удалось изменить стадию заявки: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
    private void Delete()
    {
        if (!IsAdmin) { MessageBox.Show("Удалять заявки может только администратор."); return; }
        if (Table.SelectedItem is not DataRowView row) { MessageBox.Show("Выберите заявку."); return; }
        if (MessageBox.Show($"Удалить заявку №{row["№"]}?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        using var db = Database.Open(); Database.Execute(db, "DELETE FROM repair_requests WHERE id=$id", ("$id", Convert.ToInt32(row["№"])));
        Database.Log(db, UserId, "Удаление заявки", $"№{row["№"]}"); Reload();
    }
    private static bool Valid(Dictionary<string, string> d)
    {
        if (d["description"].Length is < 3 or > 500) { MessageBox.Show("Описание должно содержать от 3 до 500 символов."); return false; }
        if (!decimal.TryParse(d["cost"], NumberStyles.Number, CultureInfo.InvariantCulture, out var cost) || cost < 0 || cost > 10_000_000)
        { MessageBox.Show("Стоимость должна быть числом от 0 до 10 000 000 (разделитель дробной части — точка)."); return false; }
        return true;
    }
    private static string[] EquipmentList()
    {
        using var db = Database.Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT id||' · '||inventory_no||' · '||name FROM equipment ORDER BY name";
        using var r = cmd.ExecuteReader(); var values = new List<string>(); while (r.Read()) values.Add(r.GetString(0)); return values.ToArray();
    }
}
