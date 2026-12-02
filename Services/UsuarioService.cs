using Proyecto_Bliblotecta.Models;
using Proyecto_Bliblotecta.Data;
using Proyecto_Bliblotecta.Repositories;

namespace Proyecto_Bliblotecta.Services;

/// <summary>
/// Administra los usuarios registrados mediante el repositorio.
/// </summary>
public class UsuarioService
{
    private readonly IUsuarioRepository usuarios;

    public UsuarioService()
        : this(CrearRepositorioPredeterminado())
    {
    }

    public UsuarioService(IUsuarioRepository usuarios)
    {
        this.usuarios = usuarios ?? throw new ArgumentNullException(nameof(usuarios));
    }

    /// <summary>
    /// Agrega un usuario si no es nulo y no tiene un Id o correo duplicado.
    /// </summary>
    public bool AgregarUsuario(Usuario? usuario)
    {
        if (usuario is null)
        {
            return false;
        }

        if ((usuario.Id != 0 && usuarios.BuscarPorId(usuario.Id) is not null) ||
            (!string.IsNullOrWhiteSpace(usuario.Correo) &&
             usuarios.BuscarPorCorreo(usuario.Correo) is not null))
        {
            return false;
        }

        return usuarios.Agregar(usuario);
    }

    /// <summary>
    /// Elimina un usuario por Id o correo. No elimina usuarios con prestamos activos.
    /// </summary>
    public bool EliminarUsuario(string? documento, bool tienePrestamosActivos = false)
    {
        if (tienePrestamosActivos || string.IsNullOrWhiteSpace(documento))
        {
            return false;
        }

        Usuario? usuario = BuscarPorDocumento(documento);
        if (usuario is null)
        {
            return false;
        }

        return int.TryParse(documento.Trim(), out int id) && usuario.Id == id
            ? usuarios.EliminarPorId(id)
            : usuarios.EliminarPorCorreo(usuario.Correo);
    }

    /// <summary>
    /// Elimina un usuario por Id.
    /// </summary>
    public bool EliminarUsuario(int id, bool tienePrestamosActivos = false)
    {
        if (tienePrestamosActivos)
        {
            return false;
        }

        return usuarios.EliminarPorId(id);
    }

    /// <summary>
    /// Retorna una copia independiente de todos los usuarios registrados.
    /// </summary>
    public List<Usuario> ObtenerTodos()
    {
        return usuarios.ObtenerTodos();
    }

    /// <summary>
    /// Cambia el estado activo de un usuario identificado por Id o correo.
    /// </summary>
    public bool CambiarEstadoActivo(string? documento, bool activo)
    {
        Usuario? usuario = BuscarPorDocumento(documento);
        if (usuario is null)
        {
            return false;
        }

        usuario.Activo = activo;
        return usuarios.Actualizar(usuario);
    }

    /// <summary>
    /// Cambia el estado activo de un usuario identificado por Id.
    /// </summary>
    public bool CambiarEstadoActivo(int id, bool activo)
    {
        Usuario? usuario = usuarios.BuscarPorId(id);
        if (usuario is null)
        {
            return false;
        }

        usuario.Activo = activo;
        return usuarios.Actualizar(usuario);
    }

    /// <summary>
    /// Busca un usuario por coincidencia exacta de Id o correo.
    /// </summary>
    public Usuario? BuscarPorDocumento(string? documento)
    {
        if (string.IsNullOrWhiteSpace(documento))
        {
            return null;
        }

        string documentoLimpio = documento.Trim();

        if (int.TryParse(documentoLimpio, out int id))
        {
            Usuario? usuarioPorId = usuarios.BuscarPorId(id);
            if (usuarioPorId is not null)
            {
                return usuarioPorId;
            }
        }

        return usuarios.BuscarPorCorreo(documentoLimpio);
    }

    /// <summary>
    /// Busca usuarios cuyo nombre contenga el texto indicado.
    /// </summary>
    public List<Usuario> BuscarPorNombre(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return new List<Usuario>();
        }

        string nombreBuscado = nombre.Trim();
        return usuarios.ObtenerTodos()
            .Where(item => item.Nombre.Contains(nombreBuscado, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    /// <summary>
    /// Retorna una copia ordenada por nombre de forma alfabetica.
    /// </summary>
    public List<Usuario> OrdenarPorNombre()
    {
        return usuarios.ObtenerTodos()
            .OrderBy(item => item.Nombre, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Id)
            .ToList();
    }

    public int ObtenerTotalUsuarios()
    {
        return usuarios.ObtenerTotal();
    }

    public int ObtenerUsuariosActivos()
    {
        return usuarios.ObtenerActivos();
    }

    public int ObtenerUsuariosInactivos()
    {
        return ObtenerTotalUsuarios() - ObtenerUsuariosActivos();
    }

    /// <summary>
    /// Retorna las cantidades principales en formato legible.
    /// </summary>
    public string ObtenerResumenKPIs()
    {
        return $"Total: {ObtenerTotalUsuarios()} | Activos: {ObtenerUsuariosActivos()} | Inactivos: {ObtenerUsuariosInactivos()}";
    }

    private static IUsuarioRepository CrearRepositorioPredeterminado()
    {
        Database database = new();
        database.Initialize();
        return new UsuarioRepository(database);
    }
}
