using Demo1.Models;
using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Demo1.Views
{
    public partial class ProductEditWindow : Window
    {
        private Product _product;
        private ShoeStoreContext _db;
        private string _oldImagePath; 
        public ProductEditWindow(Product product, ShoeStoreContext db)
        {
            InitializeComponent();
            _product = product ?? new Product();
            _db = db;
            _oldImagePath = _product.ImagePath;

            LoadCombos();
            FillFields();
        }
        private void LoadCombos()
        {
            cmbCategory.ItemsSource = _db.Categories.ToList();
            cmbCategory.DisplayMemberPath = "Name";
            cmbManufacturer.ItemsSource = _db.Manufacturers.ToList();
            cmbManufacturer.DisplayMemberPath = "Name";
            cmbSupplier.ItemsSource = _db.Suppliers.ToList();
            cmbSupplier.DisplayMemberPath = "Name";
        }
        private void FillFields()
        {
            if (_product.Id > 0)
            {
                txtId.Text = _product.Id.ToString();
                Title = "Редактирование товара";
            }
            else
            {
                txtId.Visibility = Visibility.Collapsed;
                Title = "Добавление товара";
                _product.ImagePath = "images/picture.png";
            }
            txtName.Text = _product.Name;
            txtDescription.Text = _product.Description;
            txtPrice.Text = _product.Price.ToString();
            txtDiscount.Text = _product.Discount.ToString();
            txtQuantity.Text = _product.StockQuantity.ToString();
            imgProduct.Source = new BitmapImage(new Uri(_product.ImagePath, UriKind.RelativeOrAbsolute));
            cmbCategory.SelectedItem = _db.Categories.FirstOrDefault(c => c.Id == _product.CategoryId);
            cmbManufacturer.SelectedItem = _db.Manufacturers.FirstOrDefault(m => m.Id == _product.ManufacturerId);
            cmbSupplier.SelectedItem = _db.Suppliers.FirstOrDefault(s => s.Id == _product.SupplierId);
        }
        private void UploadImage_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Image files (*.png;*.jpeg)|*.png;*.jpeg";
            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    var bitmap = new BitmapImage(new Uri(openFileDialog.FileName));
                    if (bitmap.PixelWidth > 300 || bitmap.PixelHeight > 200)
                    {
                        MessageBox.Show("Изображение должно быть не более 300x200 пикселей.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    string newPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", Path.GetFileName(openFileDialog.FileName));
                    Directory.CreateDirectory(Path.GetDirectoryName(newPath));
                    File.Copy(openFileDialog.FileName, newPath, true);

                    _product.ImagePath = newPath;
                    imgProduct.Source = bitmap;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки изображения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(txtName.Text))
                {
                    MessageBox.Show("Введите название товара.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                if (!decimal.TryParse(txtPrice.Text, out decimal price) || price < 0)
                {
                    MessageBox.Show("Цена должна быть положительным числом.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                if (!decimal.TryParse(txtDiscount.Text, out decimal discount) || discount < 0 || discount > 100)
                {
                    MessageBox.Show("Скидка должна быть между 0 и 100.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                if (!int.TryParse(txtQuantity.Text, out int quantity) || quantity < 0)
                {
                    MessageBox.Show("Количество должно быть положительным целым числом.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                if (cmbCategory.SelectedItem is not Category category)
                {
                    MessageBox.Show("Выберите категорию.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                if (cmbManufacturer.SelectedItem is not Manufacturer manufacturer)
                {
                    MessageBox.Show("Выберите производителя.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                if (cmbSupplier.SelectedItem is not Supplier supplier)
                {
                    MessageBox.Show("Выберите поставщика.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                _product.Name = txtName.Text;
                _product.Description = txtDescription.Text;
                _product.Price = price;
                _product.Discount = discount;
                _product.StockQuantity = quantity;
                _product.CategoryId = category.Id;
                _product.ManufacturerId = manufacturer.Id;
                _product.SupplierId = supplier.Id;
                if (_product.Id == 0)
                {
                    _product.Id = _db.Products.Any() ? _db.Products.Max(p => p.Id) + 1 : 1;
                    _db.Products.Add(_product);
                }
                else
                {
                    if (_product.ImagePath != _oldImagePath && File.Exists(_oldImagePath) && _oldImagePath != "images/picture.png")
                    {
                        File.Delete(_oldImagePath);
                    }
                }
                _db.SaveChanges();
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}