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
    /// Interaction logic for ToolsView.xaml
    /// </summary>
    public partial class ToolsView : UserControl
    {
        public ToolsView()
        {
            InitializeComponent();
            this.IsVisibleChanged += ToolsView_IsVisibleChanged;
        }

        private void ToolsView_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            // Reload data when the control becomes visible
            if (this.IsVisible)
            {
                LoadAllTools();
            }
        }
        private void AddTool_Click(object sender, RoutedEventArgs e) {

            try
            {

                string name = AddToolName.Text.Trim();
                string quantityText = AddToolQuantity.Text.Trim();
                string condition = AddToolCondition.Text.Trim();

                if (string.IsNullOrWhiteSpace(name))
                {
                    MessageBox.Show("Please enter a tool name", "Missing Info", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!int.TryParse(quantityText, out int quantity) || quantity < 0)
                {
                    MessageBox.Show("Please enter a valid quantity (0 or positive integer).", "Invalid Quantity", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(condition))
                {
                    MessageBox.Show("Please enter the tool condition (e.g., New, Good, Worn).", "Missing Info", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"INSERT INTO Tools (Name, Quantity, Condition) VALUES (@name,@quantity,@condition)";
                cmd.Parameters.AddWithValue("@name", name);
                cmd.Parameters.AddWithValue("@quantity", quantity);
                cmd.Parameters.AddWithValue("@condition", condition);

                cmd.ExecuteNonQuery();
                MessageBox.Show("Tool added successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);


                AddToolName.Text = "";
                AddToolQuantity.Text = "";
                AddToolCondition.Text = "";


                LoadAllTools();

            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }

        private void LoadAllTools()
        {
            using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM Tools ORDER BY ToolID ASC";

            DataTable dt = ReadToDataTable(cmd);
            ToolsDataGrid.ItemsSource = dt.DefaultView;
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

        private void SearchTool_Click(object sender, RoutedEventArgs e) {

            try
            {

                string keyword = SearchToolBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(keyword))
                {
                    MessageBox.Show("Please enter a Tool ID or Name to search.", "Search", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();

                if (int.TryParse(keyword, out int toolId))
                {
                    cmd.CommandText = "SELECT * FROM Tools WHERE ToolID=@id";
                    cmd.Parameters.AddWithValue("@id", toolId);
                }
                else
                {
                    cmd.CommandText = "SELECT * FROM Tools WHERE Name LIKE @name";
                    cmd.Parameters.AddWithValue("@name", $"%{keyword}%");
                }

                DataTable dt = ReadToDataTable(cmd);

                ToolsDataGrid.ItemsSource = dt.DefaultView;

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show("No matching tools found.", "Search", MessageBoxButton.OK, MessageBoxImage.Information);
                }

            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
        private void DeleteTool_Click(object sender, RoutedEventArgs e) {

            try
            {

                string keyword = SearchToolBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(keyword))
                {
                    MessageBox.Show("Please enter a Tool ID or exact Tool Name to delete", "Delete", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();

                if (int.TryParse(keyword, out int toolId))
                {
                    cmd.CommandText = "DELETE FROM Tools WHERE ToolID = @id";
                    cmd.Parameters.AddWithValue("@id", toolId);
                }
                else
                {
                    cmd.CommandText = "DELETE FROM Tools WHERE Name=@name";
                    cmd.Parameters.AddWithValue("@name", keyword);
                }

                int rowsAffected = cmd.ExecuteNonQuery();

                if (rowsAffected == 0)
                {
                    MessageBox.Show("No matching tools found to delete", "Not Found", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show($"Successfully deleted {rowsAffected} tool(s).", "Deleted", MessageBoxButton.OK, MessageBoxImage.Information);


                    SearchToolBox.Text = "";


                    LoadAllTools();
                }

            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
        private void ShowAllTools_Click(object sender, RoutedEventArgs e) {

            LoadAllTools();
        }
        private void UpdateTool_Click(object sender, RoutedEventArgs e) {

            try
            {

                if (!int.TryParse(UpdateToolID.Text.Trim(), out int toolId))
                {
                    MessageBox.Show("Please enter a valid numeric Tool ID.", "Invalid ID", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string name = UpdateToolName.Text.Trim();
                string quantityText = UpdateToolQuantity.Text.Trim();
                string condition = UpdateToolCondition.Text.Trim();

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

                if (!string.IsNullOrWhiteSpace(condition))
                {
                    AddField("Condition", "condition", condition);
                }

                if (!string.IsNullOrWhiteSpace(quantityText))
                {

                    if (!int.TryParse(quantityText, out int quantity) || quantity < 0)
                    {
                        MessageBox.Show("Quantity must be a valid positive integer or zero", "Invalid Quantity", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    AddField("Quantity", "quantity", quantity);
                }

                if (updateFields.Count == 0)
                {
                    MessageBox.Show("Please provide at least one field to update(Name, Quantity, or Condition).", "No Changes", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                MessageBoxResult confirm = MessageBox.Show($"Update tool ID {toolId} with the provided values?.", "Confirm Update", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (confirm != MessageBoxResult.Yes)
                {
                    return;
                }

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                string sql = $"UPDATE Tools SET {string.Join(",", updateFields)} WHERE ToolID=@id";

                using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;

                foreach (var (paramName, value) in parameters)
                {
                    cmd.Parameters.AddWithValue($"@{paramName}", value);
                }
                cmd.Parameters.AddWithValue("@id", toolId);

                int rowsAffected = cmd.ExecuteNonQuery();

                if (rowsAffected == 0)
                {
                    MessageBox.Show($"No tool found with ID {toolId}.", "Not Found", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Tool updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);


                    UpdateToolID.Text = "";
                    UpdateToolName.Text = "";
                    UpdateToolQuantity.Text = "";
                    UpdateToolCondition.Text = "";


                    LoadAllTools();
                }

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
