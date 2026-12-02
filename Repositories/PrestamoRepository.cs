using System.Globalization;
using Microsoft.Data.Sqlite;
using Proyecto_Bliblotecta.Data;
using Proyecto_Bliblotecta.Models;

namespace Proyecto_Bliblotecta.Repositories;

public sealed class PrestamoRepository : IPrestamoRepository
{
    private readonly Database database;

    public PrestamoRepository(Database database)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
    }

    public bool Registrar(Prestamo prestamo)
    {
        ArgumentNullException.ThrowIfNull(prestamo);
        using SqliteConnection connection = database.GetConnection();
        using SqliteTransaction transaction = connection.BeginTransaction();
        try
        {
            using (SqliteCommand updateBook = connection.CreateCommand())
            {
                updateBook.Transaction = transaction;
                updateBook.CommandText =
                    "UPDATE libros SET disponible = 0 WHERE id = $libro_id AND disponible = 1;";
                updateBook.Parameters.AddWithValue("$libro_id", prestamo.LibroAsociado?.Id ?? 0);
                if (updateBook.ExecuteNonQuery() != 1)
                {
                    transaction.Rollback();
                    return false;
                }
            }

            using SqliteCommand insertLoan = connection.CreateCommand();
            insertLoan.Transaction = transaction;
            insertLoan.CommandText = prestamo.Id == 0
                ? """
                  INSERT INTO prestamos (usuario_id, libro_id, fecha_prestamo, fecha_devolucion, estado)
                  SELECT $usuario_id, $libro_id, $fecha_prestamo, NULL, $estado
                  WHERE EXISTS (
                      SELECT 1 FROM usuarios WHERE id = $usuario_id AND activo = 1
                  )
                  RETURNING id;
                  """
                : """
                  INSERT INTO prestamos (id, usuario_id, libro_id, fecha_prestamo, fecha_devolucion, estado)
                  SELECT $id, $usuario_id, $libro_id, $fecha_prestamo, NULL, $estado
                  WHERE EXISTS (
                      SELECT 1 FROM usuarios WHERE id = $usuario_id AND activo = 1
                  )
                  RETURNING id;
                  """;
            if (prestamo.Id != 0)
            {
                insertLoan.Parameters.AddWithValue("$id", prestamo.Id);
            }

            insertLoan.Parameters.AddWithValue("$usuario_id", prestamo.Usuario.Id);
            insertLoan.Parameters.AddWithValue("$libro_id", prestamo.LibroAsociado?.Id ?? 0);
            insertLoan.Parameters.AddWithValue("$fecha_prestamo", FormatearFecha(prestamo.FechaPrestamo));
            insertLoan.Parameters.AddWithValue("$estado", prestamo.Estado.ToString());
            object? result = insertLoan.ExecuteScalar();
            if (result is null)
            {
                transaction.Rollback();
                return false;
            }

            prestamo.AsignarId(Convert.ToInt32(result));
            transaction.Commit();
            return true;
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            transaction.Rollback();
            return false;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public bool RegistrarDevolucion(int idPrestamo)
    {
        using SqliteConnection connection = database.GetConnection();
        using SqliteTransaction transaction = connection.BeginTransaction();
        try
        {
            int libroId;
            using (SqliteCommand findLoan = connection.CreateCommand())
            {
                findLoan.Transaction = transaction;
                findLoan.CommandText =
                    "SELECT libro_id FROM prestamos WHERE id = $id AND fecha_devolucion IS NULL;";
                findLoan.Parameters.AddWithValue("$id", idPrestamo);
                object? result = findLoan.ExecuteScalar();
                if (result is null)
                {
                    transaction.Rollback();
                    return false;
                }

                libroId = Convert.ToInt32(result);
            }

            using (SqliteCommand updateLoan = connection.CreateCommand())
            {
                updateLoan.Transaction = transaction;
                updateLoan.CommandText =
                    """
                    UPDATE prestamos
                    SET fecha_devolucion = $fecha_devolucion, estado = $estado
                    WHERE id = $id AND fecha_devolucion IS NULL;
                    """;
                updateLoan.Parameters.AddWithValue("$fecha_devolucion", FormatearFecha(DateTime.Now));
                updateLoan.Parameters.AddWithValue("$estado", EstadoPrestamo.Devuelto.ToString());
                updateLoan.Parameters.AddWithValue("$id", idPrestamo);
                if (updateLoan.ExecuteNonQuery() != 1)
                {
                    transaction.Rollback();
                    return false;
                }
            }

            using (SqliteCommand updateBook = connection.CreateCommand())
            {
                updateBook.Transaction = transaction;
                updateBook.CommandText = "UPDATE libros SET disponible = 1 WHERE id = $id;";
                updateBook.Parameters.AddWithValue("$id", libroId);
                if (updateBook.ExecuteNonQuery() != 1)
                {
                    transaction.Rollback();
                    return false;
                }
            }

            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public bool EliminarDevuelto(int idPrestamo)
    {
        using SqliteConnection connection = database.GetConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "DELETE FROM prestamos WHERE id = $id AND fecha_devolucion IS NOT NULL;";
        command.Parameters.AddWithValue("$id", idPrestamo);
        return command.ExecuteNonQuery() == 1;
    }

    public List<Prestamo> ObtenerTodos()
    {
        using SqliteConnection connection = database.GetConnection();
        ActualizarVencidos(connection);
        using SqliteCommand command = CrearConsultaPrestamos(connection);
        using SqliteDataReader reader = command.ExecuteReader();
        List<Prestamo> prestamos = new();
        while (reader.Read())
        {
            prestamos.Add(Mapear(reader));
        }

        return prestamos;
    }

    public Prestamo? BuscarPorId(int id)
    {
        using SqliteConnection connection = database.GetConnection();
        ActualizarVencidos(connection);
        using SqliteCommand command = CrearConsultaPrestamos(connection);
        command.CommandText += " WHERE p.id = $id;";
        command.Parameters.AddWithValue("$id", id);
        using SqliteDataReader reader = command.ExecuteReader();
        return reader.Read() ? Mapear(reader) : null;
    }

    public int ObtenerTotal()
    {
        return ObtenerConteo("SELECT COUNT(*) FROM prestamos;");
    }

    public int ObtenerActivos()
    {
        return ObtenerConteo("SELECT COUNT(*) FROM prestamos WHERE fecha_devolucion IS NULL;");
    }

    public int ObtenerVencidos()
    {
        using SqliteConnection connection = database.GetConnection();
        ActualizarVencidos(connection);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM prestamos WHERE estado = $estado;";
        command.Parameters.AddWithValue("$estado", EstadoPrestamo.Vencido.ToString());
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public int ObtenerDevueltos()
    {
        return ObtenerConteo("SELECT COUNT(*) FROM prestamos WHERE fecha_devolucion IS NOT NULL;");
    }

    private int ObtenerConteo(string sql)
    {
        using SqliteConnection connection = database.GetConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static void ActualizarVencidos(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE prestamos SET estado = $vencido
            WHERE estado = $pendiente AND fecha_devolucion IS NULL
                AND julianday(fecha_prestamo) <= julianday($fecha_corte);
            """;
        command.Parameters.AddWithValue("$vencido", EstadoPrestamo.Vencido.ToString());
        command.Parameters.AddWithValue("$pendiente", EstadoPrestamo.Pendiente.ToString());
        command.Parameters.AddWithValue("$fecha_corte",
            FormatearFecha(DateTime.Now.AddDays(-Prestamo.DuracionPredeterminadaDias)));
        command.ExecuteNonQuery();
    }

    private static SqliteCommand CrearConsultaPrestamos(SqliteConnection connection)
    {
        SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT p.id, p.fecha_prestamo, p.fecha_devolucion,
                   u.id, u.nombre, u.correo, u.activo,
                   l.id, l.isbn, l.titulo, l.autor, l.anio_publicacion, l.disponible
            FROM prestamos p
            INNER JOIN usuarios u ON u.id = p.usuario_id
            INNER JOIN libros l ON l.id = p.libro_id
            """;
        return command;
    }

    private static Prestamo Mapear(SqliteDataReader reader)
    {
        Usuario usuario = new()
        {
            Id = reader.GetInt32(3),
            Nombre = reader.GetString(4),
            Correo = reader.GetString(5),
            Activo = reader.GetInt32(6) == 1
        };
        Libro libro = new(
            reader.GetInt32(7),
            reader.GetString(8),
            reader.GetString(9),
            reader.GetString(10),
            reader.GetInt32(11),
            reader.GetInt32(12) == 1);
        DateTime? fechaDevolucion = reader.IsDBNull(2) ? null : ParsearFecha(reader.GetString(2));

        return new Prestamo(
            reader.GetInt32(0),
            usuario,
            libro.Titulo,
            ParsearFecha(reader.GetString(1)),
            fechaDevolucion,
            libro);
    }

    private static string FormatearFecha(DateTime fecha) =>
        fecha.ToString("O", CultureInfo.InvariantCulture);

    private static DateTime ParsearFecha(string fecha) =>
        DateTime.Parse(fecha, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
}
