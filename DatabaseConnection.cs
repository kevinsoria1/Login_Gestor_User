using MySql.Data.MySqlClient;
using System;

namespace Login1
{
    public class DatabaseConnection
    {
        // Corregido: SslMode=None con N mayúscula o eliminado
        private string connectionString = "Server=localhost;Port=3306;Database=home_videojuegos_db;Uid=fippy_user;Pwd=fippy123;";

        public MySqlConnection GetConnection()
        {
            return new MySqlConnection(connectionString);
        }
    }
}