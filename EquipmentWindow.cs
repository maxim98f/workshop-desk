using System.Data;
using System.Windows;
using WorkshopApp.Data;
using WorkshopApp.UI;

namespace WorkshopApp;

public sealed class EquipmentWindow : DataScreen
{
    public EquipmentWindow(int userId, string userName, bool admin) : base(userId, userName, admin, "Оборудование", "Главная / Оборудование")
    {
        AddActions(
            Ui.Button("＋ Добавить", Add, true),
            Ui.Button("Изменить выбранное", Edit),
            Ui.Button("Удалить выбранное", Delete));
        Reload();
    }
    protected override void Reload()
    {
        using var db = Database.Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT e.id AS ID,e.inventory_no AS Инвентарный_номер,e.name AS Оборудование,c.name AS Категория,
            e.owner AS Клиент,e.phone AS Телефон,e.received_at AS Принято,e.status AS Состояние,e.notes AS Примечание
            FROM equipment e JOIN categories c ON c.id=e.category_id
            WHERE e.inventory_no LIKE $q OR e.name LIKE $prefix OR e.owner LIKE $q OR e.phone LIKE $q
            ORDER BY e.id DESC
            """;
        cmd.Parameters.AddWithValue("$q", "%" + SearchTerm + "%");
        cmd.Parameters.AddWithValue("$prefix", SearchTerm + "%");
        var table = new DataTable(); using var reader = cmd.ExecuteReader(); table.Load(reader); Bind(table);
    }
    private void Add()
    {
        var form = FormDialog.Show(this, "Новое оборудование",
            new("inventory", "Инвентарный номер"), new("name", "Наименование"),
            new("category", "Категория", "Ноутбук", Categories()), new("owner", "Клиент"),
            new("phone", "Телефон"), new("date", "Дата приёма", DateTime.Today.ToString("yyyy-MM-dd")),
            new("status", "Состояние", "На складе", ["На складе", "В ремонте", "Готово", "Выдано"]),
            new("notes", "Примечание"));
        if (form is null || !ValidEquipment(form)) return;
        try
        {
            using var db = Database.Open();
            Database.Execute(db, "INSERT INTO equipment(inventory_no,name,category_id,owner,phone,received_at,status,notes) VALUES($i,$n,(SELECT id FROM categories WHERE name=$c),$o,$p,$d,$s,$x)",
                ("$i", form["inventory"]), ("$n", form["name"]), ("$c", form["category"]), ("$o", form["owner"]),
                ("$p", form["phone"]), ("$d", form["date"]), ("$s", form["status"]), ("$x", form["notes"]));
            Database.Log(db, UserId, "Добавление оборудования", form["inventory"]); Reload();
        }
        catch (Exception ex) { MessageBox.Show("Не удалось сохранить: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
    private void Edit()
    {
        if (Selected() is not { } row) return;
        var form = FormDialog.Show(this, "Изменить оборудование",
            new("inventory", "Инвентарный номер", row["Инвентарный_номер"].ToString()!),
            new("name", "Наименование", row["Оборудование"].ToString()!),
            new("category", "Категория", row["Категория"].ToString()!, Categories()),
            new("owner", "Клиент", row["Клиент"].ToString()!), new("phone", "Телефон", row["Телефон"].ToString()!),
            new("date", "Дата приёма", row["Принято"].ToString()!),
            new("status", "Состояние", row["Состояние"].ToString()!, ["На складе", "В ремонте", "Готово", "Выдано"]),
            new("notes", "Примечание", row["Примечание"].ToString()!));
        if (form is null || !ValidEquipment(form)) return;
        try
        {
            using var db = Database.Open();
            Database.Execute(db, """
                UPDATE equipment SET inventory_no=$i,name=$n,category_id=(SELECT id FROM categories WHERE name=$c),
                owner=$o,phone=$p,received_at=$d,status=$s,notes=$x WHERE id=$id
                """, ("$i", form["inventory"]), ("$n", form["name"]), ("$c", form["category"]),
                ("$o", form["owner"]), ("$p", form["phone"]), ("$d", form["date"]), ("$s", form["status"]),
                ("$x", form["notes"]), ("$id", Convert.ToInt32(row["ID"])));
            Database.Log(db, UserId, "Изменение оборудования", form["inventory"]); Reload();
        }
        catch (Exception ex) { MessageBox.Show("Не удалось изменить запись: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
    private void Delete()
    {
        if (!IsAdmin) { MessageBox.Show("Удалять оборудование может только администратор."); return; }
        if (Selected() is not { } row) return;
        if (MessageBox.Show($"Удалить «{row["Оборудование"]}»? Заявки с оборудованием удалить нельзя.", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            using var db = Database.Open(); Database.Execute(db, "DELETE FROM equipment WHERE id=$id", ("$id", Convert.ToInt32(row["ID"])));
            Database.Log(db, UserId, "Удаление оборудования", row["Инвентарный_номер"].ToString()!); Reload();
        }
        catch (Exception ex) { MessageBox.Show("Нельзя удалить: связанное оборудование уже есть в заявках.\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
    private DataRowView? Selected() => Table.SelectedItem as DataRowView;
    private static bool ValidEquipment(Dictionary<string, string> d)
    {
        if (d["inventory"].Length is < 2 or > 40 || d["name"].Length is < 2 or > 120 || d["owner"].Length is < 2 or > 100)
        { MessageBox.Show("Инвентарный номер, наименование или имя клиента заполнены некорректно."); return false; }
        if (d["phone"].Length > 30 || d["notes"].Length > 500 || !DateTime.TryParse(d["date"], out _))
        { MessageBox.Show("Проверьте телефон (до 30 символов), примечание (до 500) и дату."); return false; }
        return true;
    }
    private static string[] Categories()
    {
        using var db = Database.Open(); using var cmd = db.CreateCommand(); cmd.CommandText = "SELECT name FROM categories ORDER BY name";
        using var r = cmd.ExecuteReader(); var values = new List<string>(); while (r.Read()) values.Add(r.GetString(0)); return values.ToArray();
    }
}
