using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace YPDan0101.Pages
{
    public class OrderViewItem
    {
        public string ID_Order { get; set; }
        public string ID_User { get; set; }
        public string OrderNumberText { get; set; }
        public string StatusName { get; set; }
        public string ID_OrderStatus { get; set; }
        public string ClientFio { get; set; }
        public string ClientFioText { get; set; }
        public Visibility ClientVisibility { get; set; }
        public string DatesText { get; set; }
        public string PvzAddressText { get; set; }
        public string ProductsListText { get; set; }
        public string RetrievalCode { get; set; }
        public double TotalSum { get; set; }
        public string TotalSumText { get; set; }
    }

    public partial class OrdersWindow : Window
    {
        private readonly string _role;
        private readonly string _login;
        private string _currentUserId;
        private List<OrderViewItem> _allOrders;

        public OrdersWindow()
        {
            InitializeComponent();
        }

        public OrdersWindow(string role, string login)
        {
            InitializeComponent();
            _role = role;
            _login = login;

            SetupRole();
            LoadStatuses();
            LoadOrders();
        }

        private bool IsClient => _role == "R003" || _role == "Клиент" || _role == "Авторизованный клиент";
        private bool IsAdmin => _role == "R001" || _role == "Администратор";

        private void SetupRole()
        {
            if (IsClient)
            {
                Title = "Ваши заказы";
                TbWindowHeader.Text = "Ваши заказы";
                FilterOrderPanel.Visibility = Visibility.Collapsed;
                AdminOrderPanel.Visibility = Visibility.Collapsed;
            }
            else if (IsAdmin)
            {
                Title = "Все заказы";
                TbWindowHeader.Text = "Все заказы";
                FilterOrderPanel.Visibility = Visibility.Visible;
                AdminOrderPanel.Visibility = Visibility.Visible;
            }
            else
            {
                Title = "Все заказы";
                TbWindowHeader.Text = "Все заказы";
                FilterOrderPanel.Visibility = Visibility.Visible;
                AdminOrderPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void LoadStatuses()
        {
            try
            {
                using (var db = new YpDan0101Entities1())
                {
                    var statuses = db.OrderStatuses.ToList()
                        .Select(s => new
                        {
                            ID_OrderStatus = s.ID_OrderStatus,
                            Name = s.GetType().GetProperties()
                                .Where(p => p.PropertyType == typeof(string) && p.Name != "ID_OrderStatus")
                                .Select(p => p.GetValue(s)?.ToString())
                                .FirstOrDefault() ?? s.ID_OrderStatus
                        }).ToList();

                    CbStatuses.ItemsSource = statuses;
                    CbStatuses.DisplayMemberPath = "Name";
                    CbStatuses.SelectedValuePath = "ID_OrderStatus";
                    if (statuses.Count > 0) CbStatuses.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки статусов: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadOrders()
        {
            try
            {
                using (var db = new YpDan0101Entities1())
                {
                    var currentUser = db.Users.FirstOrDefault(u => u.Login == _login);
                    _currentUserId = currentUser?.ID_User;

                    var query = db.Orders.AsQueryable();

                    if (IsClient && !string.IsNullOrEmpty(_currentUserId))
                    {
                        query = query.Where(o => o.ID_User == _currentUserId);
                    }

                    var ordersList = query.OrderByDescending(o => o.ID_Order).ToList();
                    _allOrders = new List<OrderViewItem>();

                    foreach (var o in ordersList)
                    {
                        var user = db.Users.FirstOrDefault(u => u.ID_User == o.ID_User);
                        var status = db.OrderStatuses.FirstOrDefault(s => s.ID_OrderStatus == o.ID_OrderStatus);
                        var pvz = db.PVZ.FirstOrDefault(p => p.ID_PVZ == o.ID_PVZ);

                        var orderItems = db.OrderProduct.Where(po => po.ID_Order == o.ID_Order).ToList();
                        var productNames = new List<string>();
                        double totalSum = 0;

                        foreach (var item in orderItems)
                        {
                            var prod = db.Products.FirstOrDefault(p => p.ID_Product == item.ID_Product);
                            if (prod != null)
                            {
                                double price = prod.Price ?? 0;
                                double discount = prod.Current_discount ?? 0;
                                double qty = item.Quantity ?? 1;
                                double finalPrice = price - (price * discount / 100.0);

                                totalSum += finalPrice * qty;
                                productNames.Add($"{prod.Product_name} ({qty:0} шт.)");
                            }
                        }

                        string statusText = status != null
                            ? (status.GetType().GetProperties()
                                .Where(p => p.PropertyType == typeof(string) && p.Name != "ID_OrderStatus")
                                .Select(p => p.GetValue(status)?.ToString())
                                .FirstOrDefault() ?? o.ID_OrderStatus)
                            : o.ID_OrderStatus;

                        string clientFio = user != null
                            ? string.Join(" ", user.GetType().GetProperties()
                                .Where(p => p.PropertyType == typeof(string)
                                    && !p.Name.StartsWith("ID_")
                                    && p.Name != "Login"
                                    && p.Name != "Password")
                                .Select(p => p.GetValue(user)?.ToString())
                                .Where(v => !string.IsNullOrWhiteSpace(v)))
                            : "";

                        string pvzText = pvz != null
                            ? string.Join(", ", pvz.GetType().GetProperties()
                                .Where(prop => prop.PropertyType == typeof(string) && prop.Name != "ID_PVZ")
                                .Select(prop => prop.GetValue(pvz)?.ToString())
                                .Where(v => !string.IsNullOrWhiteSpace(v)))
                            : o.ID_PVZ;

                        string orderDateStr = o.Order_Date.HasValue ? o.Order_Date.Value.ToString("dd.MM.yyyy") : "не указана";
                        string deliveryDateStr = o.Delivery_Date.HasValue ? o.Delivery_Date.Value.ToString("dd.MM.yyyy") : "не указана";

                        _allOrders.Add(new OrderViewItem
                        {
                            ID_Order = o.ID_Order,
                            ID_User = o.ID_User,
                            OrderNumberText = $"Заказ № {o.ID_Order}",
                            StatusName = statusText,
                            ID_OrderStatus = o.ID_OrderStatus,
                            ClientFio = clientFio,
                            ClientFioText = !string.IsNullOrEmpty(clientFio) ? $"Клиент: {clientFio}" : "",
                            ClientVisibility = IsClient ? Visibility.Collapsed : Visibility.Visible,
                            DatesText = $"Дата заказа: {orderDateStr}  |  Дата доставки: {deliveryDateStr}",
                            PvzAddressText = $"Пункт выдачи: {pvzText}",
                            ProductsListText = productNames.Count > 0
                                ? "Состав: " + string.Join(", ", productNames)
                                : $"Артикул заказа: {o.Order_item_number}",
                            RetrievalCode = o.Code.HasValue ? o.Code.Value.ToString("0") : "0",
                            TotalSum = totalSum,
                            TotalSumText = $"Сумма: {totalSum:0.##} руб."
                        });
                    }

                    ApplyOrderFilters();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки заказов: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // --- ПОИСК, ФИЛЬТРАЦИЯ И СОРТИРОВКА ---
        private void FilterChanged(object sender, EventArgs e) => ApplyOrderFilters();

        private void ApplyOrderFilters()
        {
            if (_allOrders == null) return;

            var filtered = _allOrders.AsEnumerable();

            if (!IsClient && ChkMyOrders.IsChecked == true && !string.IsNullOrEmpty(_currentUserId))
            {
                filtered = filtered.Where(o => o.ID_User == _currentUserId);
            }

            string search = TbSearchOrder.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(search))
            {
                filtered = filtered.Where(o =>
                    (o.ID_Order != null && o.ID_Order.ToLower().Contains(search)) ||
                    (o.ClientFio != null && o.ClientFio.ToLower().Contains(search)) ||
                    (o.ProductsListText != null && o.ProductsListText.ToLower().Contains(search))
);
            }
            int priceIndex = CbPriceFilter.SelectedIndex;
            if (priceIndex == 1)
                filtered = filtered.Where(o => o.TotalSum < 5000);
            else if (priceIndex == 2)
                filtered = filtered.Where(o => o.TotalSum >= 5000 && o.TotalSum <= 15000);
            else if (priceIndex == 3)
                filtered = filtered.Where(o => o.TotalSum > 15000);
            int sortIndex = CbSortOrder.SelectedIndex;
            if (sortIndex == 1) filtered = filtered.OrderBy(o => o.TotalSum);
            else if (sortIndex == 2) filtered = filtered.OrderByDescending(o => o.TotalSum);
            else if (sortIndex == 3) filtered = filtered.OrderBy(o => o.ID_Order);
            else if (sortIndex == 4) filtered = filtered.OrderByDescending(o => o.ID_Order);
            else if (sortIndex == 5) filtered = filtered.OrderBy(o => o.ClientFio);
            LbOrders.ItemsSource = filtered.ToList();
        }
        // --- УПРАВЛЕНИЕ ЗАКАЗАМИ (ТОЛЬКО АДМИНИСТРАТОР) ---
        private void BtnSaveStatus_Click(object sender, RoutedEventArgs e)
        {
            if (LbOrders.SelectedItem is OrderViewItem selected && CbStatuses.SelectedValue != null)
            {
                try
                {
                    using (var db = new YpDan0101Entities1())
                    {
                        var order = db.Orders.FirstOrDefault(o => o.ID_Order == selected.ID_Order);
                        if (order != null)
                        {
                            order.ID_OrderStatus = CbStatuses.SelectedValue.ToString();
                            db.SaveChanges();
                            MessageBox.Show("Статус заказа обновлен!", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                            LoadOrders();
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка при обновлении статуса: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("Выберите заказ из списка!", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        private void BtnAddOrder_Click(object sender, RoutedEventArgs e)
        {
            if (!IsAdmin) return;
            var win = new OrderEditWindow();
            if (win.ShowDialog() == true)
            {
                LoadOrders();
            }
        }
        private void BtnEditOrder_Click(object sender, RoutedEventArgs e)
        {
            if (!IsAdmin) return;
            if (LbOrders.SelectedItem is OrderViewItem selected)
            {
                var win = new OrderEditWindow(selected.ID_Order);
                if (win.ShowDialog() == true)
                {
                    LoadOrders();
                }
            }
            else
            {
                MessageBox.Show("Выберите заказ для редактирования!", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        private void LbOrders_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (!IsAdmin) return;
            if (LbOrders.SelectedItem is OrderViewItem selected)
            {
                var win = new OrderEditWindow(selected.ID_Order);
                if (win.ShowDialog() == true)
                {
                    LoadOrders();
                }
            }
        }
        private void BtnDeleteOrder_Click(object sender, RoutedEventArgs e)
        {
            if (!IsAdmin) return;
            if (LbOrders.SelectedItem is OrderViewItem selected)
            {
                if (MessageBox.Show($"Удалить заказ №{selected.ID_Order}?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (var db = new YpDan0101Entities1())
                        {
                            var items = db.OrderProduct.Where(op => op.ID_Order == selected.ID_Order).ToList();
                            if (items.Any())
                            {
                                db.OrderProduct.RemoveRange(items);
                            }
                            var order = db.Orders.FirstOrDefault(o => o.ID_Order == selected.ID_Order);
                            if (order != null)
                            {
                                db.Orders.Remove(order);
                                db.SaveChanges();
                            }
                        }
                        LoadOrders();
                        MessageBox.Show("Заказ успешно удален!", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Ошибка при удалении заказа:\n" + (ex.InnerException?.InnerException?.Message ?? ex.Message),
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите заказ для удаления!", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}