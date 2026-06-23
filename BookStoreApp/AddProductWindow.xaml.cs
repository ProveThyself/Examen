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
    public partial class AddProductWindow : Window
    {
        private string connStr = @"Server=YOUR_SERVER_NAME;Database=Bookstore;Trusted_Connection=True;";

        public AddProductWindow()
        {
            InitializeComponent();
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    conn.Open();

                    string query = @"
                        INSERT INTO Products
                        (ProductName, Category, Description, Manufacturer, Supplier, Price, Unit, StockQuantity, Discount, Image)
                        VALUES
                        (@name, @cat, @desc, @man, @sup, @price, 'шт', 0, @disc, '')";

                    SqlCommand cmd = new SqlCommand(query, conn);

                    cmd.Parameters.AddWithValue("@name", NameBox.Text);
                    cmd.Parameters.AddWithValue("@cat", CategoryBox.Text);
                    cmd.Parameters.AddWithValue("@desc", DescBox.Text);
                    cmd.Parameters.AddWithValue("@man", ManufacturerBox.Text);
                    cmd.Parameters.AddWithValue("@sup", SupplierBox.Text);
                    cmd.Parameters.AddWithValue("@price", Convert.ToDecimal(PriceBox.Text));
                    cmd.Parameters.AddWithValue("@disc", Convert.ToDouble(DiscountBox.Text));

                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Товар добавлен!");

                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }
    }
}
