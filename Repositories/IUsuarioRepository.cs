using Proyecto_Bliblotecta.Models;

namespace Proyecto_Bliblotecta.Repositories;

public interface IUsuarioRepository
{
    bool Agregar(Usuario usuario);
    bool EliminarPorId(int id);
    bool EliminarPorCorreo(string correo);
    bool Actualizar(Usuario usuario);
    List<Usuario> ObtenerTodos();
    Usuario? BuscarPorId(int id);
    Usuario? BuscarPorCorreo(string correo);
    int ObtenerTotal();
    int ObtenerActivos();
}
