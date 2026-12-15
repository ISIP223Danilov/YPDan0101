using System.Linq;
using System.Windows;

namespace YPDan0101.Pages
{
    public partial class ProfileWindow : Window
    {
        private string _login;

        public ProfileWindow()
        {
            InitializeComponent();
        }

        public ProfileWindow(string login, string fio) : this()
        {
            _login = login;
            TbFio.Text = fio;
        }

        private void BtnChangePass_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(PbOldPass.Password) || string.IsNullOrWhiteSpace(PbNewPass.Password))
            {
                MessageBox.Show("Заполните оба поля пароля!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrEmpty(_login))
            {
                MessageBox.Show("Логин не передан.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            using (var db = new YpDan0101Entities1())
            {
                var user = db.Users.FirstOrDefault(u => u.Login == _login);
                if (user != null)
                {
                    if (user.Password == PbOldPass.Password)
                    {
                        user.Password = PbNewPass.Password;
                        db.SaveChanges();
                        MessageBox.Show("Пароль успешно изменен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show("Текущий пароль введен неверно!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private void BtnRemoveFromCart_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Удаление из корзины (заглушка).");
        }

        private void BtnClearCart_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Очистка корзины (заглушка).");
        }
    }
}