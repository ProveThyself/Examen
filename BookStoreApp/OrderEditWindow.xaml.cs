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
    public partial class OrderEditWindow : Window
    {
        private string connectionString = @"Server=localhost;Database=Bookstore;Trusted_Connection=True;";

        private int? orderId;

        public OrderEditWindow(int? selectedOrderId)
        {
            InitializeComponent();

            orderId = selectedOrderId;

            LoadStatuses();
            LoadUsers();
            LoadProducts();
            LoadPickupPoints();

            if (orderId == null)
            {
                TitleText.Text = "Добавление заказа";
                OrderDatePicker.SelectedDate = DateTime.Today;
                DeliveryDatePicker.SelectedDate = DateTime.Today.AddDays(3);
                QuantityTextBox.Text = "1";
            }
            else
            {
                TitleText.Text = "Редактирование заказа";
                LoadOrderData();
            }
        }

        private void LoadStatuses()
        {
            List<string> statuses = new List<string>();
            statuses.Add("Новый");
            statuses.Add("В обработке");
            statuses.Add("Готов к выдаче");
            statuses.Add("Выдан");
            statuses.Add("Отменен");

            StatusComboBox.ItemsSource = statuses;
            StatusComboBox.SelectedIndex = 0;
        }

        private void LoadUsers()
        {
            UserComboBox.ItemsSource = LoadComboItems(
                "SELECT UserID AS Id, FullName AS Name FROM Users ORDER BY FullName");
        }

        private void LoadProducts()
        {
            ProductComboBox.ItemsSource = LoadComboItems(
                "SELECT ProductID AS Id, ProductName AS Name FROM Products ORDER BY ProductName");
        }

        private void LoadPickupPoints()
        {
            PickupPointComboBox.ItemsSource = LoadComboItems(
                "SELECT PickupPointID AS Id, Address AS Name FROM PickupPoints ORDER BY Address");
        }

        private List<ComboItem> LoadComboItems(string query)
        {
            List<ComboItem> items = new List<ComboItem>();

            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    SqlCommand command = new SqlCommand(query, connection);
                    SqlDataReader reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        ComboItem item = new ComboItem();
                        item.Id = Convert.ToInt32(reader["Id"]);
                        item.Name = reader["Name"].ToString();

                        items.Add(item);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки справочника:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }

            return items;
        }

        private void LoadOrderData()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT
                            OrderArticle,
                            UserID,
                            ProductID,
                            PickupPointID,
                            Status,
                            OrderDate,
                            DeliveryDate,
                            Quantity
                        FROM Orders
                        WHERE OrderID = @OrderID";

                    SqlCommand command = new SqlCommand(query, connection);
                    command.Parameters.AddWithValue("@OrderID", orderId.Value);

                    SqlDataReader reader = command.ExecuteReader();

                    if (reader.Read())
                    {
                        ArticleTextBox.Text = reader["OrderArticle"].ToString();
                        StatusComboBox.SelectedItem = reader["Status"].ToString();

                        if (reader["UserID"] != DBNull.Value)
                            UserComboBox.SelectedValue = Convert.ToInt32(reader["UserID"]);

                        if (reader["ProductID"] != DBNull.Value)
                            ProductComboBox.SelectedValue = Convert.ToInt32(reader["ProductID"]);

                        if (reader["PickupPointID"] != DBNull.Value)
                            PickupPointComboBox.SelectedValue = Convert.ToInt32(reader["PickupPointID"]);

                        if (reader["OrderDate"] != DBNull.Value)
                            OrderDatePicker.SelectedDate = Convert.ToDateTime(reader["OrderDate"]);

                        if (reader["DeliveryDate"] != DBNull.Value)
                            DeliveryDatePicker.SelectedDate = Convert.ToDateTime(reader["DeliveryDate"]);

                        QuantityTextBox.Text = reader["Quantity"].ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки заказа:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string article = ArticleTextBox.Text.Trim();

            if (article == "")
            {
                MessageBox.Show("Введите артикул заказа.");
                return;
            }

            if (StatusComboBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите статус заказа.");
                return;
            }

            if (UserComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите клиента.");
                return;
            }

            if (ProductComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите товар.");
                return;
            }

            if (PickupPointComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите пункт выдачи.");
                return;
            }

            if (OrderDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату заказа.");
                return;
            }

            if (DeliveryDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату доставки.");
                return;
            }

            int quantity;

            if (!int.TryParse(QuantityTextBox.Text.Trim(), out quantity) || quantity <= 0)
            {
                MessageBox.Show("Количество должно быть положительным числом.");
                return;
            }

            int userId = Convert.ToInt32(UserComboBox.SelectedValue);
            int productId = Convert.ToInt32(ProductComboBox.SelectedValue);
            int pickupPointId = Convert.ToInt32(PickupPointComboBox.SelectedValue);
            string status = StatusComboBox.SelectedItem.ToString();
            DateTime orderDate = OrderDatePicker.SelectedDate.Value;
            DateTime deliveryDate = DeliveryDatePicker.SelectedDate.Value;

            if (deliveryDate < orderDate)
            {
                MessageBox.Show("Дата доставки не может быть раньше даты заказа.");
                return;
            }

            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query;

                    if (orderId == null)
                    {
                        query = @"
                            INSERT INTO Orders
                            (OrderArticle, UserID, ProductID, PickupPointID, Status, OrderDate, DeliveryDate, Quantity)
                            VALUES
                            (@OrderArticle, @UserID, @ProductID, @PickupPointID, @Status, @OrderDate, @DeliveryDate, @Quantity)";
                    }
                    else
                    {
                        query = @"
                            UPDATE Orders
                            SET
                                OrderArticle = @OrderArticle,
                                UserID = @UserID,
                                ProductID = @ProductID,
                                PickupPointID = @PickupPointID,
                                Status = @Status,
                                OrderDate = @OrderDate,
                                DeliveryDate = @DeliveryDate,
                                Quantity = @Quantity
                            WHERE OrderID = @OrderID";
                    }

                    SqlCommand command = new SqlCommand(query, connection);

                    command.Parameters.AddWithValue("@OrderArticle", article);
                    command.Parameters.AddWithValue("@UserID", userId);
                    command.Parameters.AddWithValue("@ProductID", productId);
                    command.Parameters.AddWithValue("@PickupPointID", pickupPointId);
                    command.Parameters.AddWithValue("@Status", status);
                    command.Parameters.AddWithValue("@OrderDate", orderDate);
                    command.Parameters.AddWithValue("@DeliveryDate", deliveryDate);
                    command.Parameters.AddWithValue("@Quantity", quantity);

                    if (orderId != null)
                    {
                        command.Parameters.AddWithValue("@OrderID", orderId.Value);
                    }

                    command.ExecuteNonQuery();
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка сохранения заказа:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }

    public class ComboItem
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }
}
