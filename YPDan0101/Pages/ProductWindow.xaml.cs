using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WSUniversalLib;

namespace YPDan0101.Pages
{
    // ==================== МОДЕЛИ ====================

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
        public string CategoryName { get; set; }
        public string DiscountText { get; set; }
        public double ActiveDiscount { get; set; }
        public double Price { get; set; }
        public double FinalPrice { get; set; }
        public Brush CardBackground { get; set; }
        public Brush TextColor { get; set; }
        public Brush PriceColor { get; set; }
        public Brush FinalPriceColor { get; set; } // красная новая цена
        public TextDecorationCollection PriceDecoration { get; set; }
        public Visibility FinalPriceVisibility { get; set; }
        public Visibility BuyButtonVisibility { get; set; }
        public string CategoryId { get; set; }
        public string SupplierId { get; set; }
    }

    public class CartItem : INotifyPropertyChanged
    {
        public string ProductId { get; set; }
        public string ProductName { get; set; }
        public double UnitPrice { get; set; }
        public double MaxStock { get; set; }

        private int _quantity;
        public int Quantity
        {
            get => _quantity;
            set
            {
                _quantity = value;
                OnPropertyChanged(nameof(Quantity));
                OnPropertyChanged(nameof(TotalItemPrice));
            }
        }

        public double TotalItemPrice => UnitPrice * Quantity;

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    // ==================== СЕРВИС КОРЗИНЫ ====================

    public static class CartService
    {
        public static ObservableCollection<CartItem> CartItems { get; } = new ObservableCollection<CartItem>();

        public static bool AddToCart(ProductItem product)
        {
            var existing = CartItems.FirstOrDefault(x => x.ProductId == product.ID);
            if (existing != null)
            {
                if (existing.Quantity + 1 > product.QuantityInStock) return false;
                existing.Quantity++;
                return true;
            }

            CartItems.Add(new CartItem
            {
                ProductId = product.ID,
                ProductName = product.ProductName,
                UnitPrice = product.FinalPrice,
                MaxStock = product.QuantityInStock,
                Quantity = 1
            });
            return true;
        }

        public static void Clear() => CartItems.Clear();
    }

    // ==================== ОКНО ТОВАРОВ ====================

    public partial class ProductWindow : Window
    {
        private readonly string _role;
        private readonly string _fio;
        private readonly string _login;
        private List<ProductItem> _allProducts;

        public ProductWindow(string role, string fio, string login = "")
        {
            InitializeComponent();
            _role = role;
            _fio = fio;
            _login = login;
            TbUserInfo.Text = fio;

            LbCart.ItemsSource = CartService.CartItems;
            UpdateCartTotal();

            SetupRoleUI();
            LoadSuppliersAndManufacturers();
            LoadData();
            LoadPvzList();
        }

        private bool IsGuest => _role == "Гость" || string.IsNullOrEmpty(_login);

        private void SetupRoleUI()
        {
            BtnProfile.Visibility = IsGuest ? Visibility.Collapsed : Visibility.Visible;
            CartPanel.Visibility = IsGuest ? Visibility.Collapsed : Visibility.Visible;
            CartColumn.Width = IsGuest ? new GridLength(0) : new GridLength(340);

            if (_role == "Клиент" || _role == "Авторизованный клиент" || _role == "R003" || IsGuest)
            {
                FilterPanel.Visibility = Visibility.Collapsed;
                AdminPanel.Visibility = Visibility.Collapsed;
                BtnOrders.Visibility = Visibility.Collapsed;
                SupplierFilterPanel.Visibility = Visibility.Collapsed;
                ManufacturerFilterPanel.Visibility = Visibility.Collapsed;
            }
            else if (_role == "Менеджер" || _role == "R002")
            {
                FilterPanel.Visibility = Visibility.Visible;
                AdminPanel.Visibility = Visibility.Collapsed;
                BtnOrders.Visibility = Visibility.Visible;
                BtnOrders.Content = "Заказы";
                SupplierFilterPanel.Visibility = Visibility.Visible;
                ManufacturerFilterPanel.Visibility = Visibility.Visible;
            }
            else if (_role == "Администратор" || _role == "R001")
            {
                FilterPanel.Visibility = Visibility.Visible;
                AdminPanel.Visibility = Visibility.Visible;
                BtnOrders.Visibility = Visibility.Visible;
                BtnOrders.Content = "Заказы";
                SupplierFilterPanel.Visibility = Visibility.Visible;
                ManufacturerFilterPanel.Visibility = Visibility.Visible;
            }
        }

        private void LoadSuppliersAndManufacturers()
        {
            try
            {
                using (var db = new YpDan0101Entities1())
                {
                    var suppliers = db.Suppliers.ToList();
                    suppliers.Insert(0, new Suppliers { ID_Supplier = "ALL", Supplier_Name = "Все" });
                    CbSupplierFilter.ItemsSource = suppliers;

                    var manufacturers = db.Manufactures.ToList();
                    manufacturers.Insert(0, new Manufactures { ID_Manufacturer = "ALL", Manufacturer_Name = "Все" });
                    CbManufacturerFilter.ItemsSource = manufacturers;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки фильтров: " + ex.Message);
            }
        }

        private void LoadPvzList()
        {
            try
            {
                using (var db = new YpDan0101Entities1())
                {
                    var pvzList = db.PVZ.ToList();
                    CbPvz.ItemsSource = pvzList;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки списка ПВЗ: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadData()
        {
            try
            {
                using (var db = new YpDan0101Entities1())
                {
                    var products = db.Products.ToList();
                    _allProducts = new List<ProductItem>();

                    foreach (var p in products)
                    {
                        var sizes = db.C_Available_sizes_.Where(s => s.ID_Product == p.ID_Product).ToList();
                        double qty = sizes.Sum(s => s.Quantity_in_stock ?? 0);
                        double price = p.Price ?? 0;
                        double discount = p.Current_discount ?? 0;
                        double finalPrice = price - (price * discount / 100);

                        Brush bgColor = Brushes.White;
                        Brush textColor = Brushes.Black;
                        Brush priceColor = Brushes.Black;
                        Brush finalPriceColor = Brushes.Black;
                        TextDecorationCollection decoration = null;
                        Visibility finalPriceVis = Visibility.Collapsed;

                        if (qty == 0)
                        {
                            bgColor = Brushes.LightBlue;
                        }
                        else if (discount > 15)
                        {
                            bgColor = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2E8B57"));
                            textColor = Brushes.White;
                        }

                        // Старая цена — чёрная и зачёркнутая, новая — красная
                        if (discount > 0)
                        {
                            priceColor = Brushes.Black;
                            decoration = TextDecorations.Strikethrough;
                            finalPriceColor = Brushes.Red;
                            finalPriceVis = Visibility.Visible;
                        }

                        string photoName = string.IsNullOrWhiteSpace(p.Photo) || p.Photo.Trim() == "-"
                            ? "picture.png"
                            : p.Photo.Trim();

                        string searchPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", photoName);
                        if (!File.Exists(searchPath))
                            searchPath = Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.FullName, "Images", photoName);
                        if (!File.Exists(searchPath))
                            searchPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "picture.png");
                        if (!File.Exists(searchPath))
                            searchPath = Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.FullName, "Images", "picture.png");

                        _allProducts.Add(new ProductItem
                        {
                            ID = p.ID_Product,
                            ProductName = p.Product_name,
                            ProductDescription = p.Описание_товара,
                            ManufacturerName = p.Manufactures?.Manufacturer_Name ?? "",
                            SupplierName = p.Suppliers?.Supplier_Name ?? "",
                            UnitOfMeasurement = string.IsNullOrWhiteSpace(p.Unit_of_measurement) ? "шт" : p.Unit_of_measurement,
                            QuantityInStock = qty,
                            Photo = searchPath,
                            CategoryName = p.ProductCategories?.Category_Name ?? "",
                            DiscountText = discount.ToString("0") + "%",
                            ActiveDiscount = discount,
                            Price = price,
                            FinalPrice = finalPrice,
                            CardBackground = bgColor,
                            TextColor = textColor,
                            PriceColor = priceColor,
                            FinalPriceColor = finalPriceColor,
                            PriceDecoration = decoration,
                            FinalPriceVisibility = finalPriceVis,
                            BuyButtonVisibility = IsGuest ? Visibility.Collapsed : Visibility.Visible,
                            CategoryId = p.ID_Category,
                            SupplierId = p.ID_Supplier
                        });
                    }
                    ApplyFilters();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки: " + ex.Message, "Ошибка",
                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FilterChanged(object sender, EventArgs e) => ApplyFilters();

        private void ApplyFilters()
        {
            if (_allProducts == null) return;
            var filtered = _allProducts.AsEnumerable();

            string searchText = TbSearch.Text?.Trim().ToLower() ?? "";
            if (!string.IsNullOrEmpty(searchText))
            {
                filtered = filtered.Where(p =>
                (p.ProductName != null && p.ProductName.ToLower().Contains(searchText)) ||
                (p.ProductDescription != null && p.ProductDescription.ToLower().Contains(searchText)) ||
                (p.CategoryName != null && p.CategoryName.ToLower().Contains(searchText)) ||
                (p.ManufacturerName != null && p.ManufacturerName.ToLower().Contains(searchText)) ||
                (p.SupplierName != null && p.SupplierName.ToLower().Contains(searchText))
                );
            }

            if (CbDiscountFilter.SelectedIndex > 0)
            {
                int filterIndex = CbDiscountFilter.SelectedIndex;
                if (filterIndex == 1) filtered = filtered.Where(p => p.ActiveDiscount >= 0 && p.ActiveDiscount <= 11.99);
                else if (filterIndex == 2) filtered = filtered.Where(p => p.ActiveDiscount >= 12 && p.ActiveDiscount <= 18.99);
                else if (filterIndex == 3) filtered = filtered.Where(p => p.ActiveDiscount >= 19);
            }

            if (CbSupplierFilter.SelectedItem is Suppliers selectedSupplier && selectedSupplier.ID_Supplier != "ALL")
                filtered = filtered.Where(p => p.SupplierName == selectedSupplier.Supplier_Name);

            if (CbManufacturerFilter.SelectedItem is Manufactures selectedManufacturer && selectedManufacturer.ID_Manufacturer != "ALL")
                filtered = filtered.Where(p => p.ManufacturerName == selectedManufacturer.Manufacturer_Name);

            int sortIndex = CbSort.SelectedIndex;
            if (sortIndex == 1) filtered = filtered.OrderBy(p => p.Price);
            else if (sortIndex == 2) filtered = filtered.OrderByDescending(p => p.Price);
            else if (sortIndex == 3) filtered = filtered.OrderBy(p => p.QuantityInStock);
            else if (sortIndex == 4) filtered = filtered.OrderByDescending(p => p.QuantityInStock);
            else if (sortIndex == 5) filtered = filtered.OrderBy(p => p.ActiveDiscount);
            else if (sortIndex == 6) filtered = filtered.OrderByDescending(p => p.ActiveDiscount);

            LbProducts.ItemsSource = filtered.ToList();
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            CartService.Clear();
            new LoginWindow().Show();
            Close();
        }

        private void BtnProfile_Click(object sender, RoutedEventArgs e)
        {
            new ProfileWindow().ShowDialog();
            UpdateCartTotal();
        }

        private void BtnOrders_Click(object sender, RoutedEventArgs e)
        {
            OrdersWindow ordersWin = new OrdersWindow(_role, _login);
            ordersWin.ShowDialog();
            LoadData();
        }

        private void BtnAddToCart_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is ProductItem product)
            {
                if (product.QuantityInStock <= 0)
                {
                    MessageBox.Show("Товара нет в наличии на складе!", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (!CartService.AddToCart(product))
                {
                    MessageBox.Show("Нельзя добавить больше, чем есть на складе!", "Ограничение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                UpdateCartTotal();
            }
        }

        private void BtnIncreaseQty_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is CartItem item)
            {
                if (item.Quantity + 1 > item.MaxStock)
                {
                    MessageBox.Show("Больше нет на складе!", "Ограничение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                item.Quantity++;
                UpdateCartTotal();
            }
        }

        private void BtnDecreaseQty_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is CartItem item)
            {
                if (item.Quantity > 1) item.Quantity--;
                else CartService.CartItems.Remove(item);
                UpdateCartTotal();
            }
        }

        private void BtnRemoveFromCart_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is CartItem item)
            {
                CartService.CartItems.Remove(item);
                UpdateCartTotal();
            }
        }

        private void UpdateCartTotal()
        {
            double total = CartService.CartItems.Sum(x => x.TotalItemPrice);
            TbCartTotal.Text = $"Итого: {total:0.##} руб.";
        }

        private void BtnCreateOrder_Click(object sender, RoutedEventArgs e)
        {
            if (CartService.CartItems.Count == 0)
            {
                MessageBox.Show("Корзина пуста!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (CbPvz.SelectedItem == null)
            {
                MessageBox.Show("Пожалуйста, выберите пункт выдачи заказа!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new YpDan0101Entities1())
                {
                    var user = db.Users.FirstOrDefault(u => u.Login == _login);
                    if (user == null)
                    {
                        MessageBox.Show("Ошибка определения пользователя!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    var lastOrder = db.Orders.OrderByDescending(o => o.ID_Order).FirstOrDefault();
                    string newOrderId = "OR001";
                    if (lastOrder != null && lastOrder.ID_Order.Length > 2 &&
                    int.TryParse(lastOrder.ID_Order.Substring(2), out int num))
                    {
                        newOrderId = "OR" + (num + 1).ToString("D3");
                    }

                    var firstStatus = db.OrderStatuses.FirstOrDefault();
                    int maxCode = db.Orders.Any() ? (db.Orders.Max(o => (int?)o.Code) ?? 900) : 900;

                    string orderArticle = "";
                    foreach (var item in CartService.CartItems)
                    {
                        var p = db.Products.FirstOrDefault(x => x.ID_Product == item.ProductId);
                        if (p != null) orderArticle += p.Produckt_SKU + item.Quantity;
                    }

                    var selectedPvz = CbPvz.SelectedItem as PVZ;
                    var newOrder = new Orders
                    {
                        ID_Order = newOrderId,
                        Order_item_number = orderArticle,
                        Order_Date = DateTime.Now,
                        Delivery_Date = DateTime.Now.AddDays(3),
                        ID_PVZ = selectedPvz.ID_PVZ,
                        ID_User = user.ID_User,
                        Code = maxCode + 1,
                        ID_OrderStatus = firstStatus != null ? firstStatus.ID_OrderStatus : "ORS01"
                    };

                    db.Orders.Add(newOrder);

                    foreach (var item in CartService.CartItems)
                    {
                        int remainingToDeduct = item.Quantity;
                        var sizes = db.C_Available_sizes_
                        .Where(s => s.ID_Product == item.ProductId && s.Quantity_in_stock > 0)
                        .ToList();

                        foreach (var size in sizes)
                        {
                            if (remainingToDeduct <= 0) break;
                            int available = (int)(size.Quantity_in_stock ?? 0);
                            int deduct = Math.Min(available, remainingToDeduct);
                            size.Quantity_in_stock = available - deduct;
                            remainingToDeduct -= deduct;
                        }

                        db.OrderProduct.Add(new OrderProduct
                        {
                            ID_Order = newOrderId,
                            ID_Product = item.ProductId,
                            Quantity = item.Quantity
                        });
                    }

                    db.SaveChanges();
                    MessageBox.Show($"Заказ №{newOrderId} успешно оформлен! Код получения: {maxCode + 1}", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                    CartService.Clear();
                    UpdateCartTotal();
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при оформлении заказа:\n" + (ex.InnerException?.InnerException?.Message ?? ex.Message),
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAddProduct_Click(object sender, RoutedEventArgs e)
        {
            if (new ProductEditWindow().ShowDialog() == true) LoadData();
        }

        private void BtnEditProduct_Click(object sender, RoutedEventArgs e)
        {
            if (LbProducts.SelectedItem is ProductItem p)
            {
                if (new ProductEditWindow(p.ID).ShowDialog() == true) LoadData();
            }
            else
            {
                MessageBox.Show("Выберите товар для редактирования!", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnDeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            if (!(LbProducts.SelectedItem is ProductItem p))
            {
                MessageBox.Show("Выберите товар для удаления!", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (MessageBox.Show($"Вы действительно хотите удалить товар «{p.ProductName}»?", "Подтверждение удаления",
            MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new YpDan0101Entities1())
                {
                    bool inOrders = db.OrderProduct.Any(po => po.ID_Product == p.ID);
                    if (inOrders)
                    {
                        MessageBox.Show("Невозможно удалить товар, так как он присутствует в оформленных заказах!",
                        "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    var sizes = db.C_Available_sizes_.Where(s => s.ID_Product == p.ID).ToList();
                    if (sizes.Any())
                        db.C_Available_sizes_.RemoveRange(sizes);

                    var del = db.Products.FirstOrDefault(x => x.ID_Product == p.ID);
                    if (del != null)
                    {
                        db.Products.Remove(del);
                        db.SaveChanges();
                        LoadData();
                        MessageBox.Show("Товар успешно удалён.", "Информация",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при удалении товара:\n" + (ex.InnerException?.InnerException?.Message ?? ex.Message),
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ==================== РАСЧЕТ ЗАКУПКИ (БИБЛИОТЕКА) ====================

        private void BtnCalculateOrder_Click(object sender, RoutedEventArgs e)
        {
            if (!(LbProducts.SelectedItem is ProductItem p))
            {
                MessageBox.Show("Выберите товар для расчёта закупки!", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int count = 1;
            if (int.TryParse(TbOrderCount?.Text, out int parsed) && parsed > 0)
                count = parsed;
            else
            {
                MessageBox.Show("Введите корректное количество для закупки (целое положительное число)!",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int categoryId = ParseNumericId(p.CategoryId);
            int supplierId = ParseNumericId(p.SupplierId);

            if (categoryId < 1 || supplierId < 1)
            {
                MessageBox.Show("Не удалось определить категорию или поставщика товара для расчёта!",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                var calc = new Calculation();
                int result = calc.GetQuantityForOrder(
                    categoryId,
                    supplierId,
                    count,
                    (float)p.Price,
                    (float)p.ActiveDiscount
                );

                if (result == -1)
                {
                    MessageBox.Show("Некорректные данные для расчёта закупки.\n" +
                        "Проверьте количество, цену и скидку.",
                        "Ошибка расчёта", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                else
                {
                    MessageBox.Show(
                        $"Расчёт закупки для товара:\n" +
                        $"— Наименование: {p.ProductName}\n" +
                        $"— Количество для заказа: {count}\n" +
                        $"— Цена: {p.Price:0.##} руб.\n" +
                        $"— Скидка: {p.ActiveDiscount:0}%\n" +
                        $"— Категория (ID): {categoryId}\n" +
                        $"— Поставщик (ID): {supplierId}\n\n" +
                        $"ИТОГО условных единиц к закупке: {result}",
                        "Результат расчёта закупки", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при расчёте закупки:\n" + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private int ParseNumericId(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            string digits = new string(id.Where(char.IsDigit).ToArray());
            if (int.TryParse(digits, out int number) && number > 0)
                return number;
            return -1;
        }
    }
}