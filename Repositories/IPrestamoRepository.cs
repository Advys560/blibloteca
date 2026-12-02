using Proyecto_Bliblotecta.Models;

namespace Proyecto_Bliblotecta.Repositories;

public interface IPrestamoRepository
{
    bool Registrar(Prestamo prestamo);
    bool RegistrarDevolucion(int idPrestamo);
    bool EliminarDevuelto(int idPrestamo);
    List<Prestamo> ObtenerTodos();
    Prestamo? BuscarPorId(int id);
    int ObtenerTotal();
    int ObtenerActivos();
    int ObtenerVencidos();
    int ObtenerDevueltos();
}
