using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;


namespace YPDan0101.Pages
{
    public class ProductItem
    {
        public string ID { get; set; }
        public string ProductName { get; set; }
        public string ProductDescription { get; set; }
        public string ManufacturerName { get; set; }
        public string SupplierName { get; set; }
        public string UnitOfMeasurement { get; set; }
        public double QuantityInStock { get; set; }
        public string Photo { get; set; }
        public BitmapImage PhotoImage { get; set; }
        public string CategoryName { get; set; }
        public string DiscountText { get; set; }
        public double ActiveDiscount { get; set; }
        public double Price { get; set; }
        public double FinalPrice { get; set; }
        public Brush CardBackground { get; set; }
        public TextDecorationCollection PriceDecoration { get; set; }
    }

    public partial class ProductWindow : Window
    {
        private string _role, _fio, _login;
        private List<ProductItem> _allProducts;

        public ProductWindow(string role, string fio, string login = "")
        {
            InitializeComponent();
            _role = role; _fio = fio; _login = login;
            TbUserInfo.Text = fio;
            SetupRoleUI();
            LoadSuppliers();
            LoadData();
        }

        private void SetupRoleUI()
        {
            BtnProfile.Visibility = (_role == "Гость" || string.IsNullOrEmpty(_login)) ? Visibility.Collapsed : Visibility.Visible;
            if (_role == "Клиент" || _role == "Гость") { FilterPanel.Visibility = Visibility.Collapsed; AdminPanel.Visibility = Visibility.Collapsed; }
            else if (_role == "Менеджер") { FilterPanel.Visibility = Visibility.Visible; AdminPanel.Visibility = Visibility.Collapsed; }
            else if (_role == "Администратор") { FilterPanel.Visibility = Visibility.Visible; AdminPanel.Visibility = Visibility.Visible; }
        }

        private void LoadSuppliers()
        {
            using (var db = new YpDan0101Entities1())
            {
                CbSupplierFilter.Items.Add(new ComboBoxItem { Content = "Все поставщики", IsSelected = true });
                foreach (var s in db.Suppliers.ToList())
                    CbSupplierFilter.Items.Add(new ComboBoxItem { Content = s.Supplier_Name });
            }
        }

        // Безопасная загрузка картинки с заглушкой
        private BitmapImage LoadImageSafe(string photoFileName)
        {
            string fileName = string.IsNullOrWhiteSpace(photoFileName)
                ? "picture.png"
                : Path.GetFileName(photoFileName.Trim());

            string nameNoExt = Path.GetFileNameWithoutExtension(fileName);

            // Поддерживаем любые форматы и регистры расширений
            string[] candidates = new[]
            {
        fileName,
        nameNoExt + ".png",
        nameNoExt + ".jpg",
        nameNoExt + ".jpeg",
        nameNoExt + ".PNG",
        nameNoExt + ".JPG"
    };

            // Возможные папки: рядом с exe (bin\Debug\Images) И в корне самого проекта (..\..\Images)
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] folders = new[]
            {
        Path.Combine(baseDir, "Images"),
        Path.GetFullPath(Path.Combine(baseDir, @"..\..\Images")),
        Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\Images"))
    };

            // 1. Ищем на диске во всех папках
            foreach (var dir in folders)
            {
                if (!Directory.Exists(dir)) continue;

                foreach (var name in candidates)
                {
                    string fullPath = Path.Combine(dir, name);
                    if (File.Exists(fullPath))
                    {
                        try
                        {
                            BitmapImage img = new BitmapImage();
                            img.BeginInit();
                            img.UriSource = new Uri(fullPath, UriKind.Absolute);
                            img.CacheOption = BitmapCacheOption.OnLoad;
                            img.EndInit();
                            img.Freeze();
                            return img;
                        }
                        catch { }
                    }
                }
            }

            // 2. Ищем во встроенных ресурсах проекта
            foreach (var name in candidates)
            {
                try
                {
                    var uri = new Uri($"pack://application:,,,/YPDan0101;component/Images/{name}", UriKind.Absolute);
                    var img = new BitmapImage(uri);
                    img.Freeze();
                    return img;
                }
                catch { }
            }

            // 3. Заглушка picture.png
            foreach (var dir in folders)
            {
                string fallback = Path.Combine(dir, "picture.png");
                if (File.Exists(fallback))
                    return new BitmapImage(new Uri(fallback, UriKind.Absolute));
            }

            try
            {
                return new BitmapImage(new Uri("pack://application:,,,/YPDan0101;component/Images/picture.png", UriKind.Absolute));
            }
            catch
            {
                return null;
            }
        }

        private void LoadData()
        {
            using (var db = new YpDan0101Entities1())
            {
                var products = db.Products.ToList();
                _allProducts = new List<ProductItem>();
                foreach (var p in products)
                {
                    double price = p.Price ?? 0;
                    double discount = p.Current_discount ?? 0;
                    var sizes = db.C_Available_sizes_.Where(s => s.ID_Product == p.ID_Product).ToList();
                    double qty = sizes.Sum(s => s.Quantity_in_stock ?? 0);

                    Brush bg = Brushes.White;
                    if (qty == 0) bg = Brushes.LightBlue;
                    else if (discount > 15) bg = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2E8B57"));

                    _allProducts.Add(new ProductItem
                    {
                        ID = p.ID_Product,
                        ProductName = p.Product_name,
                        ProductDescription = p.Описание_товара,
                        ManufacturerName = p.Manufactures?.Manufacturer_Name,
                        SupplierName = p.Suppliers?.Supplier_Name,
                        UnitOfMeasurement = p.Unit_of_measurement,
                        QuantityInStock = qty,
                        Photo = string.IsNullOrEmpty(p.Photo) ? "picture.png" : p.Photo,
                        PhotoImage = LoadImageSafe(p.Photo),
                        CategoryName = p.ProductCategories?.Category_Name,
                        DiscountText = discount.ToString("0") + "%",
                        ActiveDiscount = discount,
                        Price = price,
                        FinalPrice = price - (price * discount / 100),
                        CardBackground = bg,
                        PriceDecoration = discount > 0 ? TextDecorations.Strikethrough : null
                    });
                }
                ApplyFilters();
            }
        }

        private void FilterChanged(object sender, EventArgs e) => ApplyFilters();

        private void ApplyFilters()
        {
            if (_allProducts == null) return;
            var q = _allProducts.AsEnumerable();

            string s = TbSearch.Text?.Trim().ToLower() ?? "";
            if (!string.IsNullOrEmpty(s))
                q = q.Where(p => (p.ProductName?.ToLower().Contains(s) ?? false) || (p.ProductDescription?.ToLower().Contains(s) ?? false) || (p.CategoryName?.ToLower().Contains(s) ?? false) || (p.ManufacturerName?.ToLower().Contains(s) ?? false) || (p.SupplierName?.ToLower().Contains(s) ?? false));

            if (CbSupplierFilter.SelectedIndex > 0)
            {
                var sel = (CbSupplierFilter.SelectedItem as ComboBoxItem)?.Content.ToString();
                q = q.Where(p => p.SupplierName == sel);
            }

            if (CbSort.SelectedIndex == 1) q = q.OrderBy(p => p.QuantityInStock);
            else if (CbSort.SelectedIndex == 2) q = q.OrderByDescending(p => p.QuantityInStock);

            LbProducts.ItemsSource = q.ToList();
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e) { new LoginWindow().Show(); Close(); }
        private void BtnProfile_Click(object sender, RoutedEventArgs e) { new ProfileWindow().ShowDialog(); }
        private void BtnAddProduct_Click(object sender, RoutedEventArgs e) { if (new ProductEditWindow().ShowDialog() == true) LoadData(); }
        private void BtnEditProduct_Click(object sender, RoutedEventArgs e)
        {
            if (LbProducts.SelectedItem is ProductItem p) { if (new ProductEditWindow(p.ID).ShowDialog() == true) LoadData(); }
            else MessageBox.Show("Выберите товар.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        private void BtnDeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            if (!(LbProducts.SelectedItem is ProductItem p))
            {
                MessageBox.Show("Выберите товар для удаления.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (MessageBox.Show($"Вы действительно хотите удалить товар «{p.ProductName}»?", "Подтверждение удаления",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new YpDan0101Entities1())
                {
                    // 1. Проверяем, нет ли товара в заказах (класс OrderProduct)
                    bool inOrders = db.OrderProduct.Any(po => po.ID_Product == p.ID);
                    if (inOrders)
                    {
                        MessageBox.Show("Невозможно удалить товар, так как он присутствует в оформленных заказах!",
                            "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    // 2. Удаляем связанные размеры товара
                    var sizes = db.C_Available_sizes_.Where(s => s.ID_Product == p.ID).ToList();
                    if (sizes.Any())
                    {
                        db.C_Available_sizes_.RemoveRange(sizes);
                    }

                    // 3. Удаляем сам товар
                    var del = db.Products.FirstOrDefault(x => x.ID_Product == p.ID);
                    if (del != null)
                    {
                        db.Products.Remove(del);
                        db.SaveChanges();
                        LoadData();
                        MessageBox.Show("Товар успешно удалён.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при удалении товара:\n" + (ex.InnerException?.InnerException?.Message ?? ex.Message),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnOrders_Click(object sender, RoutedEventArgs e) { MessageBox.Show("Окно заказов (Модуль 4)."); }
    }
}