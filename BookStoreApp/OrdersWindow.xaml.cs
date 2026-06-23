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


namespace BookStoreApp
{
    public partial class OrdersWindow : Window
    {
        private string connectionString = @"Server=localhost;Database=Bookstore;Trusted_Connection=True;";

        private List<OrderCard> allOrders = new List<OrderCard>();

        public OrdersWindow()
        {
            InitializeComponent();

            SetupUserInterfaceByRole();
            LoadOrders();
        }

        private void SetupUserInterfaceByRole()
        {
            UserInfoText.Text = UserSession.FullName + " (" + GetRoleName(UserSession.Role) + ")";

            bool isAdmin = UserSession.Role == "Admin";

            AddOrderButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            EditOrderButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            DeleteOrderButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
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

        private void LoadOrders()
        {
            allOrders.Clear();

            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT
                            o.OrderID,
                            o.OrderArticle,
                            o.Status,
                            o.OrderDate,
                            o.DeliveryDate,
                            o.Quantity,
                            pp.Address AS PickupPointAddress,
                            u.FullName AS ClientFullName,
                            p.ProductName
                        FROM Orders o
                        LEFT JOIN PickupPoints pp ON o.PickupPointID = pp.PickupPointID
                        LEFT JOIN Users u ON o.UserID = u.UserID
                        LEFT JOIN Products p ON o.ProductID = p.ProductID
                        ORDER BY o.OrderID DESC";

                    SqlCommand command = new SqlCommand(query, connection);
                    SqlDataReader reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        OrderCard order = new OrderCard();

                        order.OrderID = GetInt(reader, "OrderID");
                        order.OrderArticle = GetString(reader, "OrderArticle");
                        order.Status = GetString(reader, "Status");
                        order.OrderDate = GetDateTime(reader, "OrderDate");
                        order.DeliveryDate = GetDateTime(reader, "DeliveryDate");
                        order.Quantity = GetInt(reader, "Quantity");
                        order.PickupPointAddress = GetString(reader, "PickupPointAddress");
                        order.ClientFullName = GetString(reader, "ClientFullName");
                        order.ProductName = GetString(reader, "ProductName");

                        allOrders.Add(order);
                    }
                }

                ApplySearch();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки заказов:\n" + ex.Message,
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

        private DateTime GetDateTime(SqlDataReader reader, string columnName)
        {
            if (reader[columnName] == DBNull.Value)
                return DateTime.MinValue;

            return Convert.ToDateTime(reader[columnName]);
        }

        private void ApplySearch()
        {
            IEnumerable<OrderCard> result = allOrders;

            string searchText = SearchTextBox.Text.Trim().ToLower();

            if (searchText != "")
            {
                result = result.Where(order =>
                    order.OrderArticle.ToLower().Contains(searchText) ||
                    order.Status.ToLower().Contains(searchText) ||
                    order.PickupPointAddress.ToLower().Contains(searchText) ||
                    order.ClientFullName.ToLower().Contains(searchText) ||
                    order.ProductName.ToLower().Contains(searchText));
            }

            List<OrderCard> visibleOrders = result.ToList();

            OrdersListBox.ItemsSource = visibleOrders;
            CountText.Text = "Найдено заказов: " + visibleOrders.Count + " из " + allOrders.Count;
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplySearch();
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }

        private void AddOrderButton_Click(object sender, RoutedEventArgs e)
        {
            OrderEditWindow window = new OrderEditWindow(null);
            window.Owner = this;

            if (window.ShowDialog() == true)
            {
                LoadOrders();
            }
        }

        private void EditOrderButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEditWindow();
        }

        private void OrdersListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (UserSession.Role == "Admin")
            {
                OpenEditWindow();
            }
        }

        private void OpenEditWindow()
        {
            OrderCard selectedOrder = OrdersListBox.SelectedItem as OrderCard;

            if (selectedOrder == null)
            {
                MessageBox.Show(
                    "Выберите заказ для редактирования.",
                    "Редактирование",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            OrderEditWindow window = new OrderEditWindow(selectedOrder.OrderID);
            window.Owner = this;

            if (window.ShowDialog() == true)
            {
                LoadOrders();
            }
        }

        private void DeleteOrderButton_Click(object sender, RoutedEventArgs e)
        {
            OrderCard selectedOrder = OrdersListBox.SelectedItem as OrderCard;

            if (selectedOrder == null)
            {
                MessageBox.Show(
                    "Выберите заказ для удаления.",
                    "Удаление",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                "Удалить заказ " + selectedOrder.OrderArticle + "?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = "DELETE FROM Orders WHERE OrderID = @OrderID";

                    SqlCommand command = new SqlCommand(query, connection);
                    command.Parameters.AddWithValue("@OrderID", selectedOrder.OrderID);

                    command.ExecuteNonQuery();
                }

                LoadOrders();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка удаления заказа:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }

    public class OrderCard
    {
        public int OrderID { get; set; }
        public string OrderArticle { get; set; }
        public string Status { get; set; }
        public string PickupPointAddress { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime DeliveryDate { get; set; }
        public int Quantity { get; set; }
        public string ClientFullName { get; set; }
        public string ProductName { get; set; }

        public string ArticleLine
        {
            get
            {
                return "Артикул заказа: " + OrderArticle;
            }
        }

        public string StatusLine
        {
            get
            {
                return "Статус заказа: " + Status;
            }
        }

        public string PickupPointLine
        {
            get
            {
                return "Адрес пункта выдачи: " + PickupPointAddress;
            }
        }

        public string OrderDateLine
        {
            get
            {
                return "Дата заказа: " + FormatDate(OrderDate);
            }
        }

        public string DeliveryDateText
        {
            get
            {
                return FormatDate(DeliveryDate);
            }
        }

        public string ClientLine
        {
            get
            {
                return "Клиент: " + ClientFullName;
            }
        }

        public string ProductLine
        {
            get
            {
                return "Товар: " + ProductName + ", количество: " + Quantity;
            }
        }

        private string FormatDate(DateTime date)
        {
            if (date == DateTime.MinValue)
                return "-";

            return date.ToString("dd.MM.yyyy");
        }
    }
}
