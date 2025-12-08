using Demo1.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Demo1.Views
{
    public partial class MainWindow : Window
    {
        private User _currentUser;
        private ShoeStoreContext _db;
        private List<Product> _products;
        private string _sortDirection = "";
        private int? _selectedSupplierId = null;

        // Единственный конструктор — принимает только User
        public MainWindow(User user)
        {
            InitializeComponent();

            _db = new ShoeStoreContext();

            // Если это гость (Id == 0), не ищем в базе — роль уже задана вручную
            if (user.Id == 0)
            {
                _currentUser = user;
            }
            else
            {
                _currentUser = _db.Users
                    .Include(u => u.Role)
                    .FirstOrDefault(u => u.Id == user.Id);

                if (_currentUser == null)
                {
                    MessageBox.Show("Ошибка загрузки данных пользователя.", "Критическая ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    Close();
                    return;
                }
            }

            txtUserName.Text = string.Format("Пользователь: {0} ({1})",
                _currentUser.FullName,
                _currentUser.Role?.Name ?? "Client");

            LoadProducts();
            LoadSuppliers();
            LoadOrders();
            ConfigureUIByRole();
        }

        private void ConfigureUIByRole()
        {
            string roleName = _currentUser.Role?.Name ?? "Client";

            if (roleName == "Client" || _currentUser.Login == "guest")
            {
                panelTools.Visibility = Visibility.Collapsed;
                panelAdminTools.Visibility = Visibility.Collapsed;
                tabOrders.Visibility = Visibility.Collapsed;
                panelOrderTools.Visibility = Visibility.Collapsed;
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
        private void lvProducts_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateRowStyles();
        }
        private void UpdateRowStyles()
        {
            foreach (var item in lvProducts.Items)
            {
                if (lvProducts.ItemContainerGenerator.ContainerFromItem(item) is ListViewItem row)
                {
                    var product = (Product)item;
                    row.Background = Brushes.Transparent;
                    row.Foreground = Brushes.Black;
                    if (product.StockQuantity <= 0)
                    {
                        row.Background = new SolidColorBrush(Color.FromRgb(173, 216, 230)); // LightBlue
                    }
                    else if (product.Discount > 15)
                    {
                        row.Background = new SolidColorBrush(Color.FromRgb(46, 139, 87)); // SeaGreen #2E8B57
                    }
                }
            }
        }
        private void LoadProducts(string searchText = "")
        {
            _products = _db.Products
                .Include(p => p.Category)
                .Include(p => p.Manufacturer)
                .Include(p => p.Supplier)
                .AsNoTracking()
                .ToList();

            ApplyFiltersAndSort(searchText);
        }

        private void LoadSuppliers()
        {
            cmbSupplier.Items.Clear();
            cmbSupplier.Items.Add(new Supplier { Id = 0, Name = "Все поставщики" });

            var suppliers = _db.Suppliers.AsNoTracking().ToList();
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
                .AsNoTracking()
                .ToList();

            lvOrders.ItemsSource = orders;
        }

        private void ApplyFiltersAndSort(string searchText)
        {
            var filtered = _products.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                searchText = searchText.ToLower();
                filtered = filtered.Where(p =>
                    p.Name.ToLower().Contains(searchText) ||
                    (p.Description?.ToLower().Contains(searchText) ?? false) ||
                    p.Category?.Name.ToLower().Contains(searchText) == true ||
                    p.Manufacturer?.Name.ToLower().Contains(searchText) == true ||
                    p.Supplier?.Name.ToLower().Contains(searchText) == true);
            }

            if (_selectedSupplierId.HasValue && _selectedSupplierId > 0)
            {
                filtered = filtered.Where(p => p.SupplierId == _selectedSupplierId);
            }

            if (_sortDirection == "asc")
                filtered = filtered.OrderBy(p => p.StockQuantity);
            else if (_sortDirection == "desc")
                filtered = filtered.OrderByDescending(p => p.StockQuantity);

            lvProducts.ItemsSource = filtered.ToList();
            UpdateRowStyles();
        }

        #region === Обработчики событий ===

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
                LoadProducts();
            }
        }

        private void EditProduct_Click(object sender, RoutedEventArgs e)
        {
            if (lvProducts.SelectedItem is not Product selectedProduct)
            {
                MessageBox.Show("Выберите товар для редактирования.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (IsEditWindowOpen()) return;

            var productToEdit = _db.Products
                .Include(p => p.Category)
                .Include(p => p.Manufacturer)
                .Include(p => p.Supplier)
                .FirstOrDefault(p => p.Id == selectedProduct.Id);

            productToEdit ??= new Product
            {
                Id = selectedProduct.Id,
                Name = selectedProduct.Name,
                Description = selectedProduct.Description,
                Price = selectedProduct.Price,
                Discount = selectedProduct.Discount,
                StockQuantity = selectedProduct.StockQuantity,
                ImagePath = selectedProduct.ImagePath,
                CategoryId = selectedProduct.CategoryId,
                ManufacturerId = selectedProduct.ManufacturerId,
                SupplierId = selectedProduct.SupplierId
            };

            var editWindow = new ProductEditWindow(productToEdit, _db);

            if (editWindow.ShowDialog() == true)
            {
                LoadProducts(); // Обязательно перезагружаем — фото и всё остальное обновится
            }
        }

        private void DeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            if (lvProducts.SelectedItem is not Product selectedProduct)
            {
                MessageBox.Show("Выберите товар для удаления.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool inOrders = _db.OrderItems.Any(oi => oi.ProductId == selectedProduct.Id);
            if (inOrders)
            {
                MessageBox.Show("Товар присутствует в заказах и не может быть удалён.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var result = MessageBox.Show($"Удалить товар «{selectedProduct.Name}»?", "Подтверждение удаления",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                if (!string.IsNullOrEmpty(selectedProduct.ImagePath) &&
                    File.Exists(selectedProduct.ImagePath) &&
                    !selectedProduct.ImagePath.EndsWith("picture.png", StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Delete(selectedProduct.ImagePath); }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Не удалось удалить фото:\n{ex.Message}", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Exclamation);
                    }
                }

                var productToDelete = new Product { Id = selectedProduct.Id };
                _db.Products.Remove(productToDelete); 

                _db.SaveChanges();

                MessageBox.Show("Товар успешно удалён!", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);

                LoadProducts(); 
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool IsEditWindowOpen()
        {
            foreach (Window w in Application.Current.Windows)
            {
                if (w is ProductEditWindow)
                {
                    MessageBox.Show("Окно редактирования уже открыто.", "Предупреждение",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    w.Activate();
                    return true;
                }
            }
            return false;
        }

        private void AddOrder_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функционал добавления заказа не реализован в этой версии.", "Информация",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void EditOrder_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функционал редактирования заказа не реализован.", "Информация",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void DeleteOrder_Click(object sender, RoutedEventArgs e)
        {
            if (lvOrders.SelectedItem is Order order)
            {
                var result = MessageBox.Show("Удалить заказ?", "Подтверждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    _db.Orders.Remove(order);
                    _db.SaveChanges();
                    LoadOrders();
                }
            }
            else
            {
                MessageBox.Show("Выберите заказ.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        #endregion
    }
}