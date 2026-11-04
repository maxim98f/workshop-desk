using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.IO;

namespace WorkshopApp.Data;

public static class Database
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WorkshopDesk");
    public static string FilePath => Path.Combine(Folder, "workshop.db");
    public static SqliteConnection Open()
    {
        Directory.CreateDirectory(Folder);
        var connection = new SqliteConnection($"Data Source={FilePath}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys=ON; PRAGMA journal_mode=WAL;";
        command.ExecuteNonQuery();
        return connection;
    }

    public static void Initialize()
    {
        using var db = Open();
        using var command = db.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS roles(id INTEGER PRIMARY KEY, name TEXT UNIQUE NOT NULL);
            CREATE TABLE IF NOT EXISTS users(
                id INTEGER PRIMARY KEY AUTOINCREMENT, login TEXT UNIQUE NOT NULL,
                password_hash TEXT NOT NULL, full_name TEXT NOT NULL,
                role_id INTEGER NOT NULL REFERENCES roles(id), active INTEGER NOT NULL DEFAULT 1);
            CREATE TABLE IF NOT EXISTS categories(
                id INTEGER PRIMARY KEY AUTOINCREMENT, name TEXT UNIQUE NOT NULL);
            CREATE TABLE IF NOT EXISTS equipment(
                id INTEGER PRIMARY KEY AUTOINCREMENT, inventory_no TEXT UNIQUE NOT NULL,
                name TEXT NOT NULL, category_id INTEGER NOT NULL REFERENCES categories(id),
                owner TEXT NOT NULL, phone TEXT NOT NULL, received_at TEXT NOT NULL,
                status TEXT NOT NULL DEFAULT 'На складе', notes TEXT NOT NULL DEFAULT '');
            CREATE TABLE IF NOT EXISTS repair_requests(
                id INTEGER PRIMARY KEY AUTOINCREMENT, equipment_id INTEGER NOT NULL REFERENCES equipment(id),
                assigned_to INTEGER REFERENCES users(id), description TEXT NOT NULL,
                status TEXT NOT NULL DEFAULT 'Новая', priority TEXT NOT NULL DEFAULT 'Обычный',
                created_at TEXT NOT NULL, completed_at TEXT, cost REAL NOT NULL DEFAULT 0);
            CREATE TABLE IF NOT EXISTS action_logs(
                id INTEGER PRIMARY KEY AUTOINCREMENT, user_id INTEGER REFERENCES users(id),
                action TEXT NOT NULL, details TEXT NOT NULL, created_at TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS app_settings(key TEXT PRIMARY KEY, value TEXT NOT NULL);
            """;
        command.ExecuteNonQuery();

        if (Scalar(db, "SELECT COUNT(*) FROM roles") == 0)
        {
            Execute(db, "INSERT INTO roles(id,name) VALUES(1,'Администратор'),(2,'Мастер')");
            Execute(db, "INSERT INTO categories(name) VALUES('Ноутбук'),('Системный блок'),('Монитор'),('Периферия'),('Сеть')");
            InsertUser(db, "admin", "admin123", "Администратор системы", 1);
            InsertUser(db, "master", "master123", "Иванов Иван Иванович", 2);
            SeedEquipment(db);
            SeedRequests(db);
            Log(db, 1, "Инициализация", "Созданы демонстрационные данные");
        }
    }

    public static void Execute(SqliteConnection db, string sql, params (string Name, object? Value)[] parameters)
    {
        using var cmd = db.CreateCommand(); cmd.CommandText = sql;
        foreach (var (name, value) in parameters) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }
    public static long Scalar(SqliteConnection db, string sql)
    {
        using var cmd = db.CreateCommand(); cmd.CommandText = sql;
        return Convert.ToInt64(cmd.ExecuteScalar());
    }
    public static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 210_000, HashAlgorithmName.SHA256, 32);
        return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }
    public static bool VerifyPassword(string password, string stored)
    {
        var parts = stored.Split(':');
        if (parts.Length != 2) return false;
        try
        {
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(parts[0]), 210_000, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(actual, Convert.FromBase64String(parts[1]));
        }
        catch (FormatException) { return false; }
    }
    public static void Log(SqliteConnection db, int? userId, string action, string details) =>
        Execute(db, "INSERT INTO action_logs(user_id,action,details,created_at) VALUES($u,$a,$d,$t)",
            ("$u", userId), ("$a", action), ("$d", details), ("$t", DateTime.Now.ToString("yyyy-MM-dd HH:mm")));

    private static void InsertUser(SqliteConnection db, string login, string password, string name, int role) =>
        Execute(db, "INSERT INTO users(login,password_hash,full_name,role_id) VALUES($l,$p,$n,$r)",
            ("$l", login), ("$p", HashPassword(password)), ("$n", name), ("$r", role));
    private static void SeedEquipment(SqliteConnection db)
    {
        string[] names = ["Lenovo IdeaPad 3","HP ProBook 450","ASUS VivoBook 15","Acer Aspire 5","Dell Latitude 5420",
            "ПК Office-01","ПК Office-02","ПК Gaming-01","ПК Home-01","ПК Design-01","Samsung S24R350","AOC 24G2",
            "LG 27UL500","Dell P2419H","Philips 243V","Клавиатура Logitech K120","Мышь A4Tech","Принтер HP LaserJet",
            "Роутер TP-Link AX10","ИБП APC 650","MSI Modern 14","MacBook Air M1","Xerox WorkCentre","Монитор BenQ",
            "ПК Office-03","Ноутбук Huawei MateBook","Сканер Canon LiDE","Коммутатор Cisco 8p","Ноутбук Dell Vostro","ПК бухгалтерии"];
        for (int i = 0; i < names.Length; i++)
        {
            var category = i < 5 || i is 20 or 21 or 25 or 28 ? 1 : i is 5 or 6 or 7 or 8 or 9 or 24 or 29 ? 2 :
                i is 10 or 11 or 12 or 13 or 14 or 23 ? 3 : i is 18 or 27 ? 5 : 4;
            Execute(db, "INSERT INTO equipment(inventory_no,name,category_id,owner,phone,received_at,status,notes) VALUES($i,$n,$c,$o,$p,$d,$s,$x)",
                ("$i", $"WS-{2026}{i + 1:000}"), ("$n", names[i]), ("$c", category),
                ("$o", $"Клиент {i + 1}"), ("$p", $"+7 (900) 000-{i + 1:0000}"),
                ("$d", DateTime.Today.AddDays(-i).ToString("yyyy-MM-dd")),
                ("$s", i % 4 == 0 ? "В ремонте" : "На складе"), ("$x", i % 3 == 0 ? "Демонстрационная запись" : ""));
        }
    }
    private static void SeedRequests(SqliteConnection db)
    {
        string[] statuses = ["Новая", "В работе", "Ожидает запчасть", "Готова", "Закрыта"];
        string[] descriptions = ["Не включается", "Замена SSD", "Диагностика перегрева", "Чистка системы охлаждения", "Переустановка ОС"];
        for (int i = 0; i < 25; i++)
            Execute(db, "INSERT INTO repair_requests(equipment_id,assigned_to,description,status,priority,created_at,cost) VALUES($e,$u,$d,$s,$p,$t,$c)",
                ("$e", i + 1), ("$u", i % 2 == 0 ? 2 : DBNull.Value), ("$d", descriptions[i % descriptions.Length]),
                ("$s", statuses[i % statuses.Length]), ("$p", i % 6 == 0 ? "Срочный" : "Обычный"),
                ("$t", DateTime.Today.AddDays(-i).ToString("yyyy-MM-dd")), ("$c", i % 4 == 0 ? 2500 : 0));
    }
}
