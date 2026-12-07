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
        // Используем правильное имя твоего контекста БД
        private YPDAn0101Entities2 db = new YPDAn0101Entities2();

        public CatalogWindow(string role, string fio)
        {
            InitializeComponent();
            TbRole.Text = $"Роль: {role}";
            TbUserFIO.Text = $"Пользователь: {fio}";

            LoadData();
        }

        private void LoadData()
        {
            // Загружаем товары из БД (обрати внимание на db.Products_)
            var productsFromDb = db.Products_.ToList();
            var viewModelList = new List<ProductViewModel>();

            foreach (var p in productsFromDb)
            {
                // Формируем путь к картинке
                string imgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", p.Photo ?? "picture.png");

                // Если файла нет, ставим заглушку
                if (!System.IO.File.Exists(imgPath))
                {
                    imgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "picture.png");
                }

                viewModelList.Add(new ProductViewModel
                {
                    ProductName = p.Product_name,
                    CategoryName = p.ProductCategories_?.Category_Name ?? "Без категории",
                    Description = p.Product_description,
                    ManufacturerName = p.Manufactures_?.Manufacturer_Name ?? "Неизвестно",
                    SupplierName = p.Suppliers_?.Supplier_Name ?? "Неизвестно",

                    // Явное приведение типов (запятые в конце строк обязательны!)
                    Price = (decimal)p.Price,
                    Discount = (int)(p.Current_discount ?? 0),
                    UnitName = p.Unit_of_measurement,
                    Stock = (int)p.Quantity_in_stock,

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

    // Класс для маппинга данных для XAML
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

        // Вычисляемые свойства для XAML
        public decimal FinalPrice => Price * (1 - (decimal)Discount / 100);
        public bool IsHighDiscount => Discount > 15;
        public bool IsOutOfStock => Stock == 0;
    }
}