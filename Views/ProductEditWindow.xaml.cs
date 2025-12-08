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
        private readonly Product _product;
        private readonly ShoeStoreContext _db;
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
                _product.ImagePath ??= "images/picture.png";
            }

            txtName.Text = _product.Name ?? "";
            txtDescription.Text = _product.Description ?? "";
            txtPrice.Text = _product.Price.ToString("F2");
            txtDiscount.Text = _product.Discount.ToString("F1");
            txtQuantity.Text = _product.StockQuantity.ToString();

            ShowImage(_product.ImagePath);

            cmbCategory.SelectedItem = cmbCategory.Items.Cast<Category>()
                .FirstOrDefault(c => c.Id == _product.CategoryId);
            cmbManufacturer.SelectedItem = cmbManufacturer.Items.Cast<Manufacturer>()
                .FirstOrDefault(m => m.Id == _product.ManufacturerId);
            cmbSupplier.SelectedItem = cmbSupplier.Items.Cast<Supplier>()
                .FirstOrDefault(s => s.Id == _product.SupplierId);
        }

        private void ShowImage(string path)
        {
            try
            {
                var uri = new Uri(path, UriKind.RelativeOrAbsolute);
                imgProduct.Source = new BitmapImage(uri);
            }
            catch
            {
                imgProduct.Source = new BitmapImage(new Uri("images/picture.png", UriKind.Relative));
            }
        }

        private void UploadImage_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp",
                Title = "Выберите фото товара"
            };

            if (dlg.ShowDialog() != true) return;

            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(dlg.FileName);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();

                if (bitmap.PixelWidth > 300 || bitmap.PixelHeight > 200)
                {
                    MessageBox.Show("Фото должно быть не больше 300×200 пикселей!", "Размер изображения",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string imagesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images");
                Directory.CreateDirectory(imagesFolder);

                string fileExt = Path.GetExtension(dlg.FileName);
                string newFileName = $"{Guid.NewGuid()}{fileExt}";
                string destinationPath = Path.Combine(imagesFolder, newFileName);

                File.Copy(dlg.FileName, destinationPath, true);

                if (!string.IsNullOrEmpty(_oldImagePath) &&
                    File.Exists(_oldImagePath) &&
                    !_oldImagePath.EndsWith("picture.png", StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Delete(_oldImagePath); } catch { }
                }
                _oldImagePath = destinationPath;
                _product.ImagePath = destinationPath;

                imgProduct.Source = bitmap;

                MessageBox.Show("Фото успешно загружено!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки фото:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            // === Валидация ===
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Введите название товара.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(txtPrice.Text, out decimal price) || price < 0)
            {
                MessageBox.Show("Введите корректную цену (например: 3499,99).", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(txtDiscount.Text, out decimal discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show("Скидка должна быть от 0 до 100.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(txtQuantity.Text, out int quantity) || quantity < 0)
            {
                MessageBox.Show("Количество должно быть целым неотрицательным числом.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (cmbCategory.SelectedItem is not Category cat)
            {
                MessageBox.Show("Выберите категорию.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (cmbManufacturer.SelectedItem is not Manufacturer man)
            {
                MessageBox.Show("Выберите производителя.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (cmbSupplier.SelectedItem is not Supplier sup)
            {
                MessageBox.Show("Выберите поставщика.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            _product.Name = txtName.Text.Trim();
            _product.Description = txtDescription.Text.Trim();
            _product.Price = price;
            _product.Discount = discount;
            _product.StockQuantity = quantity;
            _product.CategoryId = cat.Id;
            _product.ManufacturerId = man.Id;
            _product.SupplierId = sup.Id;

            try
            {
                if (_product.Id == 0)
                    _db.Products.Add(_product); 
                _db.SaveChanges();

                MessageBox.Show("Товар успешно сохранён!", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось сохранить товар:\n{ex.InnerException?.Message ?? ex.Message}",
                    "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            if (_product.Id == 0 && 
                !string.IsNullOrEmpty(_oldImagePath) &&
                File.Exists(_oldImagePath) &&
                !_oldImagePath.EndsWith("picture.png", StringComparison.OrdinalIgnoreCase))
            {
                try { File.Delete(_oldImagePath); } catch { }
            }

            DialogResult = false;
            Close();
        }
    }
}