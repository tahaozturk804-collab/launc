using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using MonsterMC.Services;

namespace MonsterMC.Views;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        CheckSavedSession();
    }

    private void CheckSavedSession()
    {
        var saved = AuthService.GetSavedSession();
        if (saved != null) TxtUsername.Text = saved;
    }

    private void TabLogin_Click(object sender, RoutedEventArgs e)
    {
        PanelLogin.Visibility = Visibility.Visible;
        PanelRegister.Visibility = Visibility.Collapsed;
        TxtStatus.Visibility = Visibility.Collapsed;
        TxtPageTitle.Text = "GİRİŞ YAP";
    }

    private void TabRegister_Click(object sender, RoutedEventArgs e)
    {
        PanelLogin.Visibility = Visibility.Collapsed;
        PanelRegister.Visibility = Visibility.Visible;
        TxtStatus.Visibility = Visibility.Collapsed;
        TxtPageTitle.Text = "KAYIT OL";
    }

    private void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        string username = TxtUsername.Text.Trim();
        string password = TxtPassword.Password;
        bool remember = ChkRemember.IsChecked ?? false;

        var (success, message) = AuthService.Login(username, password, remember);
        ShowStatus(message, success);

        if (success) { new MainWindow().Show(); Close(); }
    }

    private void RegisterButton_Click(object sender, RoutedEventArgs e)
    {
        string username = TxtRegUsername.Text.Trim();
        string email = TxtRegEmail.Text.Trim();
        string password = TxtRegPassword.Password;

        var (success, message) = AuthService.Register(username, password, email);
        ShowStatus(message, success);

        if (success)
        {
            AuthService.Login(username, password, false);
            new MainWindow().Show();
            Close();
        }
    }

    private void ShowStatus(string message, bool success)
    {
        TxtStatus.Text = message;
        TxtStatus.Foreground = success
            ? new SolidColorBrush(Color.FromRgb(0, 230, 118))
            : new SolidColorBrush(Color.FromRgb(255, 23, 68));
        TxtStatus.Visibility = Visibility.Visible;
    }

    private void Border_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}