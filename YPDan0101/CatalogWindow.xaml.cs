using System;
using System.Collections.Generic;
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
using Path = System.IO.Path;
using System.IO;

namespace YPDan0101
{
    public partial class CatalogWindow : Window
    {
        private YpDan0101Entities db = new YpDan0101Entities();

        public CatalogWindow(string role, string fio)
        {
            InitializeComponent();
            TbRole.Text = $"Роль: {role}";
            TbUserFIO.Text = $"Пользователь: {fio}";

            LoadData();
        }

        private void LoadData()
        {
            var productsFromDb = db.Products.ToList();
            var viewModelList = new List<ProductViewModel>();

            foreach (var p in productsFromDb)
            {
                // ИСПРАВЛЕНИЕ: Путь к папке "picture" и заглушка "picture.png"
                string imgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "picture", p.Photo ?? "picture.png");

                // Если файла нет, ставим заглушку
                if (!System.IO.File.Exists(imgPath))
                {
                    imgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "picture", "picture.png");
                }

                // Подсчет остатков (если красное - замени на нужное свойство, как обсуждали)
                int totalStock = 0;
                var sizesProperty = p.C_Available_sizes_;
                if (sizesProperty != null)
                {
                    totalStock = sizesProperty.Sum(s => (int)(s.Quantity_in_stock ?? 0));
                }

                viewModelList.Add(new ProductViewModel
                {
                    ProductName = p.Product_name,
                    // Если тут ошибка, проверь название поля в Products.cs (Описание_товара)
                    Description = p.Описание_товара,

                    CategoryName = p.ProductCategories?.Category_Name ?? "Без категории",
                    ManufacturerName = p.Manufactures?.Manufacturer_Name ?? "Неизвестно",
                    SupplierName = p.Suppliers?.Supplier_Name ?? "Неизвестно",

                    Price = (decimal)p.Price,
                    Discount = (int)(p.Current_discount ?? 0),
                    UnitName = p.Unit_of_measurement,
                    Stock = totalStock,
                    PhotoPath = imgPath
                });
            }

            IcProducts.ItemsSource = viewModelList;
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            MainWindow loginWindow = new MainWindow();
            loginWindow.Show();
            this.Close();
        }
    }

    public class ProductViewModel
    {
        public string ProductName { get; set; }
        public string CategoryName { get; set; }
        public string Description { get; set; }
        public string ManufacturerName { get; set; }
        public string SupplierName { get; set; }
        public decimal Price { get; set; }
        public int Discount { get; set; }
        public string UnitName { get; set; }
        public int Stock { get; set; }
        public string PhotoPath { get; set; }

        public decimal FinalPrice => Price * (1 - (decimal)Discount / 100);
        public bool IsHighDiscount => Discount > 15;
        public bool IsOutOfStock => Stock == 0;
    }
}