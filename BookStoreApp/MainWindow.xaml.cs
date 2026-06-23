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
using System.Data.SqlClient;
using System.Globalization;


namespace BookStoreApp
{
    public partial class MainWindow : Window
    {
        private string connectionString = @"Server=localhost;Database=Bookstore;Trusted_Connection=True;";

        private List<Product> allProducts = new List<Product>();

        public MainWindow()
        {
            InitializeComponent();

            SetupUserInterfaceByRole();
            LoadProducts();
        }

        private void SetupUserInterfaceByRole()
        {
            string role = UserSession.Role;

            UserInfoText.Text = UserSession.FullName + " (" + GetRoleName(role) + ")";

            bool isAdmin = role == "Admin";
            bool isManager = role == "Manager";

            SearchPanel.Visibility = (isAdmin || isManager) ? Visibility.Visible : Visibility.Collapsed;

            OrdersButton.Visibility = (isAdmin || isManager) ? Visibility.Visible : Visibility.Collapsed;

            AddProductButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            EditProductButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            DeleteProductButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        }

        private string GetRoleName(string role)
        {
            if (role == "Admin")
                return "Администратор";

            if (role == "Manager")
                return "Менеджер";

            if (role == "Client")
                return "Клиент";

            if (role == "Guest")
                return "Гость";

            return role;
        }

        private void LoadProducts()
        {
            allProducts.Clear();

            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            ProductID,
                            Article,
                            ProductName,
                            Category,
                            Description,
                            Manufacturer,
                            Supplier,
                            Price,
                            Unit,
                            StockQuantity,
                            Discount,
                            Image
                        FROM Products";

                    SqlCommand command = new SqlCommand(query, connection);
                    SqlDataReader reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        Product product = new Product();

                        product.ProductID = GetInt(reader, "ProductID");
                        product.Article = GetString(reader, "Article");
                        product.ProductName = GetString(reader, "ProductName");
                        product.Category = GetString(reader, "Category");
                        product.Description = GetString(reader, "Description");
                        product.Manufacturer = GetString(reader, "Manufacturer");
                        product.Supplier = GetString(reader, "Supplier");
                        product.Price = GetDecimal(reader, "Price");
                        product.Unit = GetString(reader, "Unit");
                        product.StockQuantity = GetInt(reader, "StockQuantity");
                        product.Discount = GetDouble(reader, "Discount");
                        product.Image = GetString(reader, "Image");

                        allProducts.Add(product);
                    }
                }

                ApplyFiltersAndSorting();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки товаров:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private string GetString(SqlDataReader reader, string columnName)
        {
            if (reader[columnName] == DBNull.Value)
                return "";

            return reader[columnName].ToString();
        }

        private int GetInt(SqlDataReader reader, string columnName)
        {
            if (reader[columnName] == DBNull.Value)
                return 0;

            return Convert.ToInt32(reader[columnName]);
        }

        private decimal GetDecimal(SqlDataReader reader, string columnName)
        {
            if (reader[columnName] == DBNull.Value)
                return 0;

            return Convert.ToDecimal(reader[columnName]);
        }

        private double GetDouble(SqlDataReader reader, string columnName)
        {
            if (reader[columnName] == DBNull.Value)
                return 0;

            return Convert.ToDouble(reader[columnName]);
        }

        private void ApplyFiltersAndSorting()
        {
            IEnumerable<Product> result = allProducts;

            bool canUseSearchFilterSort =
                UserSession.Role == "Admin" ||
                UserSession.Role == "Manager";

            if (canUseSearchFilterSort)
            {
                string searchText = SearchTextBox.Text.Trim().ToLower();

                if (searchText != "")
                {
                    result = result.Where(product =>
                        product.Article.ToLower().Contains(searchText) ||
                        product.ProductName.ToLower().Contains(searchText) ||
                        product.Category.ToLower().Contains(searchText) ||
                        product.Description.ToLower().Contains(searchText) ||
                        product.Manufacturer.ToLower().Contains(searchText) ||
                        product.Supplier.ToLower().Contains(searchText));
                }

                int discountFilterIndex = DiscountFilterBox.SelectedIndex;

                if (discountFilterIndex == 1)
                {
                    result = result.Where(product =>
                        product.Discount >= 0 &&
                        product.Discount < 13);
                }
                else if (discountFilterIndex == 2)
                {
                    result = result.Where(product =>
                        product.Discount >= 13 &&
                        product.Discount < 17);
                }
                else if (discountFilterIndex == 3)
                {
                    result = result.Where(product =>
                        product.Discount >= 17);
                }

                int sortIndex = SortBox.SelectedIndex;

                if (sortIndex == 1)
                {
                    result = result.OrderBy(product => product.Price);
                }
                else if (sortIndex == 2)
                {
                    result = result.OrderByDescending(product => product.Price);
                }
                else if (sortIndex == 3)
                {
                    result = result.OrderBy(product => product.StockQuantity);
                }
                else if (sortIndex == 4)
                {
                    result = result.OrderByDescending(product => product.StockQuantity);
                }
            }

            List<Product> visibleProducts = result.ToList();

            ProductsListBox.ItemsSource = visibleProducts;

            CountText.Text = "Найдено товаров: " + visibleProducts.Count + " из " + allProducts.Count;
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFiltersAndSorting();
        }

        private void FilterOrSort_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (ProductsListBox != null)
            {
                ApplyFiltersAndSorting();
            }
        }

        private void ProductsListBox_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (UserSession.Role != "Admin")
                return;

            Product selectedProduct = ProductsListBox.SelectedItem as Product;

            if (selectedProduct == null)
                return;

            MessageBox.Show(
                "Редактирование товара будет сделано в следующем окне.\n\nВыбран товар: " + selectedProduct.ProductName,
                "Редактирование",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            OrdersWindow ordersWindow = new OrdersWindow();
            ordersWindow.Owner = this;
            ordersWindow.ShowDialog();
        }

        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            AddProductWindow win = new AddProductWindow();
            win.Owner = this;

            if (win.ShowDialog() == true)
            {
                LoadProducts(); // обновить список
            }
        }

        private void EditProductButton_Click(object sender, RoutedEventArgs e)
        {
            Product selected = ProductsListBox.SelectedItem as Product;

            if (selected == null)
            {
                MessageBox.Show("Выберите товар");
                return;
            }

            EditProductWindow win = new EditProductWindow(selected.ProductID);
            win.Owner = this;

            if (win.ShowDialog() == true)
            {
                LoadProducts(); // обновление списка
            }
        }

        private void DeleteProductButton_Click(object sender, RoutedEventArgs e)
        {
            Product selected = ProductsListBox.SelectedItem as Product;

            if (selected == null)
            {
                MessageBox.Show("Выберите товар");
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                "Удалить товар " + selected.ProductName + "?",
                "Подтверждение",
                MessageBoxButton.YesNo);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string query = "DELETE FROM Products WHERE ProductID = @id";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@id", selected.ProductID);

                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Удалено!");

                LoadProducts(); // обновить список
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            UserSession.Clear();

            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();

            this.Close();
        }
    }

    public class Product
    {
        public int ProductID { get; set; }
        public string Article { get; set; }
        public string ProductName { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public string Manufacturer { get; set; }
        public string Supplier { get; set; }
        public decimal Price { get; set; }
        public string Unit { get; set; }
        public int StockQuantity { get; set; }
        public double Discount { get; set; }
        public string Image { get; set; }

        public bool HasDiscount
        {
            get
            {
                return Discount > 0;
            }
        }

        public decimal FinalPrice
        {
            get
            {
                return Price - Price * ((decimal)Discount / 100);
            }
        }

        public string HeaderLine
        {
            get
            {
                return Category + " | " + ProductName;
            }
        }

        public string DescriptionLine
        {
            get
            {
                return "Описание товара: " + Description;
            }
        }

        public string ManufacturerLine
        {
            get
            {
                return "Производитель: " + Manufacturer;
            }
        }

        public string SupplierLine
        {
            get
            {
                return "Поставщик: " + Supplier;
            }
        }

        public string PriceLine
        {
            get
            {
                return "Цена: " + Price.ToString("0.00") + " ₽";
            }
        }

        public string FinalPriceLine
        {
            get
            {
                return "Итоговая цена: " + FinalPrice.ToString("0.00") + " ₽";
            }
        }

        public string UnitLine
        {
            get
            {
                return "Единица измерения: " + Unit;
            }
        }

        public string StockLine
        {
            get
            {
                return "Количество на складе: " + StockQuantity;
            }
        }

        public string DiscountLine
        {
            get
            {
                if (Discount <= 0)
                    return "нет";

                return Discount.ToString("0.##") + "%";
            }
        }
    }

    public class ProductBackgroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            Product product = value as Product;

            if (product == null)
                return Brushes.White;

            if (product.StockQuantity <= 0)
                return new SolidColorBrush(Color.FromRgb(210, 210, 210));

            if (product.Discount > 25)
                return new SolidColorBrush(Color.FromRgb(35, 225, 239));

            return Brushes.White;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return null;
        }
    }
}
