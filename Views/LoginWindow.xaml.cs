using Demo1.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks; // <-- добавь это using!
using System.Windows;

namespace Demo1.Views
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private async void Login_Click(object sender, RoutedEventArgs e)
        {
            string login = txtLogin.Text.Trim();
            string pass = txtPassword.Password;

            User foundUser = null;

            using (var db = new ShoeStoreContext())
            {
                foundUser = db.Users
                              .Include(u => u.Role)
                              .FirstOrDefault(u => u.Login == login && u.PasswordHash == pass);
            }

            if (foundUser != null)
            {
                OpenMainWindow(foundUser);
            }
            else
            {
                MessageBox.Show("Неверный логин или пароль", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Guest_Click(object sender, RoutedEventArgs e)
        {
            var guest = new User
            {
                Id = 0,
                FullName = "Гость",
                Login = "guest",
                RoleId = 1,
                Role = new Role { Name = "Client" }
            };
            OpenMainWindow(guest);
        }

        // Единый метод для открытия главного окна
        private async void OpenMainWindow(User user)
        {
            Hide();
            await Task.Delay(1); // позволяет избежать ошибки с закрытием окна

            var mainWindow = new MainWindow(user); // Только один параметр!
            mainWindow.Show();
            Close();
        }
    }
}