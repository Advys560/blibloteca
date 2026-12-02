using Proyecto_Bliblotecta.Models;
using Proyecto_Bliblotecta.Data;
using Proyecto_Bliblotecta.Repositories;

namespace Proyecto_Bliblotecta.Services;

/// <summary>
/// Administra los libros registrados mediante el repositorio.
/// </summary>
public class LibroService
{
    private readonly ILibroRepository libros;

    public LibroService()
        : this(CrearRepositorioPredeterminado())
    {
    }

    public LibroService(ILibroRepository libros)
    {
        this.libros = libros ?? throw new ArgumentNullException(nameof(libros));
    }

    /// <summary>
    /// Agrega un libro si es valido y no tiene un Id o ISBN duplicado.
    /// </summary>
    public bool AgregarLibro(Libro? libro)
    {
        if (libro is null)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(libro.Isbn))
        {
            return false;
        }

        if ((libro.Id != 0 && libros.ObtenerTodos().Any(item => item.Id == libro.Id)) ||
            libros.BuscarPorIsbn(libro.Isbn) is not null)
        {
            return false;
        }

        return libros.Agregar(libro);
    }

    /// <summary>
    /// Elimina un libro disponible por su ISBN.
    /// </summary>
    public bool EliminarLibro(string? isbn)
    {
        if (string.IsNullOrWhiteSpace(isbn))
        {
            return false;
        }

        Libro? libro = BuscarPorIsbn(isbn);
        if (libro is null || !libro.Disponible)
        {
            return false;
        }

        return libros.EliminarPorIsbn(isbn);
    }

    /// <summary>
    /// Retorna una copia independiente de todos los libros registrados.
    /// </summary>
    public List<Libro> ObtenerTodos()
    {
        return libros.ObtenerTodos();
    }

    /// <summary>
    /// Busca un libro por coincidencia exacta e insensible a mayusculas.
    /// </summary>
    public Libro? BuscarPorIsbn(string? isbn)
    {
        if (string.IsNullOrWhiteSpace(isbn))
        {
            return null;
        }

        return libros.BuscarPorIsbn(isbn);
    }

    /// <summary>
    /// Busca libros cuyo titulo contenga el texto indicado.
    /// </summary>
    public List<Libro> BuscarPorTitulo(string? titulo)
    {
        if (string.IsNullOrWhiteSpace(titulo))
        {
            return new List<Libro>();
        }

        return libros.ObtenerTodos()
            .Where(item => item.Titulo.Contains(titulo.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    /// <summary>
    /// Busca libros cuyo autor contenga el texto indicado.
    /// </summary>
    public List<Libro> BuscarPorAutor(string? autor)
    {
        if (string.IsNullOrWhiteSpace(autor))
        {
            return new List<Libro>();
        }

        return libros.ObtenerTodos()
            .Where(item => item.Autor.Contains(autor.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    /// <summary>
    /// Retorna una copia ordenada por titulo de forma alfabetica.
    /// </summary>
    public List<Libro> OrdenarPorTitulo()
    {
        return libros.ObtenerTodos()
            .OrderBy(item => item.Titulo, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Id)
            .ToList();
    }

    /// <summary>
    /// Retorna una copia ordenada por ano de publicacion ascendente.
    /// </summary>
    public List<Libro> OrdenarPorAnio()
    {
        return libros.ObtenerTodos()
            .OrderBy(item => item.AnioPublicacion)
            .ThenBy(item => item.Titulo, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public int ObtenerTotalLibros()
    {
        return libros.ObtenerTotal();
    }

    public int ObtenerLibrosDisponibles()
    {
        return libros.ObtenerDisponibles();
    }

    public int ObtenerLibrosPrestados()
    {
        return ObtenerTotalLibros() - ObtenerLibrosDisponibles();
    }

    /// <summary>
    /// Retorna las cantidades principales en formato legible.
    /// </summary>
    public string ObtenerResumenKPIs()
    {
        return $"Total: {ObtenerTotalLibros()} | Disponibles: {ObtenerLibrosDisponibles()} | Prestados: {ObtenerLibrosPrestados()}";
    }

    private static ILibroRepository CrearRepositorioPredeterminado()
    {
        Database database = new();
        database.Initialize();
        return new LibroRepository(database);
    }
}
