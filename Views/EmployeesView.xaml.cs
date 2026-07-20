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
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace InventoryHQ.Views
{
    /// <summary>
    /// Interaction logic for EmployeesView.xaml
    /// </summary>
    public partial class EmployeesView : UserControl
    {
        public EmployeesView()
        {
            InitializeComponent();
            this.IsVisibleChanged += EmployeeView_IsVisibleChanged;

        }

        private void EmployeeView_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            // Reload data when the control becomes visible
            if (this.IsVisible)
            {
                LoadAllEmployees();
                LoadAllTasks();
                LoadAllHours();
            }
        }

        // Employees
        private void AddEmployee_Click(object sender, RoutedEventArgs e) {

            try
            {

                string name = AddEmpName.Text.Trim();
                string phone = AddEmpPhone.Text.Trim();
                string email = AddEmpEmail.Text.Trim();
                string position = AddEmpPosition.Text.Trim();
                string dateHired = AddEmpDateHired.Text.Trim();

                if (string.IsNullOrWhiteSpace(name))
                {
                    MessageBox.Show("Please enter the employee's full name.", "Missing Info", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(phone))
                {
                    MessageBox.Show("Please enter a phone number.", "Missing Info", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(email))
                {
                    MessageBox.Show("Please enter an email address.", "Missing Info", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(position))
                {
                    MessageBox.Show("Please enter the employee's position.", "Missing Info", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(dateHired))
                {
                    MessageBox.Show("Please enter the date hired (YYYY-MM-DD).", "Missing Info", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!DateTime.TryParse(dateHired, out _))
                {
                    MessageBox.Show("Please enter a valid date in YYYY-MM-DD format.", "Invalid Date", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
        INSERT INTO Employees (Name, Phone, Email, Position, DateHired)
        VALUES (@name, @phone, @email, @position, @dateHired)";

                cmd.Parameters.AddWithValue("@name", name);
                cmd.Parameters.AddWithValue("@phone", phone);
                cmd.Parameters.AddWithValue("@email", email);
                cmd.Parameters.AddWithValue("@position", position);
                cmd.Parameters.AddWithValue("@dateHired", dateHired);

                cmd.ExecuteNonQuery();
                MessageBox.Show("Employee added successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);


                AddEmpName.Text = "";
                AddEmpPhone.Text = "";
                AddEmpEmail.Text = "";
                AddEmpPosition.Text = "";
                AddEmpDateHired.Text = "";


                LoadAllEmployees();

            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);

            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }

        private void LoadAllEmployees()
        {
            using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM Employees ORDER BY EmployeeID ASC";
            EmployeesDataGrid.ItemsSource = ReadToDataTable(cmd).DefaultView;
        }

        private DataTable ReadToDataTable(SqliteCommand cmd)
        {
            DataTable dt = new DataTable();
            using var reader = cmd.ExecuteReader();
            for (int i = 0; i < reader.FieldCount; i++)
                dt.Columns.Add(reader.GetName(i));
            while (reader.Read())
            {
                DataRow row = dt.NewRow();
                for (int i = 0; i < reader.FieldCount; i++)
                    row[i] = reader.IsDBNull(i) ? "" : reader.GetValue(i);
                dt.Rows.Add(row);
            }
            return dt;
        }
        private void SearchEmployee_Click(object sender, RoutedEventArgs e) {
            try
            {

                string keyword = SearchEmpBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(keyword))
                {
                    MessageBox.Show("Please enter an Employee ID or Name to search.", "Search", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();

                // If keyword is numeric, search by exact EmployeeID
                if (int.TryParse(keyword, out int empId))
                {
                    cmd.CommandText = "SELECT * FROM Employees WHERE EmployeeID = @id";
                    cmd.Parameters.AddWithValue("@id", empId);
                }
                else
                {
                    // Partial match on Name (case-insensitive)
                    cmd.CommandText = "SELECT * FROM Employees WHERE Name LIKE @name";
                    cmd.Parameters.AddWithValue("@name", $"%{keyword}%");
                }

                DataTable dt = ReadToDataTable(cmd);
                EmployeesDataGrid.ItemsSource = dt.DefaultView;

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show("No matching employees found.", "Search", MessageBoxButton.OK, MessageBoxImage.Information);
                }

            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);

            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
        private void DeleteEmployee_Click(object sender, RoutedEventArgs e) {

            try
            {
                string keyword = SearchEmpBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(keyword))
                {
                    MessageBox.Show("Please enter an Employee ID or exact Name to delete.", "Delete", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Confirm deletion
                MessageBoxResult confirm = MessageBox.Show($"Are you sure you want to delete the employee(s) matching '{keyword}'?",
                    "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (confirm != MessageBoxResult.Yes)
                    return;

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();

                // If keyword is numeric, delete by exact EmployeeID
                if (int.TryParse(keyword, out int empId))
                {
                    cmd.CommandText = "DELETE FROM Employees WHERE EmployeeID = @id";
                    cmd.Parameters.AddWithValue("@id", empId);
                }
                else
                {
                    // Exact match on Name (no wildcards)
                    cmd.CommandText = "DELETE FROM Employees WHERE Name = @name";
                    cmd.Parameters.AddWithValue("@name", keyword);
                }

                int rowsAffected = cmd.ExecuteNonQuery();

                if (rowsAffected == 0)
                {
                    MessageBox.Show("No matching employees found to delete.", "Not Found", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show($"Successfully deleted {rowsAffected} employee(s).", "Deleted", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Clear search box
                    SearchEmpBox.Text = "";

                    // Refresh the DataGrid
                    LoadAllEmployees();
                }

            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
        private void ShowAllEmployees_Click(object sender, RoutedEventArgs e) {
            LoadAllEmployees();
        }
        private void UpdateEmployee_Click(object sender, RoutedEventArgs e) {

            try
            {
                // 1. Validate Employee ID
                if (!int.TryParse(UpdateEmpID.Text.Trim(), out int empId))
                {
                    MessageBox.Show("Please enter a valid numeric Employee ID.", "Invalid ID", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 2. Collect values
                string name = UpdateEmpName.Text.Trim();
                string phone = UpdateEmpPhone.Text.Trim();
                string email = UpdateEmpEmail.Text.Trim();
                string position = UpdateEmpPosition.Text.Trim();
                string dateHired = UpdateEmpDateHired.Text.Trim();

                // 3. Build dynamic update query
                var updateFields = new List<string>();
                var parameters = new List<(string paramName, object value)>();

                void AddField(string column, string paramName, object value)
                {
                    updateFields.Add($"{column} = @{paramName}");
                    parameters.Add((paramName, value));
                }

                // Check each field – only add if not empty
                if (!string.IsNullOrWhiteSpace(name))
                    AddField("Name", "name", name);

                if (!string.IsNullOrWhiteSpace(phone))
                    AddField("Phone", "phone", phone);

                if (!string.IsNullOrWhiteSpace(email))
                    AddField("Email", "email", email);

                if (!string.IsNullOrWhiteSpace(position))
                    AddField("Position", "position", position);

                if (!string.IsNullOrWhiteSpace(dateHired))
                {
                    // Validate date format
                    if (!DateTime.TryParse(dateHired, out _))
                    {
                        MessageBox.Show("Please enter a valid date in YYYY-MM-DD format.", "Invalid Date", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    AddField("DateHired", "dateHired", dateHired);
                }

                // 4. If no fields to update, show warning
                if (updateFields.Count == 0)
                {
                    MessageBox.Show("Please provide at least one field to update (Name, Phone, Email, Position, or Date Hired).", "No Changes", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 5. Confirm update
                MessageBoxResult confirm = MessageBox.Show($"Update employee ID {empId} with the provided values?", "Confirm Update",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes)
                    return;

                // 6. Execute update
                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                string sql = $"UPDATE Employees SET {string.Join(", ", updateFields)} WHERE EmployeeID = @id";
                using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;

                foreach (var (paramName, value) in parameters)
                    cmd.Parameters.AddWithValue($"@{paramName}", value);
                cmd.Parameters.AddWithValue("@id", empId);

                int rowsAffected = cmd.ExecuteNonQuery();

                if (rowsAffected == 0)
                {
                    MessageBox.Show($"No employee found with ID {empId}.", "Not Found", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Employee updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Clear all update fields
                    UpdateEmpID.Text = "";
                    UpdateEmpName.Text = "";
                    UpdateEmpPhone.Text = "";
                    UpdateEmpEmail.Text = "";
                    UpdateEmpPosition.Text = "";
                    UpdateEmpDateHired.Text = "";

                    // Refresh the DataGrid
                    LoadAllEmployees();
                }

            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        // Tasks
        private void AssignTask_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 1. Get values from form
                string empIdText = TaskEmpID.Text.Trim();
                string taskName = TaskName.Text.Trim();
                string status = TaskStatus.Text.Trim();
                string description = TaskDescription.Text.Trim();
                string assignedDate = TaskAssignedDate.Text.Trim();
                string hoursText = TaskHours.Text.Trim();

                // 2. Validate Employee ID (must exist in Employees table)
                if (!int.TryParse(empIdText, out int empId))
                {
                    MessageBox.Show("Please enter a valid numeric Employee ID.", "Invalid Employee ID", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Check if employee exists
                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var checkCmd = conn.CreateCommand();
                checkCmd.CommandText = "SELECT COUNT(*) FROM Employees WHERE EmployeeID = @id";
                checkCmd.Parameters.AddWithValue("@id", empId);
                int empCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                if (empCount == 0)
                {
                    MessageBox.Show($"Employee ID {empId} does not exist. Please add the employee first.", "Employee Not Found", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 3. Validate other required fields
                if (string.IsNullOrWhiteSpace(taskName))
                {
                    MessageBox.Show("Please enter a task name.", "Missing Info", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(status))
                {
                    MessageBox.Show("Please enter a status (On-Going / Completed).", "Missing Info", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Normalize status (optional)
                if (status.ToLower() != "on-going" && status.ToLower() != "completed")
                {
                    MessageBox.Show("Status must be either 'On-Going' or 'Completed'.", "Invalid Status", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(description))
                {
                    MessageBox.Show("Please enter a task description.", "Missing Info", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(assignedDate))
                {
                    MessageBox.Show("Please enter the assigned date (YYYY-MM-DD).", "Missing Info", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Validate date format
                if (!DateTime.TryParse(assignedDate, out _))
                {
                    MessageBox.Show("Please enter a valid assigned date in YYYY-MM-DD format.", "Invalid Date", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Validate hours (optional, can be 0 or positive)
                if (!string.IsNullOrWhiteSpace(hoursText))
                {
                    if (!decimal.TryParse(hoursText, out decimal hours) || hours < 0)
                    {
                        MessageBox.Show("Hours worked must be a positive number or zero.", "Invalid Hours", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }

                // Use a default of 0 if hours field is empty
                decimal hoursWorked = string.IsNullOrWhiteSpace(hoursText) ? 0 : decimal.Parse(hoursText);

                // 4. Insert into Tasks table
                using var insertCmd = conn.CreateCommand();
                insertCmd.CommandText = @"
        INSERT INTO Tasks (EmployeeID, Name, Description, Status, HoursWorked, AssignedDate, CompletionDate)
        VALUES (@empId, @taskName, @description, @status, @hours, @assignedDate, NULL)";

                insertCmd.Parameters.AddWithValue("@empId", empId);
                insertCmd.Parameters.AddWithValue("@taskName", taskName);
                insertCmd.Parameters.AddWithValue("@description", description);
                insertCmd.Parameters.AddWithValue("@status", status);
                insertCmd.Parameters.AddWithValue("@hours", hoursWorked);
                insertCmd.Parameters.AddWithValue("@assignedDate", assignedDate);


                insertCmd.ExecuteNonQuery();
                MessageBox.Show("Task assigned successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                // 5. Clear form fields
                TaskEmpID.Text = "";
                TaskName.Text = "";
                TaskStatus.Text = "";
                TaskDescription.Text = "";
                TaskAssignedDate.Text = "";
                TaskHours.Text = "";

                // 6. Refresh Tasks DataGrid
                LoadAllTasks();

            } catch (SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
        private void LoadAllTasks()
        {
            using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM Tasks ORDER BY TaskID DESC";
            TasksDataGrid.ItemsSource = ReadToDataTable(cmd).DefaultView;
        }
        private void SearchTask_Click(object sender, RoutedEventArgs e) {

            try
            {
                string keyword = SearchTaskBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(keyword))
                {
                    MessageBox.Show("Please enter a Task ID or Task Name to search.", "Search", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();

                // If keyword is numeric, search by exact TaskID
                if (int.TryParse(keyword, out int taskId))
                {
                    cmd.CommandText = "SELECT * FROM Tasks WHERE TaskID = @id";
                    cmd.Parameters.AddWithValue("@id", taskId);
                }
                else
                {
                    // Partial match on Task Name (case-insensitive)
                    cmd.CommandText = "SELECT * FROM Tasks WHERE Name LIKE @name";
                    cmd.Parameters.AddWithValue("@name", $"%{keyword}%");
                }

                DataTable dt = ReadToDataTable(cmd);
                TasksDataGrid.ItemsSource = dt.DefaultView;

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show("No matching tasks found.", "Search", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);

            }

        }
        private void DeleteTask_Click(object sender, RoutedEventArgs e) {

            try
            {
                string keyword = SearchTaskBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(keyword))
                {
                    MessageBox.Show("Please enter a Task ID or exact Task Name to delete.", "Delete", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Confirm deletion
                MessageBoxResult confirm = MessageBox.Show($"Are you sure you want to delete the task(s) matching '{keyword}'?",
                    "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (confirm != MessageBoxResult.Yes)
                    return;

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();

                // If keyword is numeric, delete by exact TaskID
                if (int.TryParse(keyword, out int taskId))
                {
                    cmd.CommandText = "DELETE FROM Tasks WHERE TaskID = @id";
                    cmd.Parameters.AddWithValue("@id", taskId);
                }
                else
                {
                    // Exact match on Task Name (no wildcards)
                    cmd.CommandText = "DELETE FROM Tasks WHERE Name = @name";
                    cmd.Parameters.AddWithValue("@name", keyword);
                }

                int rowsAffected = cmd.ExecuteNonQuery();

                if (rowsAffected == 0)
                {
                    MessageBox.Show("No matching tasks found to delete.", "Not Found", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show($"Successfully deleted {rowsAffected} task(s).", "Deleted", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Clear search box
                    SearchTaskBox.Text = "";

                    // Refresh the Tasks DataGrid
                    LoadAllTasks();
                }

            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
        private void ShowAllTasks_Click(object sender, RoutedEventArgs e) {
            LoadAllTasks();
        }
        private void UpdateTaskStatus_Click(object sender, RoutedEventArgs e) {

            try
            {
                // 1. Validate Task ID
                if (!int.TryParse(UpdateTaskID.Text.Trim(), out int taskId))
                {
                    MessageBox.Show("Please enter a valid numeric Task ID.", "Invalid ID", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 2. Get values
                string newStatus = UpdateTaskStatus.Text.Trim();
                string completionDate = UpdateTaskCompletionDate.Text.Trim();

                // 3. Build dynamic update query
                var updateFields = new List<string>();
                var parameters = new List<(string paramName, object value)>();

                void AddField(string column, string paramName, object value)
                {
                    updateFields.Add($"{column} = @{paramName}");
                    parameters.Add((paramName, value));
                }

                // Validate and add status if provided
                if (!string.IsNullOrWhiteSpace(newStatus))
                {
                    if (newStatus.ToLower() != "on-going" && newStatus.ToLower() != "completed")
                    {
                        MessageBox.Show("Status must be either 'On-Going' or 'Completed'.", "Invalid Status", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    AddField("Status", "status", newStatus);
                }

                // Validate and add completion date if provided
                if (!string.IsNullOrWhiteSpace(completionDate))
                {
                    if (!DateTime.TryParse(completionDate, out _))
                    {
                        MessageBox.Show("Please enter a valid completion date in YYYY-MM-DD format.", "Invalid Date", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    AddField("CompletionDate", "compDate", completionDate);
                }

                // If no fields to update, show warning
                if (updateFields.Count == 0)
                {
                    MessageBox.Show("Please provide a new status or completion date to update.", "No Changes", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 4. Confirm update
                MessageBoxResult confirm = MessageBox.Show($"Update task ID {taskId} with the provided values?", "Confirm Update",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes)
                    return;

                // 5. Execute update
                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                // First check if task exists
                using var checkCmd = conn.CreateCommand();
                checkCmd.CommandText = "SELECT COUNT(*) FROM Tasks WHERE TaskID = @id";
                checkCmd.Parameters.AddWithValue("@id", taskId);
                int taskCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                if (taskCount == 0)
                {
                    MessageBox.Show($"Task ID {taskId} not found.", "Not Found", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string sql = $"UPDATE Tasks SET {string.Join(", ", updateFields)} WHERE TaskID = @id";
                using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;

                foreach (var (paramName, value) in parameters)
                    cmd.Parameters.AddWithValue($"@{paramName}", value);
                cmd.Parameters.AddWithValue("@id", taskId);

                int rowsAffected = cmd.ExecuteNonQuery();

                if (rowsAffected > 0)
                {
                    MessageBox.Show("Task updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Clear update fields
                    UpdateTaskID.Text = "";
                    UpdateTaskStatus.Text = "";
                    UpdateTaskCompletionDate.Text = "";

                    // Refresh the Tasks DataGrid
                    LoadAllTasks();
                }
                else
                {
                    MessageBox.Show("No changes were made.", "Update Failed", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        // Hours
        private void AddHours_Click(object sender, RoutedEventArgs e) {

            try
            {
                string empIdText = AddHoursEmpID.Text.Trim();
                string hoursText = AddHoursAmount.Text.Trim();
                string date = AddHoursDate.Text.Trim();

                if (!int.TryParse(empIdText, out int empId))
                {
                    MessageBox.Show("Please enter a valid numeric Employee ID.", "Invalid Employee ID", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var checkCmd = conn.CreateCommand();
                checkCmd.CommandText = "SELECT Name, Position FROM Employees WHERE EmployeeID = @id";
                checkCmd.Parameters.AddWithValue("@id", empId);

                string employeeName = "";
                string employeePosition = "";

                using (var reader = checkCmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        MessageBox.Show($"Employee ID {empId} does not exist.", "Employee Not Found", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    employeeName = reader.GetString(0);
                    employeePosition = reader.GetString(1);
                }

                if (!decimal.TryParse(hoursText, out decimal hours) || hours < 0)
                {
                    MessageBox.Show("Please enter valid hours worked (0 or positive number).", "Invalid Hours", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(date))
                {
                    MessageBox.Show("Please enter the date (YYYY-MM-DD).", "Missing Date", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!DateTime.TryParse(date, out _))
                {
                    MessageBox.Show("Please enter a valid date in YYYY-MM-DD format.", "Invalid Date", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                using var insertCmd = conn.CreateCommand();
                insertCmd.CommandText = @"
        INSERT INTO Hours (EmployeeID, Name, Position, Hours, Date)
        VALUES (@empId, @name, @position, @hours, @date)";

                insertCmd.Parameters.AddWithValue("@empId", empId);
                insertCmd.Parameters.AddWithValue("@name", employeeName);
                insertCmd.Parameters.AddWithValue("@position", employeePosition);
                insertCmd.Parameters.AddWithValue("@hours", hours);
                insertCmd.Parameters.AddWithValue("@date", date);

                insertCmd.ExecuteNonQuery();

                MessageBox.Show("Hours record added successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                AddHoursEmpID.Text = "";
                AddHoursAmount.Text = "";
                AddHoursDate.Text = "";

                LoadAllHours();

            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadAllHours()
        {
            using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM Hours ORDER BY HoursID DESC";
            HoursDataGrid.ItemsSource = ReadToDataTable(cmd).DefaultView;
        }
        private void SearchHours_Click(object sender, RoutedEventArgs e) {

            try
            {
                string keyword = SearchHoursBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(keyword))
                {
                    MessageBox.Show("Please enter a Hours ID, Employee ID, or Name to search.", "Search", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();

                // If keyword is numeric, search by exact HoursID or EmployeeID
                if (int.TryParse(keyword, out int id))
                {
                    // Check if it's a HoursID or EmployeeID (both numeric)
                    cmd.CommandText = "SELECT * FROM Hours WHERE HoursID = @id OR EmployeeID = @id";
                    cmd.Parameters.AddWithValue("@id", id);
                }
                else
                {
                    // Partial match on Name (case-insensitive)
                    cmd.CommandText = "SELECT * FROM Hours WHERE Name LIKE @name";
                    cmd.Parameters.AddWithValue("@name", $"%{keyword}%");
                }

                DataTable dt = ReadToDataTable(cmd);
                HoursDataGrid.ItemsSource = dt.DefaultView;

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show("No matching hours records found.", "Search", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void DeleteHours_Click(object sender, RoutedEventArgs e) {

            try
            {
                string keyword = SearchHoursBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(keyword))
                {
                    MessageBox.Show("Please enter a Hours ID or exact Name to delete.", "Delete", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Confirm deletion
                MessageBoxResult confirm = MessageBox.Show($"Are you sure you want to delete the hours record(s) matching '{keyword}'?",
                    "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (confirm != MessageBoxResult.Yes)
                    return;

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();

                // If keyword is numeric, delete by exact HoursID
                if (int.TryParse(keyword, out int hoursId))
                {
                    cmd.CommandText = "DELETE FROM Hours WHERE HoursID = @id";
                    cmd.Parameters.AddWithValue("@id", hoursId);
                }
                else
                {
                    // Exact match on Name (no wildcards)
                    cmd.CommandText = "DELETE FROM Hours WHERE Name = @name";
                    cmd.Parameters.AddWithValue("@name", keyword);
                }

                int rowsAffected = cmd.ExecuteNonQuery();

                if (rowsAffected == 0)
                {
                    MessageBox.Show("No matching hours records found to delete.", "Not Found", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show($"Successfully deleted {rowsAffected} hours record(s).", "Deleted", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Clear search box
                    SearchHoursBox.Text = "";

                    // Refresh the Hours DataGrid
                    LoadAllHours();
                }
            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void ShowAllHours_Click(object sender, RoutedEventArgs e) {
            LoadAllHours();
        }
        private void UpdateHours_Click(object sender, RoutedEventArgs e) {

            try
            {
                // 1. Validate Hours ID
                if (!int.TryParse(UpdateHoursID.Text.Trim(), out int hoursId))
                {
                    MessageBox.Show("Please enter a valid numeric Hours ID.", "Invalid ID", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 2. Collect values
                string hoursText = UpdateHoursAmount.Text.Trim();
                string date = UpdateHoursDate.Text.Trim();

                // 3. Build dynamic update query
                var updateFields = new List<string>();
                var parameters = new List<(string paramName, object value)>();

                void AddField(string column, string paramName, object value)
                {
                    updateFields.Add($"{column} = @{paramName}");
                    parameters.Add((paramName, value));
                }

                // Validate and add hours if provided
                if (!string.IsNullOrWhiteSpace(hoursText))
                {
                    if (!decimal.TryParse(hoursText, out decimal hours) || hours < 0)
                    {
                        MessageBox.Show("Hours must be a valid positive number or zero.", "Invalid Hours", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    AddField("Hours", "hours", hours);
                }

                // Validate and add date if provided
                if (!string.IsNullOrWhiteSpace(date))
                {
                    if (!DateTime.TryParse(date, out _))
                    {
                        MessageBox.Show("Please enter a valid date in YYYY-MM-DD format.", "Invalid Date", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    AddField("Date", "date", date);
                }

                // 4. If no fields to update, show warning
                if (updateFields.Count == 0)
                {
                    MessageBox.Show("Please provide Hours or Date to update.", "No Changes", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 5. Confirm update
                MessageBoxResult confirm = MessageBox.Show($"Update hours record ID {hoursId} with the provided values?", "Confirm Update",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes)
                    return;

                // 6. Execute update
                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                // Check if the record exists
                using var checkCmd = conn.CreateCommand();
                checkCmd.CommandText = "SELECT COUNT(*) FROM Hours WHERE HoursID = @id";
                checkCmd.Parameters.AddWithValue("@id", hoursId);
                int recordCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                if (recordCount == 0)
                {
                    MessageBox.Show($"Hours record with ID {hoursId} not found.", "Not Found", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string sql = $"UPDATE Hours SET {string.Join(", ", updateFields)} WHERE HoursID = @id";
                using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;

                foreach (var (paramName, value) in parameters)
                    cmd.Parameters.AddWithValue($"@{paramName}", value);
                cmd.Parameters.AddWithValue("@id", hoursId);

                int rowsAffected = cmd.ExecuteNonQuery();

                if (rowsAffected > 0)
                {
                    MessageBox.Show("Hours record updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Clear update fields
                    UpdateHoursID.Text = "";
                    UpdateHoursAmount.Text = "";
                    UpdateHoursDate.Text = "";

                    // Refresh the Hours DataGrid
                    LoadAllHours();
                }
                else
                {
                    MessageBox.Show("No changes were made.", "Update Failed", MessageBoxButton.OK, MessageBoxImage.Information);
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
