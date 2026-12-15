using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using YPDan0101;
using YPDan0101.Pages;


namespace YPDan0101.Pages
{
    public partial class OrderEditWindow : Window
    {
        private readonly string _editOrderId;

        // Конструктор для ДОБАВЛЕНИЯ нового заказа
        public OrderEditWindow()
        {
            InitializeComponent();
            _editOrderId = null;
            TbHeader.Text = "Добавление заказа";
            Title = "Добавление заказа";

            LoadLists();
            DpOrderDate.SelectedDate = DateTime.Now;
            DpDeliveryDate.SelectedDate = DateTime.Now.AddDays(3);

            try
            {
                using (var db = new YpDan0101Entities1())
                {
                    double maxCode = db.Orders.Any() ? (db.Orders.Max(o => o.Code) ?? 900) : 900;
                    TbRetrievalCode.Text = (maxCode + 1).ToString("0");
                }
            }
            catch
            {
                TbRetrievalCode.Text = "901";
            }
        }

        // Конструктор для РЕДАКТИРОВАНИЯ существующего заказа
        public OrderEditWindow(string orderId)
        {
            InitializeComponent();
            _editOrderId = orderId;
            TbHeader.Text = $"Редактирование заказа № {orderId}";
            Title = $"Редактирование заказа № {orderId}";

            LoadLists();
            LoadOrderData();
        }

        private void LoadLists()
        {
            try
            {
                using (var db = new YpDan0101Entities1())
                {
                    // Статусы
                    var statuses = db.OrderStatuses.ToList().Select(s => new
                    {
                        ID = s.ID_OrderStatus,
                        Name = s.GetType().GetProperties()
                            .Where(p => p.PropertyType == typeof(string) && p.Name != "ID_OrderStatus")
                            .Select(p => p.GetValue(s)?.ToString())
                            .FirstOrDefault() ?? s.ID_OrderStatus
                    }).ToList();

                    CbStatus.ItemsSource = statuses;
                    CbStatus.DisplayMemberPath = "Name";
                    CbStatus.SelectedValuePath = "ID";
                    if (statuses.Count > 0) CbStatus.SelectedIndex = 0;

                    // Клиенты
                    var users = db.Users.ToList().Select(u => new
                    {
                        ID = u.ID_User,
                        Name = string.Join(" ", u.GetType().GetProperties()
                            .Where(p => p.PropertyType == typeof(string)
                                && !p.Name.StartsWith("ID_")
                                && p.Name != "Login"
                                && p.Name != "Password")
                            .Select(p => p.GetValue(u)?.ToString())
                            .Where(v => !string.IsNullOrWhiteSpace(v)))
                    }).ToList();

                    CbClient.ItemsSource = users;
                    CbClient.DisplayMemberPath = "Name";
                    CbClient.SelectedValuePath = "ID";
                    if (users.Count > 0) CbClient.SelectedIndex = 0;

                    // Пункты выдачи
                    var pvzList = db.PVZ.ToList().Select(p => new
                    {
                        ID = p.ID_PVZ,
                        Name = string.Join(", ", p.GetType().GetProperties()
                            .Where(prop => prop.PropertyType == typeof(string) && prop.Name != "ID_PVZ")
                            .Select(prop => prop.GetValue(p)?.ToString())
                            .Where(v => !string.IsNullOrWhiteSpace(v)))
                    }).ToList();

                    CbPvz.ItemsSource = pvzList;
                    CbPvz.DisplayMemberPath = "Name";
                    CbPvz.SelectedValuePath = "ID";
                    if (pvzList.Count > 0) CbPvz.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки списков: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadOrderData()
        {
            try
            {
                using (var db = new YpDan0101Entities1())
                {
                    var order = db.Orders.FirstOrDefault(o => o.ID_Order == _editOrderId);
                    if (order != null)
                    {
                        TbArticle.Text = order.Order_item_number;
                        CbStatus.SelectedValue = order.ID_OrderStatus;
                        CbClient.SelectedValue = order.ID_User;
                        CbPvz.SelectedValue = order.ID_PVZ;
                        DpOrderDate.SelectedDate = order.Order_Date;
                        DpDeliveryDate.SelectedDate = order.Delivery_Date;
                        TbRetrievalCode.Text = (order.Code ?? 0).ToString("0");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки заказа: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (CbStatus.SelectedValue == null || CbClient.SelectedValue == null || CbPvz.SelectedValue == null)
            {
                MessageBox.Show("Заполните статус, клиента и пункт выдачи!", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!double.TryParse(TbRetrievalCode.Text.Trim(), out double code))
            {
                MessageBox.Show("Код получения должен быть числом!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new YpDan0101Entities1())
                {
                    if (_editOrderId == null)
                    {
                        var lastOrder = db.Orders.OrderByDescending(o => o.ID_Order).FirstOrDefault();
                        string newId = "OR001";
                        if (lastOrder != null && lastOrder.ID_Order.Length > 2 &&
                            int.TryParse(lastOrder.ID_Order.Substring(2), out int num))
                        {
                            newId = "OR" + (num + 1).ToString("D3");
                        }

                        db.Orders.Add(new Orders
                        {
                            ID_Order = newId,
                            ID_OrderStatus = CbStatus.SelectedValue.ToString(),
                            ID_User = CbClient.SelectedValue.ToString(),
                            ID_PVZ = CbPvz.SelectedValue.ToString(),
                            Order_Date = DpOrderDate.SelectedDate ?? DateTime.Now,
                            Delivery_Date = DpDeliveryDate.SelectedDate ?? DateTime.Now.AddDays(3),
                            Code = code,
                            Order_item_number = TbArticle.Text.Trim()
                        });
                    }
                    else
                    {
                        var order = db.Orders.FirstOrDefault(o => o.ID_Order == _editOrderId);
                        if (order != null)
                        {
                            order.Order_item_number = TbArticle.Text.Trim();
                            order.ID_OrderStatus = CbStatus.SelectedValue.ToString();
                            order.ID_User = CbClient.SelectedValue.ToString();
                            order.ID_PVZ = CbPvz.SelectedValue.ToString();
                            order.Order_Date = DpOrderDate.SelectedDate;
                            order.Delivery_Date = DpDeliveryDate.SelectedDate;
                            order.Code = code;
                        }
                    }

                    db.SaveChanges();
                    MessageBox.Show("Данные заказа сохранены!", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                    Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения:\n" + (ex.InnerException?.InnerException?.Message ?? ex.Message),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}