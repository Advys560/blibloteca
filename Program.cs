using Proyecto_Bliblotecta.Models;
using Proyecto_Bliblotecta.Data;
using Proyecto_Bliblotecta.Repositories;
using Proyecto_Bliblotecta.Services;

internal static class Program
{
    private static void Main()
    {
        Database database = new();
        database.Initialize();
        LibroService libros = new(new LibroRepository(database));
        UsuarioService usuarios = new(new UsuarioRepository(database));
        PrestamoService prestamos = new(new PrestamoRepository(database), libros);
        CrearDatosIniciales(libros, usuarios, prestamos);

        while (true)
        {
            Console.WriteLine("\n=== SISTEMA DE BIBLIOTECA ===");
            Console.WriteLine("1. Listar libros");
            Console.WriteLine("2. Listar usuarios");
            Console.WriteLine("3. Listar préstamos");
            Console.WriteLine("4. Mostrar KPIs");
            Console.WriteLine("5. Buscar y ordenar");
            Console.WriteLine("6. Comparar Array y List");
            Console.WriteLine("7. Registrar libro");
            Console.WriteLine("8. Registrar usuario");
            Console.WriteLine("9. Salir");
            Console.Write("Seleccione una opción: ");

            switch (Console.ReadLine())
            {
                case "1":
                    MostrarLibros(libros);
                    break;
                case "2":
                    MostrarUsuarios(usuarios);
                    break;
                case "3":
                    MostrarPrestamos(prestamos);
                    break;
                case "4":
                    MostrarKpis(libros, usuarios, prestamos);
                    break;
                case "5":
                    MostrarBusquedasYOrdenamientos(libros, usuarios, prestamos);
                    break;
                case "6":
                    MostrarComparacionArrayYList(libros);
                    break;
                case "7":
                    RegistrarLibro(libros);
                    break;
                case "8":
                    RegistrarUsuario(usuarios);
                    break;
                case "9":
                    Console.WriteLine("Saliendo del programa...");
                    return;
                default:
                    Console.WriteLine("Opción inválida.");
                    break;
            }
        }
    }

    private static void RegistrarLibro(LibroService libros)
    {
        Console.Write("ISBN: ");
        string? isbn = Console.ReadLine()?.Trim();
        Console.Write("Título: ");
        string? titulo = Console.ReadLine()?.Trim();
        Console.Write("Autor: ");
        string? autor = Console.ReadLine()?.Trim();
        Console.Write("Año de publicación: ");
        string? anioTexto = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(isbn) ||
            string.IsNullOrWhiteSpace(titulo) ||
            string.IsNullOrWhiteSpace(autor) ||
            !int.TryParse(anioTexto, out int anio) ||
            anio <= 0)
        {
            Console.WriteLine("Datos inválidos. Revisa los campos y el año de publicación.");
            return;
        }

        Libro libro = new(isbn, titulo, autor, anio);
        if (!libros.AgregarLibro(libro))
        {
            Console.WriteLine("No se pudo registrar el libro. El ISBN puede estar duplicado.");
            return;
        }

        Console.WriteLine($"Libro registrado en SQLite con Id {libro.Id}.");
    }

    private static void RegistrarUsuario(UsuarioService usuarios)
    {
        Console.Write("Nombre: ");
        string? nombre = Console.ReadLine()?.Trim();
        Console.Write("Correo: ");
        string? correo = Console.ReadLine()?.Trim();

        if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(correo))
        {
            Console.WriteLine("El nombre y el correo son obligatorios.");
            return;
        }

        Usuario usuario = new()
        {
            Nombre = nombre,
            Correo = correo,
            Activo = true
        };
        if (!usuarios.AgregarUsuario(usuario))
        {
            Console.WriteLine("No se pudo registrar el usuario. El correo puede estar duplicado.");
            return;
        }

        Console.WriteLine($"Usuario registrado en SQLite con Id {usuario.Id}.");
    }

    private static void CrearDatosIniciales(
        LibroService libros,
        UsuarioService usuarios,
        PrestamoService prestamos)
    {
        libros.AgregarLibro(new Libro(1, "LOCAL-1", "El principio de la eternidad", "Desconocido", 2020));
        libros.AgregarLibro(new Libro(2, "LOCAL-2", "Cien años de soledad", "Gabriel García Márquez", 1967));
        libros.AgregarLibro(new Libro(3, "LOCAL-3", "La ciudad y los perros", "Mario Vargas Llosa", 1963));

        usuarios.AgregarUsuario(new Usuario { Id = 1, Nombre = "Juan Pérez", Correo = "juan@email.com", Activo = true });
        usuarios.AgregarUsuario(new Usuario { Id = 2, Nombre = "María Gómez", Correo = "maria@email.com", Activo = true });
        usuarios.AgregarUsuario(new Usuario { Id = 3, Nombre = "Carlos López", Correo = "carlos@email.com", Activo = true });

        prestamos.AgregarPrestamo(new Prestamo(1, usuarios.ObtenerTodos()[0], libros.ObtenerTodos()[0]));
    }

    private static void MostrarLibros(LibroService libros)
    {
        Console.WriteLine("\n--- Libros registrados ---");
        foreach (Libro libro in libros.ObtenerTodos())
        {
            Console.WriteLine($"{libro.Id}. {libro.Titulo} | {libro.Autor} | " +
                              $"{libro.Isbn} | {(libro.Disponible ? "Disponible" : "Prestado")}");
        }
    }

    private static void MostrarUsuarios(UsuarioService usuarios)
    {
        Console.WriteLine("\n--- Usuarios registrados ---");
        foreach (Usuario usuario in usuarios.ObtenerTodos())
        {
            Console.WriteLine(usuario.DetalleCompleto());
        }
    }

    private static void MostrarPrestamos(PrestamoService prestamos)
    {
        Console.WriteLine("\n--- Préstamos registrados ---");
        foreach (Prestamo prestamo in prestamos.ObtenerTodos())
        {
            Console.WriteLine(prestamo.ObtenerDetalle());
        }
    }

    private static void MostrarKpis(
        LibroService libros,
        UsuarioService usuarios,
        PrestamoService prestamos)
    {
        Console.WriteLine("\n--- KPIs ---");
        Console.WriteLine($"Libros: {libros.ObtenerResumenKPIs()}");
        Console.WriteLine($"Usuarios: {usuarios.ObtenerResumenKPIs()}");
        Console.WriteLine($"Préstamos: {prestamos.ObtenerResumenKPIs()}");
    }

    private static void MostrarBusquedasYOrdenamientos(
        LibroService libros,
        UsuarioService usuarios,
        PrestamoService prestamos)
    {
        Console.WriteLine("\n--- Libros por título ---");
        foreach (Libro libro in libros.OrdenarPorTitulo())
        {
            Console.WriteLine($"- {libro.Titulo}");
        }

        Console.WriteLine("\n--- Usuarios por nombre ---");
        foreach (Usuario usuario in usuarios.OrdenarPorNombre())
        {
            Console.WriteLine($"- {usuario.Nombre}");
        }

        Console.WriteLine("\n--- Préstamos por fecha límite ---");
        foreach (Prestamo prestamo in prestamos.OrdenarPorFechaLimite())
        {
            Console.WriteLine($"- {prestamo.ObtenerDetalle()}");
        }

        Console.Write("Buscar libro por parte del título: ");
        string? termino = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(termino))
        {
            foreach (Libro libro in libros.BuscarPorTitulo(termino))
            {
                Console.WriteLine($"Resultado: {libro.Titulo}");
            }
        }
    }

    private static void MostrarComparacionArrayYList(LibroService libros)
    {
        List<Libro> lista = libros.ObtenerTodos();
        Libro[] arreglo = lista.ToArray();

        int disponiblesEnArray = arreglo.Count(libro => libro.Disponible);
        int disponiblesEnList = lista.Count(libro => libro.Disponible);

        Console.WriteLine("\n--- Array vs List<Libro> ---");
        Console.WriteLine($"Array: tamaño fijo ({arreglo.Length}), disponibles: {disponiblesEnArray}");
        Console.WriteLine($"List: tamaño dinámico ({lista.Count}), disponibles: {disponiblesEnList}");
        Console.WriteLine("Ambos realizan el conteo con LINQ, pero la List permite agregar y eliminar elementos directamente.");
    }
}
