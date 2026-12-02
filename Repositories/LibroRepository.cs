using Microsoft.Data.Sqlite;
using Proyecto_Bliblotecta.Data;
using Proyecto_Bliblotecta.Models;

namespace Proyecto_Bliblotecta.Repositories;

public sealed class LibroRepository : ILibroRepository
{
    private readonly Database database;

    public LibroRepository(Database database)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
    }

    public bool Agregar(Libro libro)
    {
        ArgumentNullException.ThrowIfNull(libro);
        try
        {
            using SqliteConnection connection = database.GetConnection();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = libro.Id == 0
                ? """
                  INSERT INTO libros (isbn, titulo, autor, anio_publicacion, disponible)
                  VALUES ($isbn, $titulo, $autor, $anio, $disponible)
                  RETURNING id;
                  """
                : """
                  INSERT INTO libros (id, isbn, titulo, autor, anio_publicacion, disponible)
                  VALUES ($id, $isbn, $titulo, $autor, $anio, $disponible)
                  RETURNING id;
                  """;
            if (libro.Id != 0)
            {
                command.Parameters.AddWithValue("$id", libro.Id);
            }

            command.Parameters.AddWithValue("$isbn", libro.Isbn.Trim());
            command.Parameters.AddWithValue("$titulo", libro.Titulo);
            command.Parameters.AddWithValue("$autor", libro.Autor);
            command.Parameters.AddWithValue("$anio", libro.AnioPublicacion);
            command.Parameters.AddWithValue("$disponible", libro.Disponible ? 1 : 0);
            object? result = command.ExecuteScalar();
            if (result is null)
            {
                return false;
            }

            libro.Id = Convert.ToInt32(result);
            return true;
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            return false;
        }
    }

    public bool EliminarPorIsbn(string isbn)
    {
        using SqliteConnection connection = database.GetConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "DELETE FROM libros WHERE isbn = $isbn AND disponible = 1;";
        command.Parameters.AddWithValue("$isbn", isbn.Trim());
        try
        {
            return command.ExecuteNonQuery() == 1;
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            return false;
        }
    }

    public bool Actualizar(Libro libro)
    {
        ArgumentNullException.ThrowIfNull(libro);
        using SqliteConnection connection = database.GetConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE libros
            SET isbn = $isbn, titulo = $titulo, autor = $autor,
                anio_publicacion = $anio, disponible = $disponible
            WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$id", libro.Id);
        command.Parameters.AddWithValue("$isbn", libro.Isbn.Trim());
        command.Parameters.AddWithValue("$titulo", libro.Titulo);
        command.Parameters.AddWithValue("$autor", libro.Autor);
        command.Parameters.AddWithValue("$anio", libro.AnioPublicacion);
        command.Parameters.AddWithValue("$disponible", libro.Disponible ? 1 : 0);
        try
        {
            return command.ExecuteNonQuery() == 1;
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            return false;
        }
    }

    public List<Libro> ObtenerTodos()
    {
        using SqliteConnection connection = database.GetConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, isbn, titulo, autor, anio_publicacion, disponible
            FROM libros ORDER BY id;
            """;
        using SqliteDataReader reader = command.ExecuteReader();
        List<Libro> libros = new();
        while (reader.Read())
        {
            libros.Add(Mapear(reader));
        }

        return libros;
    }

    public Libro? BuscarPorIsbn(string isbn)
    {
        using SqliteConnection connection = database.GetConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, isbn, titulo, autor, anio_publicacion, disponible
            FROM libros WHERE isbn = $isbn;
            """;
        command.Parameters.AddWithValue("$isbn", isbn.Trim());
        using SqliteDataReader reader = command.ExecuteReader();
        return reader.Read() ? Mapear(reader) : null;
    }

    public int ObtenerTotal() => ObtenerConteo("SELECT COUNT(*) FROM libros;");

    public int ObtenerDisponibles() =>
        ObtenerConteo("SELECT COUNT(*) FROM libros WHERE disponible = 1;");

    private int ObtenerConteo(string sql)
    {
        using SqliteConnection connection = database.GetConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static Libro Mapear(SqliteDataReader reader)
    {
        return new Libro(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetInt32(4),
            reader.GetInt32(5) == 1);
    }
}
