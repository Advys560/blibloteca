using Proyecto_Bliblotecta.Models;
using Proyecto_Bliblotecta.Data;
using Proyecto_Bliblotecta.Repositories;

namespace Proyecto_Bliblotecta.Services;

/// <summary>
/// Administra préstamos y disponibilidad de libros.
/// </summary>
public class PrestamoService
{
    public const int PlazoPrestamoDias = Prestamo.DuracionPredeterminadaDias;

    private readonly IPrestamoRepository prestamos;
    private readonly LibroService? libroService;

    public PrestamoService(LibroService? libroService = null)
        : this(CrearRepositorioPredeterminado(), libroService)
    {
    }

    public PrestamoService(IPrestamoRepository prestamos, LibroService? libroService = null)
    {
        this.prestamos = prestamos ?? throw new ArgumentNullException(nameof(prestamos));
        this.libroService = libroService;
    }

    /// <summary>
    /// Registra un préstamo solo si el usuario está activo y el libro disponible.
    /// </summary>
    public bool AgregarPrestamo(Prestamo? prestamo)
    {
        if (prestamo is null ||
            prestamo.EstaDevuelto ||
            (prestamo.Id != 0 && prestamos.BuscarPorId(prestamo.Id) is not null) ||
            prestamo.Usuario is null ||
            !prestamo.Usuario.Activo)
        {
            return false;
        }

        Libro? libro = ObtenerLibro(prestamo, requiereDisponible: true);
        if (libro is null || !libro.Disponible)
        {
            return false;
        }

        prestamo.AsociarLibro(libro);
        if (!prestamos.Registrar(prestamo))
        {
            return false;
        }

        libro.Disponible = false;
        return true;
    }

    /// <summary>
    /// Registra la devolución de un préstamo activo y libera su libro.
    /// </summary>
    public bool RegistrarDevolucion(int idPrestamo)
    {
        Prestamo? prestamo = BuscarPorId(idPrestamo);
        if (prestamo is null || prestamo.EstaDevuelto)
        {
            return false;
        }

        Libro? libro = ObtenerLibro(prestamo);
        if (libro is null || !prestamos.RegistrarDevolucion(idPrestamo))
        {
            return false;
        }

        prestamo.RegistrarDevolucion();
        libro.Disponible = true;
        return true;
    }

    /// <summary>
    /// Elimina únicamente préstamos que ya fueron devueltos.
    /// </summary>
    public bool EliminarPrestamo(int idPrestamo)
    {
        Prestamo? prestamo = BuscarPorId(idPrestamo);
        return prestamo is not null &&
            prestamo.EstaDevuelto &&
            prestamos.EliminarDevuelto(idPrestamo);
    }

    /// <summary>
    /// Retorna una copia independiente de los préstamos registrados.
    /// </summary>
    public List<Prestamo> ObtenerTodos()
    {
        return prestamos.ObtenerTodos();
    }

    public Prestamo? BuscarPorId(int id)
    {
        return prestamos.BuscarPorId(id);
    }

    public List<Prestamo> BuscarPorEstado(EstadoPrestamo estado)
    {
        return prestamos.ObtenerTodos()
            .Where(item => item.Estado == estado)
            .ToList();
    }

    /// <summary>
    /// Ordena los préstamos por fecha límite, del vencimiento más próximo al más lejano.
    /// </summary>
    public List<Prestamo> OrdenarPorFechaLimite()
    {
        return prestamos.ObtenerTodos()
            .OrderBy(item => item.FechaLimite)
            .ThenBy(item => item.Id)
            .ToList();
    }

    public int ObtenerTotalPrestamos()
    {
        return prestamos.ObtenerTotal();
    }

    public int ObtenerPrestamosActivos()
    {
        return prestamos.ObtenerActivos();
    }

    public int ObtenerPrestamosVencidos()
    {
        return prestamos.ObtenerVencidos();
    }

    public int ObtenerPrestamosDevueltos()
    {
        return prestamos.ObtenerDevueltos();
    }

    public double ObtenerPromedioDiasPrestamo()
    {
        List<Prestamo> todos = prestamos.ObtenerTodos();
        return todos.Count == 0
            ? 0
            : todos.Average(item => item.DiasTranscurridos());
    }

    /// <summary>
    /// Retorna los indicadores principales de préstamos en formato legible.
    /// </summary>
    public string ObtenerResumenKPIs()
    {
        return $"Total: {ObtenerTotalPrestamos()} | Activos: {ObtenerPrestamosActivos()} | " +
               $"Vencidos: {ObtenerPrestamosVencidos()} | Devueltos: {ObtenerPrestamosDevueltos()} | " +
               $"Promedio de días: {ObtenerPromedioDiasPrestamo():F1}";
    }

    private Libro? ObtenerLibro(Prestamo prestamo, bool requiereDisponible = false)
    {
        if (prestamo.LibroAsociado is not null)
        {
            return prestamo.LibroAsociado;
        }

        if (libroService is null)
        {
            return null;
        }

        List<Libro> libros = libroService.ObtenerTodos();
        IEnumerable<Libro> porIsbn = libros.Where(item =>
            string.Equals(item.Isbn.Trim(), prestamo.Libro.Trim(), StringComparison.OrdinalIgnoreCase));
        IEnumerable<Libro> porTitulo = libros.Where(item =>
            string.Equals(item.Titulo.Trim(), prestamo.Libro.Trim(), StringComparison.OrdinalIgnoreCase));

        Libro? libro = (requiereDisponible ? porIsbn.Where(item => item.Disponible) : porIsbn).FirstOrDefault();
        libro ??= (requiereDisponible ? porTitulo.Where(item => item.Disponible) : porTitulo).FirstOrDefault();

        if (libro is not null)
        {
            prestamo.AsociarLibro(libro);
        }

        return libro;
    }

    private static IPrestamoRepository CrearRepositorioPredeterminado()
    {
        Database database = new();
        database.Initialize();
        return new PrestamoRepository(database);
    }
}
