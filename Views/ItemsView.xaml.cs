using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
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

namespace InventoryHQ.Views
{
    /// <summary>
    /// Interaction logic for ItemsView.xaml
    /// </summary>
    public partial class ItemsView : UserControl
    {
        public ItemsView()
        {
            InitializeComponent();

            this.IsVisibleChanged += ItemsView_IsVisibleChanged;                    //LoadAllItems is defined next and at first
        }

        private void ItemsView_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            // Reload data when the control becomes visible
            if (this.IsVisible)
            {
                LoadAllItems();
            }
        }


        private void LoadAllItems()
        {
            using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM Items";
            ItemsDataGrid.ItemsSource = ReadToDataTable(cmd).DefaultView;
        }

        private void AddItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {

                string name = AddName.Text.Trim();                                                      //TextField 1
                string manufacturer = AddManufacturer.Text.Trim();                                      //TextField 2

                decimal costPrice;                                                               //TextField 3
                if (!decimal.TryParse(AddCostPrice.Text, out costPrice))
                {
                    MessageBox.Show("Please enter a valid Purchase price.");
                    return;
                }

                decimal sellingPrice;                                                           //TextField 4
                if (!decimal.TryParse(AddSellingPrice.Text, out sellingPrice))
                {
                    MessageBox.Show("Please enter a valid Selling price.");
                    return;
                }

                int quantity;                                                                   //TextField 5
                if (!int.TryParse(AddQuantity.Text, out quantity))
                {
                    MessageBox.Show("Please enter a valid Quantity");
                    return;
                }

                string unitOfMeasure = AddUnit.Text.Trim();                                       //TextField 6


                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(manufacturer) || string.IsNullOrWhiteSpace(unitOfMeasure))
                {
                    MessageBox.Show("Please fill out all fields.", "Missing Info", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"INSERT INTO Items(Name,Manufacturer,CostPrice,SellingPrice,Quantity,UnitOfMeasure)
            VALUES(@name,@manufacturer,@costPrice,@sellingPrice,@quantity,@unit)";

                cmd.Parameters.AddWithValue("@name", name);
                cmd.Parameters.AddWithValue("@manufacturer", manufacturer);
                cmd.Parameters.AddWithValue("@costPrice", costPrice);
                cmd.Parameters.AddWithValue("@sellingPrice", sellingPrice);
                cmd.Parameters.AddWithValue("@quantity", quantity);
                cmd.Parameters.AddWithValue("@unit", unitOfMeasure);

                cmd.ExecuteNonQuery();

                LoadAllItems();

                AddName.Text = "";
                AddManufacturer.Text = "";
                AddCostPrice.Text = "";
                AddSellingPrice.Text = "";
                AddQuantity.Text = "";
                AddUnit.Text = "";

            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }

        private void SearchItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {

                string keyword = SearchBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(keyword))
                {
                    MessageBox.Show("Please enter a name or ID to search", "Search", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();

                if (int.TryParse(keyword, out int id))
                {
                    cmd.CommandText = "SELECT * FROM Items WHERE ItemID = @id";
                    cmd.Parameters.AddWithValue("@id", id);
                }
                else
                {
                    cmd.CommandText = "SELECT * FROM Items WHERE Name LIKE @name OR Manufacturer LIKE @name";
                    cmd.Parameters.AddWithValue("@name", $"%{keyword}%");
                }

                DataTable dt = ReadToDataTable(cmd);                    //ReadToDataTable Funtion is defined next
                ItemsDataGrid.ItemsSource = dt.DefaultView;

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show("No items found.", "Search", MessageBoxButton.OK, MessageBoxImage.Information);
                }

            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            
        }

        private DataTable ReadToDataTable(SqliteCommand cmd)        //Takes cmd, then fills a table and returns it
        {
            DataTable dt = new DataTable();

            using var reader = cmd.ExecuteReader();
            for(int i=0;i<reader.FieldCount;i++)
            {
                dt.Columns.Add(reader.GetName(i));
            }

            while (reader.Read())
            {
                DataRow row = dt.NewRow();
                for (int i = 0; i < reader.FieldCount; i++)
                    row[i] = reader.IsDBNull(i) ? "" : reader.GetValue(i);
                dt.Rows.Add(row);
            }
            return dt;
        }


        private void DeleteItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {

                string keyword = SearchBox.Text.Trim();

                if (string.IsNullOrEmpty(keyword))
                {
                    MessageBox.Show("Please enter an ID or name to delete", "Delete", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                MessageBoxResult confirm = MessageBox.Show($"Are you sure you want to delete item: {keyword}?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (confirm != MessageBoxResult.Yes)
                {
                    return;
                }

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();

                if (int.TryParse(keyword, out int id))
                {
                    cmd.CommandText = "DELETE FROM Items WHERE ItemID = @id";
                    cmd.Parameters.AddWithValue("@id", id);
                }
                else
                {
                    cmd.CommandText = "DELETE FROM Items WHERE Name = @name";
                    cmd.Parameters.AddWithValue("@name", keyword);
                }

                int rows = cmd.ExecuteNonQuery();

                if (rows == 0)
                {
                    MessageBox.Show("No item found to delete", "Not Found", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Item deleted successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    SearchBox.Text = "";
                    LoadAllItems();
                }

            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }

       

        private void UpdateItem_Click(object sender, RoutedEventArgs e)
        {

            try
            {
                string idText = UpdateID.Text.Trim();
                if (!int.TryParse(idText, out int itemId))
                {
                    MessageBox.Show("Please enter a valid numeric ID to update", "Invalid ID", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string name = UpdateName.Text.Trim();
                string manufacturer = UpdateManufacturer.Text.Trim();
                string unit = UpdateUnit.Text.Trim();
                string costPriceText = UpdateCostPrice.Text.Trim();
                string sellingPriceText = UpdateSellingPrice.Text.Trim();
                string quantityText = UpdateQuantity.Text.Trim();

                var updatedFields = new List<string>();
                var parameters = new List<(string paramName, object value)>();

                void AddField(string column, string paramName, object value)
                {
                    updatedFields.Add($"{column}=@{paramName}");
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

                if (!string.IsNullOrWhiteSpace(costPriceText))
                {
                    if (decimal.TryParse(costPriceText, out decimal costPrice))
                    {
                        AddField("CostPrice", "costPrice", costPrice);
                    }
                    else
                    {
                        MessageBox.Show("Cost Price must be a valid number", "Invalid Cost", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }

                if (!string.IsNullOrWhiteSpace(sellingPriceText))
                {
                    if (decimal.TryParse(sellingPriceText, out decimal sellingPrice))
                    {
                        AddField("SellingPrice", "sellingPrice", sellingPrice);
                    }
                    else
                    {
                        MessageBox.Show("Selling Price must be a valid number", "Invalid Price", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }

                if (!string.IsNullOrWhiteSpace(quantityText))
                {
                    if (int.TryParse(quantityText, out int quantity))
                    {
                        AddField("Quantity", "quantity", quantity);
                    }
                    else
                    {
                        MessageBox.Show("Quantity must be a valid integer.", "Invalid Quantity", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }

                if (updatedFields.Count == 0)
                {
                    MessageBox.Show("Please provide at least one field to update(Name, Manufacturer, Cost Price, Selling Price, Quantity, or Unit", "No Change", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                MessageBoxResult confirm = MessageBox.Show($"Update item ID {itemId} with the privided values?", "Confirm Update", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (confirm != MessageBoxResult.Yes)
                {
                    return;
                }

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                string sql = $"UPDATE Items SET {string.Join(",", updatedFields)} WHERE ItemID = @id";

                using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;

                foreach (var (paramName, value) in parameters)
                {
                    cmd.Parameters.AddWithValue($"@{paramName}", value);
                }

                cmd.Parameters.AddWithValue("@id", itemId);

                int rowsAffected = cmd.ExecuteNonQuery();

                if (rowsAffected == 0)
                {
                    MessageBox.Show($"No item found with ID {itemId}. Update cancelled.", "Not Found", MessageBoxButton.OK, MessageBoxImage.Information);

                }
                else
                {
                    MessageBox.Show("Item updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                    UpdateID.Text = "";
                    UpdateName.Text = "";
                    UpdateManufacturer.Text = "";
                    UpdateCostPrice.Text = "";
                    UpdateSellingPrice.Text = "";
                    UpdateQuantity.Text = "";
                    UpdateUnit.Text = "";

                    LoadAllItems();
                }

            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }

        private void ShowAll_Click(object sender, RoutedEventArgs e)
        {
            LoadAllItems();
        }

        private void SellItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {

                string idText = SellID.Text.Trim();
                string quantityText = SellQuantity.Text.Trim();

                if (string.IsNullOrWhiteSpace(idText) || string.IsNullOrWhiteSpace(quantityText))
                {
                    MessageBox.Show("Please enter both Item ID and Quantity.", "Missing Info", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!int.TryParse(idText, out int itemId))
                {
                    MessageBox.Show("Item ID must be a valid number.", "Invalid ID", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!int.TryParse(quantityText, out int sellQuantity) || sellQuantity <= 0)
                {
                    MessageBox.Show("Quantity must be a valid positive number.", "Invalid Quantity", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var getCmd = conn.CreateCommand();
                getCmd.CommandText = "SELECT * FROM Items WHERE ItemID = @id";
                getCmd.Parameters.AddWithValue("@id", itemId);

                string name = "";
                string manufacturer = "";
                string unit = "";
                decimal costPrice = 0;
                decimal sellingPrice = 0;
                int currentQuantity = 0;

                using (var reader = getCmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        MessageBox.Show($"No item found with ID {itemId}.", "Not Found", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }

                    name = reader["Name"].ToString();
                    manufacturer = reader["Manufacturer"].ToString();
                    unit = reader["UnitOfMeasure"].ToString();
                    costPrice = Convert.ToDecimal(reader["CostPrice"]);
                    sellingPrice = Convert.ToDecimal(reader["SellingPrice"]);
                    currentQuantity = Convert.ToInt32(reader["Quantity"]);
                }

                if (sellQuantity > currentQuantity)
                {
                    MessageBox.Show($"Not enough stock. Available quantity: {currentQuantity}.", "Insufficient Stock", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                decimal profit = (sellingPrice - costPrice) * sellQuantity;
                string date = DateTime.Now.ToString("yyyy-MM-dd");

                MessageBoxResult confirm = MessageBox.Show($"Sell {sellQuantity} x {name} for ${sellingPrice} each?\nTotal profit: ${profit}", "Confirm Sale", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (confirm != MessageBoxResult.Yes)
                {
                    return;
                }

                using var insertCmd = conn.CreateCommand();
                insertCmd.CommandText = @"INSERT INTO Sales 
        (ItemID, Name, Manufacturer, PurchasePriceAtSale, SellingPriceAtSale, 
         Quantity, UnitOfMeasure, Profit, Date)
        VALUES 
        (@itemId, @name, @manufacturer, @purchase, @selling, 
         @quantity, @unit, @profit, @date)";


                insertCmd.Parameters.AddWithValue("@itemId", itemId);
                insertCmd.Parameters.AddWithValue("@name", name);
                insertCmd.Parameters.AddWithValue("@manufacturer", manufacturer);
                insertCmd.Parameters.AddWithValue("@purchase", costPrice);
                insertCmd.Parameters.AddWithValue("@selling", sellingPrice);
                insertCmd.Parameters.AddWithValue("@quantity", sellQuantity);
                insertCmd.Parameters.AddWithValue("@unit", unit);
                insertCmd.Parameters.AddWithValue("@profit", profit);
                insertCmd.Parameters.AddWithValue("@date", date);
                insertCmd.ExecuteNonQuery();

                using var updateCmd = conn.CreateCommand();
                updateCmd.CommandText = "UPDATE Items SET Quantity = Quantity - @qty WHERE ItemID = @id";
                updateCmd.Parameters.AddWithValue("@qty", sellQuantity);
                updateCmd.Parameters.AddWithValue("@id", itemId);
                updateCmd.ExecuteNonQuery();

                MessageBox.Show($"Sale recorded successfully!\nProfit: ${profit}", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                SellID.Text = "";
                SellQuantity.Text = "";
                LoadAllItems();

            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
    }
}