using Proyecto_Bliblotecta.Models;

namespace Proyecto_Bliblotecta.Repositories;

public interface ILibroRepository
{
    bool Agregar(Libro libro);
    bool EliminarPorIsbn(string isbn);
    bool Actualizar(Libro libro);
    List<Libro> ObtenerTodos();
    Libro? BuscarPorIsbn(string isbn);
    int ObtenerTotal();
    int ObtenerDisponibles();
}
