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
    public partial class EditProductWindow : Window
    {
        private string connStr = @"Server=localhost;Database=Bookstore;Trusted_Connection=True;";

        private int productId;

        public EditProductWindow(int id)
        {
            InitializeComponent();
            productId = id;
            LoadProduct();
        }

        private void LoadProduct()
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                string query = "SELECT * FROM Products WHERE ProductID = @id";

                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@id", productId);

                SqlDataReader reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    NameBox.Text = reader["ProductName"].ToString();
                    CategoryBox.Text = reader["Category"].ToString();
                    DescBox.Text = reader["Description"].ToString();
                    ManufacturerBox.Text = reader["Manufacturer"].ToString();
                    SupplierBox.Text = reader["Supplier"].ToString();
                    PriceBox.Text = reader["Price"].ToString();
                    DiscountBox.Text = reader["Discount"].ToString();
                }
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    conn.Open();

                    string query = @"
                        UPDATE Products SET
                            ProductName = @name,
                            Category = @cat,
                            Description = @desc,
                            Manufacturer = @man,
                            Supplier = @sup,
                            Price = @price,
                            Discount = @disc
                        WHERE ProductID = @id";

                    SqlCommand cmd = new SqlCommand(query, conn);

                    cmd.Parameters.AddWithValue("@name", NameBox.Text);
                    cmd.Parameters.AddWithValue("@cat", CategoryBox.Text);
                    cmd.Parameters.AddWithValue("@desc", DescBox.Text);
                    cmd.Parameters.AddWithValue("@man", ManufacturerBox.Text);
                    cmd.Parameters.AddWithValue("@sup", SupplierBox.Text);
                    cmd.Parameters.AddWithValue("@price", Convert.ToDecimal(PriceBox.Text));
                    cmd.Parameters.AddWithValue("@disc", Convert.ToDouble(DiscountBox.Text));
                    cmd.Parameters.AddWithValue("@id", productId);

                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Сохранено!");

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
