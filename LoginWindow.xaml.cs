using Microsoft.Data.Sqlite;
using System.Windows;
using System.Windows.Input;
using WorkshopApp.Data;
using WorkshopApp.UI;

namespace WorkshopApp;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        SignInButton.Background = Ui.Teal;
        SignInButton.BorderThickness = new Thickness(0);
        Ui.AnimateButton(SignInButton);
        Ui.FadeIn(this);
        LoginInput.Focus();
    }

    private void LoginInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) SignIn();
    }
    private void PasswordInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) SignIn();
    }
    private void SignInButton_Click(object sender, RoutedEventArgs e) => SignIn();
    private void SignIn()
    {
        var login = LoginInput.Text.Trim();
        if (login.Length is < 2 or > 40 || PasswordInput.Password.Length is < 1 or > 128)
        {
            MessageBox.Show("Введите логин (2–40 символов) и пароль.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        using var db = Database.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT u.id,u.password_hash,u.full_name,r.name FROM users u JOIN roles r ON r.id=u.role_id WHERE u.login=$login AND u.active=1";
        cmd.Parameters.AddWithValue("$login", login);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read() || !Database.VerifyPassword(PasswordInput.Password, reader.GetString(1)))
        {
            PasswordInput.Clear();
            PasswordInput.Focus();
            MessageBox.Show("Неверный логин или пароль, либо учётная запись отключена.", "Вход не выполнен", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        var id = reader.GetInt32(0); var name = reader.GetString(2); var admin = reader.GetString(3) == "Администратор";
        reader.Close();
        Database.Log(db, id, "Вход", "Вход в систему");
        new MainWindow(id, name, admin).Show();
        Close();
    }
}
