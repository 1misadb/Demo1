using Demo1.Models;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.EntityFrameworkCore;

namespace Demo1.Views
{
    public partial class MainWindow : Window
    {
        private User _currentUser;
        private ShoeStoreContext _db;
        private List<Product> _products;
        private string _sortDirection = "";
        private int? _selectedSupplierId = null;

        public MainWindow(User user)
        {
            InitializeComponent();

            _db = new ShoeStoreContext();

            _currentUser = _db.Users
                .Include(u => u.Role)
                .FirstOrDefault(u => u.Id == user.Id);

            if (_currentUser == null)
            {
                MessageBox.Show("Ошибка загрузки данных пользователя");
                Close();
                return;
            }

            txtUserName.Text = $"Пользователь: {_currentUser.FullName} ({_currentUser.Role.Name})";
            LoadProducts();
            LoadSuppliers();
            LoadOrders();
            ConfigureUIByRole();
        }

        private void ConfigureUIByRole()
        {
            if (_currentUser?.Role == null)
            {
                MessageBox.Show("Ошибка: роль пользователя не определена");
                return;
            }

            string roleName = _currentUser.Role.Name;

            if (roleName == "Client" || _currentUser.Login == "guest")
            {
                panelTools.Visibility = Visibility.Collapsed;
                panelAdminTools.Visibility = Visibility.Collapsed;
                tabOrders.Visibility = Visibility.Collapsed;
            }
            else if (roleName == "Manager")
            {
                panelTools.Visibility = Visibility.Visible;
                panelAdminTools.Visibility = Visibility.Collapsed;
                tabOrders.Visibility = Visibility.Visible;
                panelOrderTools.Visibility = Visibility.Collapsed;
            }
            else if (roleName == "Admin")
            {
                panelTools.Visibility = Visibility.Visible;
                panelAdminTools.Visibility = Visibility.Visible;
                tabOrders.Visibility = Visibility.Visible;
                panelOrderTools.Visibility = Visibility.Visible;
            }
        }

        private void LoadProducts(string searchText = "")
        {
            _products = _db.Products
                .Include(p => p.Category)
                .Include(p => p.Manufacturer)
                .Include(p => p.Supplier)
                .ToList();

            ApplyFiltersAndSort(searchText);
        }

        private void LoadSuppliers()
        {
            var suppliers = _db.Suppliers.ToList();
            cmbSupplier.Items.Add(new Supplier { Id = 0, Name = "Все поставщики" });
            foreach (var supplier in suppliers)
            {
                cmbSupplier.Items.Add(supplier);
            }
            cmbSupplier.SelectedIndex = 0;
        }

        private void LoadOrders()
        {
            var orders = _db.Orders
                .Include(o => o.Customer)
                .ToList();
            lvOrders.ItemsSource = orders;
        }

        private void ApplyFiltersAndSort(string searchText)
        {
            var filtered = _products;
            if (!string.IsNullOrEmpty(searchText))
            {
                searchText = searchText.ToLower();
                filtered = filtered.Where(p =>
                    p.Name.ToLower().Contains(searchText) ||
                    (p.Description != null && p.Description.ToLower().Contains(searchText)) ||
                    p.Category.Name.ToLower().Contains(searchText) ||
                    p.Manufacturer.Name.ToLower().Contains(searchText) ||
                    p.Supplier.Name.ToLower().Contains(searchText)
                ).ToList();
            }
            if (_selectedSupplierId.HasValue && _selectedSupplierId > 0)
            {
                filtered = filtered.Where(p => p.SupplierId == _selectedSupplierId).ToList();
            }
            if (_sortDirection == "asc")
            {
                filtered = filtered.OrderBy(p => p.StockQuantity).ToList();
            }
            else if (_sortDirection == "desc")
            {
                filtered = filtered.OrderByDescending(p => p.StockQuantity).ToList();
            }

            lvProducts.ItemsSource = filtered;
        }

        private void txtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFiltersAndSort(txtSearch.Text);
        }

        private void cmbSort_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbSort.SelectedItem is ComboBoxItem item)
            {
                _sortDirection = item.Content.ToString() == "По возрастанию" ? "asc" : "desc";
                ApplyFiltersAndSort(txtSearch.Text);
            }
        }

        private void cmbSupplier_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbSupplier.SelectedItem is Supplier supplier)
            {
                _selectedSupplierId = supplier.Id > 0 ? supplier.Id : null;
                ApplyFiltersAndSort(txtSearch.Text);
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            Close();
        }

        private void AddProduct_Click(object sender, RoutedEventArgs e)
        {
            if (IsEditWindowOpen()) return;

            var editWindow = new ProductEditWindow(null, _db);
            if (editWindow.ShowDialog() == true)
            {
                LoadProducts(txtSearch.Text);
            }
        }

        private void EditProduct_Click(object sender, RoutedEventArgs e)
        {
            if (lvProducts.SelectedItem is Product selectedProduct)
            {
                if (IsEditWindowOpen()) return;

                var editWindow = new ProductEditWindow(selectedProduct, _db);
                if (editWindow.ShowDialog() == true)
                {
                    LoadProducts(txtSearch.Text);
                }
            }
            else
            {
                MessageBox.Show("Выберите товар для редактирования.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void DeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            if (lvProducts.SelectedItem is Product selectedProduct)
            {
                bool inOrders = _db.OrderItems.Any(oi => oi.ProductId == selectedProduct.Id);
                if (inOrders)
                {
                    MessageBox.Show("Товар присутствует в заказах и не может быть удален.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                var result = MessageBox.Show("Вы уверены, что хотите удалить товар?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes)
                {
                    if (File.Exists(selectedProduct.ImagePath) && selectedProduct.ImagePath != "images/picture.png")
                    {
                        File.Delete(selectedProduct.ImagePath);
                    }
                    _db.Products.Remove(selectedProduct);
                    _db.SaveChanges();
                    LoadProducts(txtSearch.Text);
                }
            }
            else
            {
                MessageBox.Show("Выберите товар для удаления.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private bool IsEditWindowOpen()
        {
            foreach (Window window in Application.Current.Windows)
            {
                if (window is ProductEditWindow)
                {
                    MessageBox.Show("Окно редактирования уже открыто.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return true;
                }
            }
            return false;
        }

        private void AddOrder_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функционал добавления заказа не реализован в этой версии.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void EditOrder_Click(object sender, RoutedEventArgs e)
        {
            if (lvOrders.SelectedItem is Order selectedOrder)
            {
                MessageBox.Show("Функционал редактирования заказа не реализован.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Выберите заказ.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void DeleteOrder_Click(object sender, RoutedEventArgs e)
        {
            if (lvOrders.SelectedItem is Order selectedOrder)
            {
                var result = MessageBox.Show("Удалить заказ?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes)
                {
                    _db.Orders.Remove(selectedOrder);
                    _db.SaveChanges();
                    LoadOrders();
                }
            }
            else
            {
                MessageBox.Show("Выберите заказ.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}