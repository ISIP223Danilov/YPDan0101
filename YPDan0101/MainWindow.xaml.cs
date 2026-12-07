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
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace YPDan0101
{
    public partial class MainWindow : Window
    {
        // Твой контекст базы данных (имя может отличаться, проверь в Model1.Context.cs)
        private YPDAn0101Entities2 db = new YPDAn0101Entities2();

        public MainWindow()
        {
            InitializeComponent();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string login = TbLogin.Text.Trim();
            string password = PbPassword.Password.Trim();

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Введите логин и пароль!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Ищем пользователя в БД (используем LINQ)
            var user = db.Users_.FirstOrDefault(u => u.Login == login && u.Password == password);

            if (user != null)
            {
                // Передаем ФИО и Название роли в каталог
                string roleName = user.Roles_.RoleName; // Добавили _ к Roles
                string fio = user.FIO;

                CatalogWindow catalog = new CatalogWindow(roleName, fio);
                catalog.Show();
                this.Close(); // Закрываем окно логина
            }
            else
            {
                MessageBox.Show("Неверный логин или пароль!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnGuest_Click(object sender, RoutedEventArgs e)
        {
            CatalogWindow catalog = new CatalogWindow("Гость", "Гость");
            catalog.Show();
            this.Close();
        }
    }
}
