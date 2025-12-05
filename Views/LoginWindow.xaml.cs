using Demo1.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;

namespace Demo1.Views
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }
        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string login = txtLogin.Text.Trim();
            string pass = txtPassword.Password;
            using var db = new ShoeStoreContext();
            var user = db.Users.FirstOrDefault(u => u.Login == login && u.PasswordHash == pass);
            if (user != null)
            {
                OpenMainWindow(user);
            }
            else
            {
                MessageBox.Show("Неверный логин или пароль", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void Guest_Click(object sender, RoutedEventArgs e)
        {
            var guest = new User { Id = 0, FullName = "Гость", Login = "guest", RoleId = 1, Role = new Role { Name = "Client" } };
            OpenMainWindow(guest);
        }
        private void OpenMainWindow(User user)
        {
            Hide();
            new MainWindow(user).Show();
            Close();
        }
    }
}
