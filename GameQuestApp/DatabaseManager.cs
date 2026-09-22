using System;
using System.Data;
using MySqlConnector;
using System.Collections.Generic;

namespace GameQuestApp
{
    public class DatabaseManager
    {
        private string connectionString = "server=localhost;user=root;password=YOUR_PASSWORD;database=gamequest_db;port=3306";

        public MySqlConnection GetConnection()
        {
            return new MySqlConnection(connectionString);
        }

        public DataTable ExecuteQuery(string query, Dictionary<string, object> parameters = null)
        {
            using (var conn = GetConnection())
            {
                conn.Open();
                using (var cmd = new MySqlCommand(query, conn))
                {
                    if (parameters != null)
                    {
                        foreach (var p in parameters)
                        {
                            cmd.Parameters.AddWithValue(p.Key, p.Value);
                        }
                    }

                    using (var adapter = new MySqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        return dt;
                    }
                }
            }
        }

        public int ExecuteNonQuery(string query, Dictionary<string, object> parameters = null)
        {
            using (var conn = GetConnection())
            {
                conn.Open();
                using (var cmd = new MySqlCommand(query, conn))
                {
                    if (parameters != null)
                    {
                        foreach (var p in parameters)
                        {
                            cmd.Parameters.AddWithValue(p.Key, p.Value);
                        }
                    }
                    return cmd.ExecuteNonQuery();
                }
            }
        }
        
        public object ExecuteScalar(string query, Dictionary<string, object> parameters = null)
        {
            using (var conn = GetConnection())
            {
                conn.Open();
                using (var cmd = new MySqlCommand(query, conn))
                {
                    if (parameters != null)
                    {
                        foreach (var p in parameters)
                        {
                            cmd.Parameters.AddWithValue(p.Key, p.Value);
                        }
                    }
                    return cmd.ExecuteScalar();
                }
            }
        }

        public bool ExecuteTransaction(List<string> queries, List<Dictionary<string, object>> parametersList)
        {
            using (var conn = GetConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        for (int i = 0; i < queries.Count; i++)
                        {
                            using (var cmd = new MySqlCommand(queries[i], conn, transaction))
                            {
                                if (parametersList[i] != null)
                                {
                                    foreach (var p in parametersList[i])
                                    {
                                        cmd.Parameters.AddWithValue(p.Key, p.Value);
                                    }
                                }
                                cmd.ExecuteNonQuery();
                            }
                        }
                        transaction.Commit();
                        return true;
                    }
                    catch (Exception)
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
