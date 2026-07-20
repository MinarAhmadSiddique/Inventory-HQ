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
    /// Interaction logic for DashBoardView.xaml
    /// </summary>
    public partial class DashBoardView : UserControl
    {
        private int totalItemsSoldToday;
        private string maxSaleToday;
        private string minSaleToday;
        private int lowStockCount;

        private decimal todayInvestment;
        private decimal todayReturn;
        private decimal todayProfit;
        public DashBoardView()
        {
            InitializeComponent();
            this.IsVisibleChanged += DashBoardView_IsVisibleChanged;
        }

        private void DashBoardView_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            // Reload data when the control becomes visible
            if (this.IsVisible)
            {
                try
                {
                    LoadTodaySalesMetrics();
                    LoadTodayFinancials();
                    LoadMonthlyTotalsFromReports();
                    LoadComparison();
                    LoadTopManufacturers();
                    LoadTopBottomItems();
                    LoadTopBottomProfitItems();
                    SaveReport_Click(null, null);
                    LoadAllReports();
                }catch(SqliteException ex)
                {
                    MessageBox.Show($"Database error loading dashboard: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }catch(Exception ex)
                {
                    MessageBox.Show($"Error loading dashboard: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
        private void LoadTodaySalesMetrics()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");

            using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
            conn.Open();

            // 1. Total items sold today
            using var cmdTotal = conn.CreateCommand();
            cmdTotal.CommandText = "SELECT COALESCE(SUM(Quantity), 0) FROM Sales WHERE Date = @today";
            cmdTotal.Parameters.AddWithValue("@today", today);
            totalItemsSoldToday = Convert.ToInt32(cmdTotal.ExecuteScalar());
            TotalItemsSold.Text = totalItemsSoldToday.ToString();

            // 2. Max sale item name (most expensive sold today)
            using var cmdMax = conn.CreateCommand();
            cmdMax.CommandText = @"
        SELECT Name, SellingPriceAtSale 
        FROM Sales 
        WHERE Date = @today 
        ORDER BY SellingPriceAtSale DESC 
        LIMIT 1";
            cmdMax.Parameters.AddWithValue("@today", today);
            using var readerMax = cmdMax.ExecuteReader();
            if (readerMax.Read())
            {
                string maxItemName = readerMax.GetString(0);
                MaxItemSale.Text = maxItemName;
                maxSaleToday = maxItemName;// display only name
            }
            else
            {
                MaxItemSale.Text = "—";
                maxSaleToday = "-";
            }

            // 3. Min sale item name (cheapest sold today)
            using var cmdMin = conn.CreateCommand();
            cmdMin.CommandText = @"
        SELECT Name, SellingPriceAtSale 
        FROM Sales 
        WHERE Date = @today 
        ORDER BY SellingPriceAtSale ASC 
        LIMIT 1";
            cmdMin.Parameters.AddWithValue("@today", today);
            using var readerMin = cmdMin.ExecuteReader();
            if (readerMin.Read())
            {
                string minItemName = readerMin.GetString(0);
                MinItemSale.Text = minItemName;
                minSaleToday = minItemName;
            }
            else
            {
                MinItemSale.Text = "—";
                minSaleToday = "-";
            }

            // 4. Low stock items (quantity < 5)
            using var cmdLow = conn.CreateCommand();
            cmdLow.CommandText = "SELECT COUNT(*) FROM Items WHERE Quantity < 5";
            lowStockCount = Convert.ToInt32(cmdLow.ExecuteScalar());
            LowStockItems.Text = lowStockCount.ToString();
        }

        private void LoadTodayFinancials()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");

            using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
            conn.Open();

            // Investment today
            using var cmdInv = conn.CreateCommand();
            cmdInv.CommandText = "SELECT COALESCE(SUM(PurchasePriceAtSale * Quantity), 0) FROM Sales WHERE Date = @today";
            cmdInv.Parameters.AddWithValue("@today", today);
            todayInvestment = Convert.ToDecimal(cmdInv.ExecuteScalar());
            TodayInvestment.Text = $"${todayInvestment:F2}";

            // Return today
            using var cmdRet = conn.CreateCommand();
            cmdRet.CommandText = "SELECT COALESCE(SUM(SellingPriceAtSale * Quantity), 0) FROM Sales WHERE Date = @today";
            cmdRet.Parameters.AddWithValue("@today", today);
            todayReturn = Convert.ToDecimal(cmdRet.ExecuteScalar());
            TodayReturn.Text = $"${todayReturn:F2}";

            todayProfit = todayReturn - todayInvestment;
            TodayProfit.Text = $"${todayProfit:F2}";
        }




        private void SaveReport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string today = DateTime.Now.ToString("yyyy-MM-dd");

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                // Check if a report for today already exists
                using var checkCmd = conn.CreateCommand();
                checkCmd.CommandText = "SELECT COUNT(*) FROM Reports WHERE Date = @date";
                checkCmd.Parameters.AddWithValue("@date", today);
                int exists = Convert.ToInt32(checkCmd.ExecuteScalar());

                if (exists > 0)
                {
                    // Update existing report
                    using var updateCmd = conn.CreateCommand();
                    updateCmd.CommandText = @"
            UPDATE Reports SET 
                TotalItem = @totalItem,
                MaxItem = @maxItem,
                MinItem = @minItem,
                LowItem = @lowItem,
                TotalInvestment = @inv,
                TotalReturn = @ret,
                TotalProfit = @profit
            WHERE Date = @date";
                    updateCmd.Parameters.AddWithValue("@totalItem", totalItemsSoldToday);
                    updateCmd.Parameters.AddWithValue("@maxItem", maxSaleToday);
                    updateCmd.Parameters.AddWithValue("@minItem", minSaleToday);
                    updateCmd.Parameters.AddWithValue("@lowItem", lowStockCount);
                    updateCmd.Parameters.AddWithValue("@inv", todayInvestment);
                    updateCmd.Parameters.AddWithValue("@ret", todayReturn);
                    updateCmd.Parameters.AddWithValue("@profit", todayProfit);
                    updateCmd.Parameters.AddWithValue("@date", today);
                    updateCmd.ExecuteNonQuery();
                }
                else
                {
                    // Insert new report
                    using var insertCmd = conn.CreateCommand();
                    insertCmd.CommandText = @"
            INSERT INTO Reports (TotalItem, MaxItem, MinItem, LowItem, TotalInvestment, TotalReturn, TotalProfit, Date)
            VALUES (@totalItem, @maxItem, @minItem, @lowItem, @inv, @ret, @profit, @date)";
                    insertCmd.Parameters.AddWithValue("@totalItem", totalItemsSoldToday);
                    insertCmd.Parameters.AddWithValue("@maxItem", maxSaleToday);
                    insertCmd.Parameters.AddWithValue("@minItem", minSaleToday);
                    insertCmd.Parameters.AddWithValue("@lowItem", lowStockCount);
                    insertCmd.Parameters.AddWithValue("@inv", todayInvestment);
                    insertCmd.Parameters.AddWithValue("@ret", todayReturn);
                    insertCmd.Parameters.AddWithValue("@profit", todayProfit);
                    insertCmd.Parameters.AddWithValue("@date", today);
                    insertCmd.ExecuteNonQuery();
                }

                LoadAllReports();
            }
            catch (SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadMonthlyTotalsFromReports()
        {
            string currentMonth = DateTime.Now.ToString("yyyy-MM");
            string startOfMonth = $"{currentMonth}-01";
            string endOfMonth = DateTime.Now.AddMonths(1).ToString("yyyy-MM-01"); // first day of next month

            using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
        SELECT 
            COALESCE(SUM(TotalInvestment), 0),
            COALESCE(SUM(TotalReturn), 0),
            COALESCE(SUM(TotalProfit), 0)
        FROM Reports
        WHERE Date >= @start AND Date < @end";
            cmd.Parameters.AddWithValue("@start", startOfMonth);
            cmd.Parameters.AddWithValue("@end", endOfMonth);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                decimal monthInvestment = reader.GetDecimal(0);
                decimal monthReturn = reader.GetDecimal(1);
                decimal monthProfit = reader.GetDecimal(2);

                MonthInvestment.Text = $"${monthInvestment:F2}";
                MonthReturn.Text = $"${monthReturn:F2}";
                MonthProfit.Text = $"${monthProfit:F2}";
            }
        }

        private (decimal returnAmount, decimal profitAmount) GetMonthTotals(int year, int month)
        {
            string startDate = $"{year}-{month:D2}-01";
            string endDate = new DateTime(year, month, 1).AddMonths(1).ToString("yyyy-MM-dd");

            using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
        SELECT COALESCE(SUM(TotalReturn), 0), COALESCE(SUM(TotalProfit), 0)
        FROM Reports
        WHERE Date >= @start AND Date < @end";
            cmd.Parameters.AddWithValue("@start", startDate);
            cmd.Parameters.AddWithValue("@end", endDate);
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
                return (reader.GetDecimal(0), reader.GetDecimal(1));
            return (0, 0);
        }

        private void LoadComparison()
        {
            DateTime now = DateTime.Now;
            int currentYear = now.Year;
            int currentMonth = now.Month;

            // Get current month totals (to date – all days already saved)
            var (currentReturn, currentProfit) = GetMonthTotals(currentYear, currentMonth);

            // Get previous month totals
            DateTime prevMonth = now.AddMonths(-1);
            int prevYear = prevMonth.Year;
            int prevMonthNum = prevMonth.Month;
            var (prevReturn, prevProfit) = GetMonthTotals(prevYear, prevMonthNum);

            // Calculate changes
            decimal returnChange = 0, profitChange = 0;
            string returnSign = "", profitSign = "";
            if (prevReturn != 0)
            {
                returnChange = (currentReturn - prevReturn) / prevReturn * 100;
                returnSign = returnChange >= 0 ? "↑" : "↓";
            }
            else if (currentReturn > 0)
                returnChange = 100; // from zero to positive

            if (prevProfit != 0)
            {
                profitChange = (currentProfit - prevProfit) / prevProfit * 100;
                profitSign = profitChange >= 0 ? "↑" : "↓";
            }
            else if (currentProfit > 0)
                profitChange = 100;

            // Update UI (assuming TextBlocks named SaleComparison and ProfitComparison)
            SaleComparison.Text = $"{returnSign} {Math.Abs(returnChange):F1}%";
            ProfitComparison.Text = $"{profitSign} {Math.Abs(profitChange):F1}%";

            // Optional: color the text (green for positive, red for negative)
            SaleComparison.Foreground = returnChange >= 0 ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#5dcaa5"))
                                                          : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#f09595"));
            ProfitComparison.Foreground = profitChange >= 0 ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#5dcaa5"))
                                                            : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#f09595"));

            if (profitChange > 10)
                DecisionText.Text = "Excellent growth! Consider expanding stock of top performers.";
            else if (profitChange < -10)
                DecisionText.Text = "Profit declined. Review pricing or reduce costs.";
            else
                DecisionText.Text = "Stable performance. Monitor trends.";
        }

        private void LoadTopBottomItems()
        {
            string currentMonth = DateTime.Now.ToString("yyyy-MM");
            string startOfMonth = $"{currentMonth}-01";
            string startOfNextMonth = DateTime.Now.AddMonths(1).ToString("yyyy-MM-01");

            using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
            conn.Open();

            // Most sold (top 10 by quantity)
            using var cmdMost = conn.CreateCommand();
            cmdMost.CommandText = @"
        SELECT Name, SUM(Quantity) as TotalQty
        FROM Sales
        WHERE Date >= @start AND Date < @end
        GROUP BY Name
        ORDER BY TotalQty DESC
        LIMIT 10";
            cmdMost.Parameters.AddWithValue("@start", startOfMonth);
            cmdMost.Parameters.AddWithValue("@end", startOfNextMonth);
            DataTable mostSoldDt = ReadToDataTable(cmdMost);
            MostSoldDataGrid.ItemsSource = mostSoldDt.DefaultView;

            // Least sold (bottom 10 by quantity) – only items that had at least one sale
            using var cmdLeast = conn.CreateCommand();
            cmdLeast.CommandText = @"
        SELECT Name, SUM(Quantity) as TotalQty
        FROM Sales
        WHERE Date >= @start AND Date < @end
        GROUP BY Name
        ORDER BY TotalQty ASC
        LIMIT 10";
            cmdLeast.Parameters.AddWithValue("@start", startOfMonth);
            cmdLeast.Parameters.AddWithValue("@end", startOfNextMonth);
            DataTable leastSoldDt = ReadToDataTable(cmdLeast);
            LeastSoldDataGrid.ItemsSource = leastSoldDt.DefaultView;
        }
        private void SearchReport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string date = SearchReportDate.Text.Trim();

                if (string.IsNullOrWhiteSpace(date))
                {
                    MessageBox.Show("Please enter a date in YYYY-MM-DD format.", "Search", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Optional: validate date format
                if (!DateTime.TryParse(date, out _))
                {
                    MessageBox.Show("Invalid date format. Please use YYYY-MM-DD.", "Search", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
                conn.Open();

                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT * FROM Reports WHERE Date = @date ORDER BY Date DESC";
                cmd.Parameters.AddWithValue("@date", date);

                DataTable dt = ReadToDataTable(cmd);
                ReportsDataGrid.ItemsSource = dt.DefaultView;

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show($"No report found for date: {date}", "Search", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }catch(SqliteException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }catch(Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadTopManufacturers()
        {
            string currentMonth = DateTime.Now.ToString("yyyy-MM");
            string startOfMonth = $"{currentMonth}-01";
            string startOfNextMonth = DateTime.Now.AddMonths(1).ToString("yyyy-MM-01");

            using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
            conn.Open();

            // Top manufacturer by total items sold (sum of Quantity)
            using var cmdSales = conn.CreateCommand();
            cmdSales.CommandText = @"
        SELECT Manufacturer, SUM(Quantity) as TotalQty
        FROM Sales
        WHERE Date >= @start AND Date < @end
        GROUP BY Manufacturer
        ORDER BY TotalQty DESC
        LIMIT 1";
            cmdSales.Parameters.AddWithValue("@start", startOfMonth);
            cmdSales.Parameters.AddWithValue("@end", startOfNextMonth);
           
            
            
                // Need to get both Manufacturer and TotalQty – use ExecuteReader
                using var reader = cmdSales.ExecuteReader();
                if (reader.Read())
                {
                    string topManuBySales = reader.GetString(0);
                    int totalQty = reader.GetInt32(1);
                    TopManufacturerBySales.Text = $"{topManuBySales} ({totalQty} items)";
                }
                else
                    TopManufacturerBySales.Text = "—";
            
            

            // Top manufacturer by total profit
            using var cmdProfit = conn.CreateCommand();
            cmdProfit.CommandText = @"
        SELECT Manufacturer, SUM(Profit) as TotalProfit
        FROM Sales
        WHERE Date >= @start AND Date < @end
        GROUP BY Manufacturer
        ORDER BY TotalProfit DESC
        LIMIT 1";
            cmdProfit.Parameters.AddWithValue("@start", startOfMonth);
            cmdProfit.Parameters.AddWithValue("@end", startOfNextMonth);
            using var profitReader = cmdProfit.ExecuteReader();
            if (profitReader.Read())
            {
                string topManuByProfit = profitReader.GetString(0);
                decimal totalProfit = profitReader.GetDecimal(1);
                TopManufacturerByProfit.Text = $"{topManuByProfit} (${totalProfit:F2})";
            }
            else
                TopManufacturerByProfit.Text = "—";
        }

        private void LoadTopBottomProfitItems()
        {
            string currentMonth = DateTime.Now.ToString("yyyy-MM");
            string startOfMonth = $"{currentMonth}-01";
            string startOfNextMonth = DateTime.Now.AddMonths(1).ToString("yyyy-MM-01");

            using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
            conn.Open();

            // Most profit (top 10 by total profit)
            using var cmdMostProfit = conn.CreateCommand();
            cmdMostProfit.CommandText = @"
        SELECT Name, SUM(Profit) as TotalProfit
        FROM Sales
        WHERE Date >= @start AND Date < @end
        GROUP BY Name
        ORDER BY TotalProfit DESC
        LIMIT 10";
            cmdMostProfit.Parameters.AddWithValue("@start", startOfMonth);
            cmdMostProfit.Parameters.AddWithValue("@end", startOfNextMonth);
            DataTable mostProfitDt = ReadToDataTable(cmdMostProfit);
            MostProfitDataGrid.ItemsSource = mostProfitDt.DefaultView;

            // Least profit (bottom 10 by total profit) – includes low or negative profit items
            using var cmdLeastProfit = conn.CreateCommand();
            cmdLeastProfit.CommandText = @"
        SELECT Name, SUM(Profit) as TotalProfit
        FROM Sales
        WHERE Date >= @start AND Date < @end
        GROUP BY Name
        ORDER BY TotalProfit ASC
        LIMIT 10";
            cmdLeastProfit.Parameters.AddWithValue("@start", startOfMonth);
            cmdLeastProfit.Parameters.AddWithValue("@end", startOfNextMonth);
            DataTable leastProfitDt = ReadToDataTable(cmdLeastProfit);
            LeastProfitDataGrid.ItemsSource = leastProfitDt.DefaultView;
        }

        private void ShowAllReports_Click(object sender, RoutedEventArgs e)
        {
            LoadAllReports();
        }

        private void LoadAllReports()
        {
            using var conn = new SqliteConnection(DatabaseHelper.ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM Reports ORDER BY Date DESC";
            ReportsDataGrid.ItemsSource = ReadToDataTable(cmd).DefaultView;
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
    }
}
