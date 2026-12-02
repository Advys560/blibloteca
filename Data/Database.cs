using Microsoft.Data.Sqlite;

namespace Proyecto_Bliblotecta.Data;

public sealed class Database
{
    private readonly string connectionString;

    public Database()
    {
        string localApplicationData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string databasePath = Path.Combine(localApplicationData, "biblioteca.db");
        Directory.CreateDirectory(localApplicationData);

        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true
        }.ToString();
    }

    public SqliteConnection GetConnection()
    {
        SqliteConnection connection = new(connectionString);
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public void Initialize()
    {
        using SqliteConnection connection = GetConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            CREATE TABLE IF NOT EXISTS libros (
                id INTEGER PRIMARY KEY,
                isbn TEXT NOT NULL UNIQUE COLLATE NOCASE,
                titulo TEXT NOT NULL,
                autor TEXT NOT NULL,
                anio_publicacion INTEGER NOT NULL CHECK (anio_publicacion > 0),
                disponible INTEGER NOT NULL CHECK (disponible IN (0, 1))
            ) STRICT;

            CREATE TABLE IF NOT EXISTS usuarios (
                id INTEGER PRIMARY KEY,
                nombre TEXT NOT NULL,
                correo TEXT NOT NULL UNIQUE COLLATE NOCASE,
                activo INTEGER NOT NULL CHECK (activo IN (0, 1))
            ) STRICT;

            CREATE TABLE IF NOT EXISTS prestamos (
                id INTEGER PRIMARY KEY,
                usuario_id INTEGER NOT NULL,
                libro_id INTEGER NOT NULL,
                fecha_prestamo TEXT NOT NULL,
                fecha_devolucion TEXT,
                estado TEXT NOT NULL CHECK (estado IN ('Pendiente', 'Vencido', 'Devuelto')),
                FOREIGN KEY (usuario_id) REFERENCES usuarios(id),
                FOREIGN KEY (libro_id) REFERENCES libros(id),
                CHECK (fecha_devolucion IS NULL OR estado = 'Devuelto')
            ) STRICT;
            """;
        command.ExecuteNonQuery();
    }
}
