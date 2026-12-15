using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;

namespace YPDan0101.Pages
{
    public partial class ProductEditWindow : Window
    {
        private string _selectedImagePath = "";
        private string _editProductId = null;

        public ProductEditWindow()
        {
            InitializeComponent();
            LoadCombos();
            Title = "Добавление товара";
        }

        public ProductEditWindow(string productId)
        {
            InitializeComponent();
            LoadCombos();
            Title = "Редактирование товара";
            _editProductId = productId;
            LoadProductData();
        }

        private void LoadCombos()
        {
            using (var db = new YpDan0101Entities1())
            {
                CbCategory.ItemsSource = db.ProductCategories.ToList();
                CbCategory.DisplayMemberPath = "Category_Name";
                CbCategory.SelectedValuePath = "ID_Category";

                CbManufacturer.ItemsSource = db.Manufactures.ToList();
                CbManufacturer.DisplayMemberPath = "Manufacturer_Name";
                CbManufacturer.SelectedValuePath = "ID_Manufacturer";

                CbSupplier.ItemsSource = db.Suppliers.ToList();
                CbSupplier.DisplayMemberPath = "Supplier_Name";
                CbSupplier.SelectedValuePath = "ID_Supplier";
            }
        }

        private void LoadProductData()
        {
            using (var db = new YpDan0101Entities1())
            {
                var p = db.Products.FirstOrDefault(x => x.ID_Product == _editProductId);
                if (p != null)
                {
                    TbName.Text = p.Product_name;
                    TbDescription.Text = p.Описание_товара;
                    TbPrice.Text = p.Price?.ToString() ?? "0";
                    TbDiscount.Text = p.Current_discount?.ToString() ?? "0";
                    TbUnit.Text = p.Unit_of_measurement;
                    TbPhotoPath.Text = p.Photo;

                    var sizes = db.C_Available_sizes_.Where(s => s.ID_Product == p.ID_Product).ToList();
                    TbQuantity.Text = sizes.Sum(s => s.Quantity_in_stock ?? 0).ToString();

                    CbCategory.SelectedValue = p.ID_Category;
                    CbManufacturer.SelectedValue = p.ID_Manufacturer;
                    CbSupplier.SelectedValue = p.ID_Supplier;
                }
            }
        }

        private void NumberValidation(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex(@"^[0-9.,]+$");
            e.Handled = !regex.IsMatch(e.Text);
        }

        private void BtnSelectPhoto_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Image files (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg";
            if (ofd.ShowDialog() == true)
            {
                _selectedImagePath = ofd.FileName;
                TbPhotoPath.Text = Path.GetFileName(_selectedImagePath);
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TbName.Text) || string.IsNullOrWhiteSpace(TbPrice.Text))
            {
                MessageBox.Show("Заполните обязательные поля: Наименование и Цена!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                double price = double.Parse(TbPrice.Text.Replace(',', '.'));
                double discount = string.IsNullOrWhiteSpace(TbDiscount.Text) ? 0 : double.Parse(TbDiscount.Text.Replace(',', '.'));
                double qty = string.IsNullOrWhiteSpace(TbQuantity.Text) ? 0 : double.Parse(TbQuantity.Text.Replace(',', '.'));

                if (price < 0 || discount < 0 || qty < 0)
                {
                    MessageBox.Show("Цена, скидка и количество не могут быть отрицательными!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string finalPhotoName = "picture.png";
                if (!string.IsNullOrEmpty(_selectedImagePath))
                {
                    finalPhotoName = Guid.NewGuid().ToString() + Path.GetExtension(_selectedImagePath);
                    string destPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", finalPhotoName);
                    Directory.CreateDirectory(Path.GetDirectoryName(destPath));
                    File.Copy(_selectedImagePath, destPath, true);
                }
                else if (_editProductId != null)
                {
                    finalPhotoName = TbPhotoPath.Text;
                }

                using (var db = new YpDan0101Entities1())
                {
                    Products product;

                    if (_editProductId == null)
                    {
                        product = new Products();
                        var last = db.Products.OrderByDescending(p => p.ID_Product).FirstOrDefault();
                        int num = 0;
                        if (last != null && last.ID_Product.StartsWith("PR"))
                            int.TryParse(last.ID_Product.Substring(2), out num);
                        product.ID_Product = "PR" + (num + 1).ToString("D3");
                        product.Produckt_SKU = "SKU" + (num + 1).ToString("D3");
                        db.Products.Add(product);
                    }
                    else
                    {
                        product = db.Products.FirstOrDefault(p => p.ID_Product == _editProductId);
                    }

                    product.Product_name = TbName.Text;
                    product.Описание_товара = TbDescription.Text;
                    product.Price = price;
                    product.Current_discount = discount;
                    product.Unit_of_measurement = TbUnit.Text;
                    product.Photo = finalPhotoName;
                    product.ID_Category = CbCategory.SelectedValue?.ToString();
                    product.ID_Manufacturer = CbManufacturer.SelectedValue?.ToString();
                    product.ID_Supplier = CbSupplier.SelectedValue?.ToString();

                    var size = db.C_Available_sizes_.FirstOrDefault(s => s.ID_Product == product.ID_Product);
                    if (size == null)
                    {
                        size = new C_Available_sizes_
                        {
                            ID_AvS = "AVS" + Guid.NewGuid().ToString().Substring(0, 3).ToUpper(),
                            ID_Product = product.ID_Product,
                            Available_size = 0 // <--- ИСПРАВЛЕНО: было "Стандарт"
                        };
                        db.C_Available_sizes_.Add(size);
                    }
                    size.Quantity_in_stock = (int)qty;

                    db.SaveChanges();
                }

                MessageBox.Show("Товар успешно сохранен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => this.Close();
    }
}