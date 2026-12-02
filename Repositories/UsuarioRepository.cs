using Microsoft.Data.Sqlite;
using Proyecto_Bliblotecta.Data;
using Proyecto_Bliblotecta.Models;

namespace Proyecto_Bliblotecta.Repositories;

public sealed class UsuarioRepository : IUsuarioRepository
{
    private readonly Database database;

    public UsuarioRepository(Database database)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
    }

    public bool Agregar(Usuario usuario)
    {
        ArgumentNullException.ThrowIfNull(usuario);
        try
        {
            using SqliteConnection connection = database.GetConnection();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = usuario.Id == 0
                ? """
                  INSERT INTO usuarios (nombre, correo, activo)
                  VALUES ($nombre, $correo, $activo)
                  RETURNING id;
                  """
                : """
                  INSERT INTO usuarios (id, nombre, correo, activo)
                  VALUES ($id, $nombre, $correo, $activo)
                  RETURNING id;
                  """;
            if (usuario.Id != 0)
            {
                command.Parameters.AddWithValue("$id", usuario.Id);
            }

            command.Parameters.AddWithValue("$nombre", usuario.Nombre);
            command.Parameters.AddWithValue("$correo", usuario.Correo.Trim());
            command.Parameters.AddWithValue("$activo", usuario.Activo ? 1 : 0);
            object? result = command.ExecuteScalar();
            if (result is null)
            {
                return false;
            }

            usuario.Id = Convert.ToInt32(result);
            return true;
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            return false;
        }
    }

    public bool EliminarPorId(int id)
    {
        using SqliteConnection connection = database.GetConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "DELETE FROM usuarios WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        try
        {
            return command.ExecuteNonQuery() == 1;
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            return false;
        }
    }

    public bool EliminarPorCorreo(string correo)
    {
        using SqliteConnection connection = database.GetConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "DELETE FROM usuarios WHERE correo = $correo;";
        command.Parameters.AddWithValue("$correo", correo.Trim());
        try
        {
            return command.ExecuteNonQuery() == 1;
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            return false;
        }
    }

    public bool Actualizar(Usuario usuario)
    {
        ArgumentNullException.ThrowIfNull(usuario);
        using SqliteConnection connection = database.GetConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE usuarios SET nombre = $nombre, correo = $correo, activo = $activo
            WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$id", usuario.Id);
        command.Parameters.AddWithValue("$nombre", usuario.Nombre);
        command.Parameters.AddWithValue("$correo", usuario.Correo.Trim());
        command.Parameters.AddWithValue("$activo", usuario.Activo ? 1 : 0);
        try
        {
            return command.ExecuteNonQuery() == 1;
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            return false;
        }
    }

    public List<Usuario> ObtenerTodos()
    {
        using SqliteConnection connection = database.GetConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT id, nombre, correo, activo FROM usuarios ORDER BY id;";
        using SqliteDataReader reader = command.ExecuteReader();
        List<Usuario> usuarios = new();
        while (reader.Read())
        {
            usuarios.Add(Mapear(reader));
        }

        return usuarios;
    }

    public Usuario? BuscarPorId(int id)
    {
        using SqliteConnection connection = database.GetConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT id, nombre, correo, activo FROM usuarios WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        using SqliteDataReader reader = command.ExecuteReader();
        return reader.Read() ? Mapear(reader) : null;
    }

    public Usuario? BuscarPorCorreo(string correo)
    {
        using SqliteConnection connection = database.GetConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT id, nombre, correo, activo FROM usuarios WHERE correo = $correo;";
        command.Parameters.AddWithValue("$correo", correo.Trim());
        using SqliteDataReader reader = command.ExecuteReader();
        return reader.Read() ? Mapear(reader) : null;
    }

    public int ObtenerTotal() => ObtenerConteo("SELECT COUNT(*) FROM usuarios;");

    public int ObtenerActivos() => ObtenerConteo("SELECT COUNT(*) FROM usuarios WHERE activo = 1;");

    private int ObtenerConteo(string sql)
    {
        using SqliteConnection connection = database.GetConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static Usuario Mapear(SqliteDataReader reader)
    {
        return new Usuario
        {
            Id = reader.GetInt32(0),
            Nombre = reader.GetString(1),
            Correo = reader.GetString(2),
            Activo = reader.GetInt32(3) == 1
        };
    }
}
