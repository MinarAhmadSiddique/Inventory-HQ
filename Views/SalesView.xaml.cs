using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace InventoryHQ.Views
{
    /// <summary>
    /// Interaction logic for SalesView.xaml
    /// </summary>
    public partial class SalesView : UserControl
    {
        public SalesView()
        {
            InitializeComponent();
           
            this.IsVisibleChanged += SalesView_IsVisibleChanged;
        }

        private void SalesView_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            // Reload data when the control becomes visible
            if (this.IsVisible)
            {
                LoadAllSales();
            }
        }


        private void SearchByIdName_Click(object sender, RoutedEventArgs e) {
            try
            {

                string keyword = SearchByIdNameBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(keyword))
                {
                    MessageBox.Show("Please enter a Sale ID or Item Name to search.", "Search", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();

                if (int.TryParse(keyword, out int saleId))
                {
                    cmd.CommandText = "SELECT * FROM Sales WHERE SaleID = @id";
                    cmd.Parameters.AddWithValue("@id", saleId);
                }
                else
                {
                    cmd.CommandText = "SELECT * FROM Sales WHERE Name LIKE @name";
                    cmd.Parameters.AddWithValue("@name", $"%{keyword}%");
                }

                DataTable dt = ReadToDataTable(cmd);
                SalesDataGrid.ItemsSource = dt.DefaultView;

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show("No matching sales records found.", "Search", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }


        private void DeleteSale_Click(object sender, RoutedEventArgs e) {

            try
            {
                string keyword = SearchByIdNameBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(keyword))
                {
                    MessageBox.Show("Please enter a Sale ID or exact Item Name to delete.", "Delete", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                MessageBoxResult confirm = MessageBox.Show($"Are you sure you want to delete the sale record matching '{keyword}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (confirm != MessageBoxResult.Yes)
                {
                    return;
                }

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();

                if (int.TryParse(keyword, out int saleId))
                {
                    cmd.CommandText = "DELETE FROM Sales WHERE SaleID = @id";
                    cmd.Parameters.AddWithValue("@id", saleId);
                }
                else
                {
                    cmd.CommandText = "DELETE FROM Sales WHERE Name = @name";
                    cmd.Parameters.AddWithValue("@name", keyword);
                }

                int rowsAffected = cmd.ExecuteNonQuery();

                if (rowsAffected == 0)
                {
                    MessageBox.Show("No matching sales records found to delete.", "Not Found", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show($"Successfully deleted {rowsAffected} sale record(s).", "Deleted", MessageBoxButton.OK, MessageBoxImage.Information);

                    SearchByIdNameBox.Text = "";

                    LoadAllSales();
                }

            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);

            }
        }


        private void SearchByManufacturer_Click(object sender, RoutedEventArgs e) {

            try
            {
                string manufacturer = SearchByManufacturerBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(manufacturer))
                {
                    MessageBox.Show("Please enter a manufacturer name to search", "search", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();

                cmd.CommandText = "SELECT * FROM Sales WHERE Manufacturer LIKE @manufacturer ORDER BY Date DESC";
                cmd.Parameters.AddWithValue("@manufacturer", $"%{manufacturer}%");

                DataTable dt = ReadToDataTable(cmd);
                SalesDataGrid.ItemsSource = dt.DefaultView;

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show($"No sales found for manufacturer containing '{manufacturer}'.", "Search", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }


        private void UpdateSale_Click(object sender, RoutedEventArgs e)
        {
            try
            {

                if (!int.TryParse(UpdateSaleID.Text.Trim(), out int saleId))
                {
                    MessageBox.Show("Please enter a valid numeric Sale ID", "Invalid ID", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string name = UpdateSaleName.Text.Trim();
                string manufacturer = UpdateSaleManufacturer.Text.Trim();
                string unit = UpdateSaleUnit.Text.Trim();
                string costText = UpdateSaleCost.Text.Trim();
                string priceText = UpdateSaleSellingPrice.Text.Trim();
                string quantityText = UpdateSaleQuantity.Text.Trim();

                var updateFields = new List<string>();
                var parameters = new List<(string paramName, object value)>();

                void AddField(string column, string paramName, object value)
                {
                    updateFields.Add($"{column}=@{paramName}");
                    parameters.Add((paramName, value));
                }

                if (!string.IsNullOrWhiteSpace(name))
                {
                    AddField("Name", "name", name);
                }

                if (!string.IsNullOrWhiteSpace(manufacturer))
                {
                    AddField("Manufacturer", "manufacturer", manufacturer);
                }

                if (!string.IsNullOrWhiteSpace(unit))
                {
                    AddField("UnitOfMeasure", "unit", unit);
                }

                decimal? newCost = null;
                decimal? newPrice = null;
                int? newQuantity = null;

                if (!string.IsNullOrWhiteSpace(costText))
                {
                    if (!decimal.TryParse(costText, out decimal cost))
                    {
                        MessageBox.Show("Cost Price must be a valid number", "Invalid Cost", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    newCost = cost;
                    AddField("PurchasePriceAtSale", "cost", cost);
                }

                if (!string.IsNullOrWhiteSpace(priceText))
                {
                    if (!decimal.TryParse(priceText, out decimal price))
                    {
                        MessageBox.Show("Selling Price must be a valid number", "Invalid Price", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    newPrice = price;
                    AddField("SellingPriceAtSale", "price", price);
                }

                if (!string.IsNullOrWhiteSpace(quantityText))
                {
                    if (!int.TryParse(quantityText, out int qty) || qty <= 0)
                    {
                        MessageBox.Show("Quantity must be a positive integer.", "Invalid Quantity", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    newQuantity = qty;
                    AddField("Quantity", "qty", qty);
                }

                if (updateFields.Count == 0)
                {
                    MessageBox.Show("Please provide at least one field to update", "No Changes", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                bool needsProfitRecalc = newCost.HasValue || newPrice.HasValue || newQuantity.HasValue;

                if (needsProfitRecalc)
                {
                    using var connFetch = new SqliteConnection(DatabaseHelper.ConnectionString);
                    connFetch.Open();

                    using var fetchCmd = connFetch.CreateCommand();
                    fetchCmd.CommandText = "SELECT PurchasePriceAtSale, SellingPriceAtSale, Quantity FROM Sales WHERE SaleID = @id";
                    fetchCmd.Parameters.AddWithValue("@id", saleId);

                    using var reader = fetchCmd.ExecuteReader();
                    if (!reader.Read())
                    {
                        MessageBox.Show($"Sale ID {saleId} not found", "Not Found", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    decimal finalCost = newCost ?? reader.GetDecimal(0);
                    decimal finalPrice = newPrice ?? reader.GetDecimal(1);
                    int finalQty = newQuantity ?? reader.GetInt32(2);

                    decimal newProfit = (finalPrice - finalCost) * finalQty;

                    AddField("Profit", "profit", newProfit);
                }

                string sql = $"UPDATE Sales SET {string.Join(",", updateFields)} WHERE SaleID = @id";

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;

                foreach (var (paramName, value) in parameters)
                {
                    cmd.Parameters.AddWithValue($"@{paramName}", value);
                }

                cmd.Parameters.AddWithValue("@id", saleId);

                int rowsAffected = cmd.ExecuteNonQuery();

                if (rowsAffected == 0)
                {
                    MessageBox.Show($"No sale found with ID {saleId}.", "Not Found", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Sale record updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);


                    UpdateSaleID.Text = "";
                    UpdateSaleName.Text = "";
                    UpdateSaleManufacturer.Text = "";
                    UpdateSaleCost.Text = "";
                    UpdateSaleSellingPrice.Text = "";
                    UpdateSaleQuantity.Text = "";
                    UpdateSaleUnit.Text = "";

                    LoadAllSales();
                }

            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowAllSales_Click(object sender, RoutedEventArgs e)
        {
            LoadAllSales();
        }

        private void LoadAllSales()
        {
            using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM Sales ORDER BY Date DESC";

            DataTable dt = ReadToDataTable(cmd);
            SalesDataGrid.ItemsSource = dt.DefaultView;
        }

        private DataTable ReadToDataTable(SqliteCommand cmd)
        {
            DataTable dt = new DataTable();
            using var reader = cmd.ExecuteReader();

            for(int i = 0; i < reader.FieldCount; i++)
            {
                dt.Columns.Add(reader.GetName(i));
            }

            while (reader.Read())
            {
                DataRow row = dt.NewRow();
                for(int i = 0; i < reader.FieldCount; i++)
                {
                    row[i] = reader.IsDBNull(i) ? "" : reader.GetValue(i);
                }
                dt.Rows.Add(row);
            }
            return dt;
        }
    }
}
