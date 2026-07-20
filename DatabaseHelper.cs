using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using Microsoft.Data.Sqlite;

namespace InventoryHQ
{
    public static class DatabaseHelper
    {
        private static readonly string DbFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "InventoryHQ"
        );

        public static readonly string DbPath = Path.Combine(DbFolder, "InventoryHQ.db");

        public static string ConnectionString => $"Data Source={DbPath};";

        public static void InitializeDatabase()
        {
            // Create folder if it doesn't exist
            if (!Directory.Exists(DbFolder))
                Directory.CreateDirectory(DbFolder);

            using var conn = new SqliteConnection(ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"

                CREATE TABLE IF NOT EXISTS Items (
                    ItemID      INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name        TEXT    NOT NULL,
                    Manufacturer TEXT,
                    CostPrice   REAL    NOT NULL DEFAULT 0,
                    SellingPrice REAL   NOT NULL DEFAULT 0,
                    Quantity    INTEGER NOT NULL DEFAULT 0,
                    UnitOfMeasure TEXT
                );

                CREATE TABLE IF NOT EXISTS Sales (
                    SaleID          INTEGER PRIMARY KEY AUTOINCREMENT,
                    ItemID          INTEGER,
                    Name            TEXT,
                    Manufacturer    TEXT,
                    PurchasePriceAtSale REAL,
                    SellingPriceAtSale  REAL,
                    Quantity        INTEGER,
                    UnitOfMeasure   TEXT,
                    Profit          REAL,
                    Date            TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS Reports (
                    ReportID        INTEGER PRIMARY KEY AUTOINCREMENT,
                    TotalItem       INTEGER,
                    MaxItem         TEXT,
                    MinItem         TEXT,
                    LowItem         INTEGER,
                    TotalInvestment REAL,
                    TotalReturn     REAL,
                    TotalProfit     REAL,
                    Date            TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS Tools (
                    ToolID      INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name        TEXT    NOT NULL,
                    Quantity    INTEGER NOT NULL DEFAULT 0,
                    Condition   TEXT
                );

                CREATE TABLE IF NOT EXISTS Employees (
                    EmployeeID  INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name        TEXT    NOT NULL,
                    Phone       TEXT,
                    Email       TEXT,
                    Position    TEXT,
                    DateHired   TEXT
                );

                CREATE TABLE IF NOT EXISTS Tasks (
                    TaskID          INTEGER PRIMARY KEY AUTOINCREMENT,
                    EmployeeID      INTEGER,
                    Name            TEXT,
                    Description     TEXT,
                    Status          TEXT DEFAULT 'On-Going',
                    HoursWorked     REAL DEFAULT 0,
                    AssignedDate    TEXT,
                    CompletionDate  TEXT
                );

                CREATE TABLE IF NOT EXISTS Hours (
                    HoursID     INTEGER PRIMARY KEY AUTOINCREMENT,
                    EmployeeID  INTEGER,
                    Name        TEXT,
                    Position    TEXT,
                    Hours       REAL,
                    Date        TEXT
                );
            ";

            cmd.ExecuteNonQuery();
        }
    }
}
