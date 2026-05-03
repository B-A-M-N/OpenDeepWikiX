using System;
using System.Data;
using Microsoft.Data.Sqlite;

namespace KoalaWiki.DatabaseQuery
{
    /// <summary>
    /// SQLite Database Query Tool
    /// </summary>
    public class DatabaseQueryTool
    {
        private readonly string _connectionString;

        public DatabaseQueryTool(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Execute SQL query and return results
        /// </summary>
        /// <param name="sql">SQL query statement</param>
        /// <returns>Query result</returns>
        public DataTable ExecuteQuery(string sql)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            using var command = new SqliteCommand(sql, connection);
            using var reader = command.ExecuteReader();

            var dataTable = new DataTable();
            dataTable.Load(reader);

            return dataTable;
        }

        /// <summary>
        /// Get all tables in the database
        /// </summary>
        /// <returns>Table name list</returns>
        public DataTable GetTables()
        {
            const string sql = "SELECT name FROM sqlite_master WHERE type='table' ORDER BY name;";
            return ExecuteQuery(sql);
        }

        /// <summary>
        /// Get column information of the table
        /// </summary>
        /// <param name="tableName">Table name</param>
        /// <returns>Column info</returns>
        public DataTable GetTableSchema(string tableName)
        {
            var sql = $"PRAGMA table_info({tableName});";
            return ExecuteQuery(sql);
        }

        /// <summary>
        /// Get data from the table
        /// </summary>
        /// <param name="tableName">Table name</param>
        /// <param name="limit">Limit the number of returned rows</param>
        /// <returns>Table data</returns>
        public DataTable GetTableData(string tableName, int limit = 10)
        {
            var sql = $"SELECT * FROM {tableName} LIMIT {limit};";
            return ExecuteQuery(sql);
        }

        /// <summary>
        /// Get row count of the table
        /// </summary>
        /// <param name="tableName">Table name</param>
        /// <returns>Row count</returns>
        public int GetTableRowCount(string tableName)
        {
            var sql = $"SELECT COUNT(*) as Count FROM {tableName};";
            var result = ExecuteQuery(sql);
            return Convert.ToInt32(result.Rows[0]["Count"]);
        }

        /// <summary>
        /// Print data table
        /// </summary>
        /// <param name="dataTable">Data table</param>
        /// <param name="title">Title</param>
        public static void PrintDataTable(DataTable dataTable, string title = "")
        {
            if (!string.IsNullOrEmpty(title))
            {
                Console.WriteLine($"\n=== {title} ===");
            }

            if (dataTable.Rows.Count == 0)
            {
                Console.WriteLine("No data");
                return;
            }

            // Print column names
            foreach (DataColumn column in dataTable.Columns)
            {
                Console.Write($"{column.ColumnName,-20}");
            }
            Console.WriteLine();
            Console.WriteLine(new string('-', dataTable.Columns.Count * 20));

            // Print data rows
            foreach (DataRow row in dataTable.Rows)
            {
                foreach (DataColumn column in dataTable.Columns)
                {
                    var value = row[column]?.ToString() ?? "NULL";
                    if (value.Length > 18)
                    {
                        value = value.Substring(0, 15) + "...";
                    }
                    Console.Write($"{value,-20}");
                }
                Console.WriteLine();
            }

            Console.WriteLine($"Total: {dataTable.Rows.Count} rows");
        }
    }

    /// <summary>
    /// Main program
    /// </summary>
    public class Program
    {
        public static void Main(string[] args)
        {
            // Read connection string from configuration file
            var connectionString = "Data Source=/data/KoalaWiki.db";
            
            // If Windows system, use relative path
            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                connectionString = "Data Source=..\\..\\..\\..\\data\\KoalaWiki.db";
            }

            var queryTool = new DatabaseQueryTool(connectionString);

            try
            {
                Console.WriteLine("KoalaWiki Database Query Tool");
                Console.WriteLine("=========================");

                // Show all tables
                var tables = queryTool.GetTables();
                DatabaseQueryTool.PrintDataTable(tables, "Database table list");

                // Query the first few rows of data for each table
                foreach (DataRow row in tables.Rows)
                {
                    var tableName = row["name"].ToString();
                    if (tableName.StartsWith("sqlite_")) continue; // Skip SQLite system tables

                    Console.WriteLine($"\nTable: {tableName}");
                    
                    // Show table structure
                    var schema = queryTool.GetTableSchema(tableName);
                    Console.WriteLine($"Column count: {schema.Rows.Count}");
                    
                    // Show row count
                    var rowCount = queryTool.GetTableRowCount(tableName);
                    Console.WriteLine($"Row count: {rowCount}");
                    
                    // Show the first few rows of data
                    var data = queryTool.GetTableData(tableName, 3);
                    if (data.Rows.Count > 0)
                    {
                        DatabaseQueryTool.PrintDataTable(data, $"{tableName} Table data (First 3 rows)");
                    }
                    
                    Console.WriteLine(new string('=', 50));
                }

                // Execute some specific queries
                Console.WriteLine("\n=== Statistics ===");
                
                // Repository statistics
                var warehouseCount = queryTool.ExecuteQuery("SELECT COUNT(*) as Count FROM Warehouses");
                Console.WriteLine($"Total repositories: {warehouseCount.Rows[0]["Count"]}");

                // User statistics
                var userCount = queryTool.ExecuteQuery("SELECT COUNT(*) as Count FROM Users");
                Console.WriteLine($"Total users: {userCount.Rows[0]["Count"]}");

                // Document statistics
                var documentCount = queryTool.ExecuteQuery("SELECT COUNT(*) as Count FROM Documents");
                Console.WriteLine($"Total documents: {documentCount.Rows[0]["Count"]}");

                // Recently created repositories
                var recentWarehouses = queryTool.ExecuteQuery(@"
                    SELECT Name, OrganizationName, Status, CreatedAt 
                    FROM Warehouses 
                    ORDER BY CreatedAt DESC 
                    LIMIT 5");
                DatabaseQueryTool.PrintDataTable(recentWarehouses, "Recently created repositories");

                // User activity statistics
                var activeUsers = queryTool.ExecuteQuery(@"
                    SELECT u.Name, u.Email, COUNT(ar.Id) as AccessCount
                    FROM Users u
                    LEFT JOIN AccessRecords ar ON u.Id = ar.UserId
                    GROUP BY u.Id, u.Name, u.Email
                    ORDER BY AccessCount DESC
                    LIMIT 10");
                if (activeUsers.Rows.Count > 0)
                {
                    DatabaseQueryTool.PrintDataTable(activeUsers, "Most active users (Top 10)");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
            }

            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }
    }
}