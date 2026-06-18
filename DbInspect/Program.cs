using System;
using System.Threading.Tasks;
using Npgsql;

namespace DbInspect
{
    class Program
    {
        static async Task Main(string[] args)
        {
            string connString = "Host=aws-1-ap-northeast-2.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.bslsqcnjztxdsacckiap;Password=jzicb1R8pT3`;SSL Mode=Require;Trust Server Certificate=true";
            
            try
            {
                using var conn = new NpgsqlConnection(connString);
                await conn.OpenAsync();

                string[] tablesToCheck = { 
                    "qo_detail", 
                    "qo_detail_desc",
                    "qo_detail_pro",
                    "qo_content"
                };

                foreach (var tbl in tablesToCheck)
                {
                    Console.WriteLine($"\n--- {tbl} ---");
                    string schema = "";
                    string name = "";
                    
                    {
                        using var cmd = conn.CreateCommand();
                        cmd.CommandText = @"
                            SELECT table_schema, table_name 
                            FROM information_schema.tables 
                            WHERE table_name = @tbl;";
                        cmd.Parameters.AddWithValue("tbl", tbl);
                        using var reader = await cmd.ExecuteReaderAsync();
                        if (await reader.ReadAsync())
                        {
                            schema = reader.GetString(0);
                            name = reader.GetString(1);
                        }
                    }

                    if (!string.IsNullOrEmpty(schema))
                    {
                        using var cmdCols = conn.CreateCommand();
                        cmdCols.CommandText = @"
                            SELECT column_name, data_type, is_nullable 
                            FROM information_schema.columns 
                            WHERE table_schema = @schema AND table_name = @name
                            ORDER BY ordinal_position;";
                        cmdCols.Parameters.AddWithValue("schema", schema);
                        cmdCols.Parameters.AddWithValue("name", name);
                        using var readerCols = await cmdCols.ExecuteReaderAsync();
                        while (await readerCols.ReadAsync())
                        {
                            Console.WriteLine($"  {readerCols.GetString(0)} ({readerCols.GetString(1)}, {readerCols.GetString(2)})");
                        }
                    }
                    else
                    {
                        Console.WriteLine($"  NOT FOUND");
                    }
                }

                Console.WriteLine("\n--- Sample qo_setup rows ---");
                {
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = "SELECT * FROM qo.qo_setup";
                    using var reader = await cmd.ExecuteReaderAsync();
                    var cols = reader.GetColumnSchema();
                    Console.WriteLine(string.Join(" | ", cols.Select(c => c.ColumnName)));
                    while (await reader.ReadAsync())
                    {
                        var vals = new object[reader.FieldCount];
                        reader.GetValues(vals);
                        Console.WriteLine(string.Join(" | ", vals.Select(v => v?.ToString() ?? "NULL")));
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
        }
    }
}
