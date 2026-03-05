using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;

namespace RestaurantPOS
{
    public static class DatabaseHelper
    {
        private static string connectionString = @"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=c:\product\POS\MainPOS\dinurss.mdb;Jet OLEDB:Database Password=dinu;";
        
        // Fallback for older 32-bit systems if ACE.OLEDB.12.0 is not installed
        private static string fallbackConnectionString = @"Provider=Microsoft.Jet.OLEDB.4.0;Data Source=c:\product\POS\MainPOS\dinurss.mdb;Jet OLEDB:Database Password=dinu;";

        public static OleDbConnection GetConnection()
        {
            try
            {
                var conn = new OleDbConnection(connectionString);
                conn.Open();
                return conn;
            }
            catch (Exception)
            {
                try
                {
                    var conn = new OleDbConnection(fallbackConnectionString);
                    conn.Open();
                    return conn;
                }
                catch (Exception ex)
                {
                    throw new Exception("Unable to connect to the MS Access database. Please ensure Microsoft Access Database Engine is installed.", ex);
                }
            }
        }

        public static DataTable ExecuteQuery(string query)
        {
            using (var conn = GetConnection())
            {
                using (var cmd = new OleDbCommand(query, conn))
                {
                    using (var adapter = new OleDbDataAdapter(cmd))
                    {
                        var dt = new DataTable();
                        adapter.Fill(dt);
                        return dt;
                    }
                }
            }
        }

        public static int ExecuteNonQuery(string query)
        {
            using (var conn = GetConnection())
            {
                using (var cmd = new OleDbCommand(query, conn))
                {
                    return cmd.ExecuteNonQuery();
                }
            }
        }

        /// <summary>Executes a parameterized query - avoids Access data type mismatch issues.</summary>
        public static int ExecuteNonQueryWithParams(string query, OleDbParameter[] parameters)
        {
            using (var conn = GetConnection())
            {
                using (var cmd = new OleDbCommand(query, conn))
                {
                    if (parameters != null)
                        cmd.Parameters.AddRange(parameters);
                    return cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
