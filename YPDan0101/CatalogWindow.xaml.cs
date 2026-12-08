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
                // 1. Формируем имя файла (заменяем .jpg на .png, так как у тебя в папке png)
                string fileName = p.Photo ?? "picture.png";
                string imgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "picture", fileName.Replace(".jpg", ".png"));

                // 2. Загружаем картинку. Если файла нет - берем заглушку picture.png
                BitmapImage productImage = null;
                if (System.IO.File.Exists(imgPath))
                {
                    productImage = new BitmapImage(new Uri(imgPath));
                }
                else
                {
                    // Если нет картинки товара, ставим заглушку
                    string stubPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "picture", "picture.png");
                    if (System.IO.File.Exists(stubPath))
                    {
                        productImage = new BitmapImage(new Uri(stubPath));
                    }
                }

                // 3. Считаем остатки
                int totalStock = 0;
                if (p.C_Available_sizes_ != null)
                {
                    totalStock = p.C_Available_sizes_.Sum(s => (int)(s.Quantity_in_stock ?? 0));
                }

                // 4. Добавляем в список
                viewModelList.Add(new ProductViewModel
                {
                    ProductName = p.Product_name,
                    Description = p.Описание_товара,
                    CategoryName = p.ProductCategories?.Category_Name ?? "Без категории",
                    ManufacturerName = p.Manufactures?.Manufacturer_Name ?? "Неизвестно",
                    SupplierName = p.Suppliers?.Supplier_Name ?? "Неизвестно",
                    Price = (decimal)p.Price,
                    Discount = (int)(p.Current_discount ?? 0),
                    UnitName = p.Unit_of_measurement,
                    Stock = totalStock,
                    ProductImage = productImage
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

        // ТЕПЕРЬ ТУТ ХРАНИТСЯ КАРТИНКА (BitmapImage), а не строка пути
        public BitmapImage ProductImage { get; set; }

        public decimal FinalPrice => Price * (1 - (decimal)Discount / 100);
        public bool IsHighDiscount => Discount > 15;
        public bool IsOutOfStock => Stock == 0;
    }
}