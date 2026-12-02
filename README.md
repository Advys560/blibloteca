# SistemaBibliotecaEV08

Aplicación de consola para administrar una biblioteca, desarrollada en C# con .NET 10.

## Descripción

Este proyecto simula una biblioteca digital donde el usuario puede:

- consultar y registrar libros,
- registrar y listar usuarios,
- registrar y listar préstamos,
- consultar búsquedas y reportes,
- visualizar KPIs,
- comparar `Array` con `List`.

## Funcionalidades implementadas

- **Menú principal interactivo:** navegación por secciones con validación de opciones.
- **Libros:** registro, consulta del catálogo y listado de estados.
- **Usuarios:** registro, listado y búsqueda de usuarios.
- **Préstamos:** registro, consulta y devolución de libros.
- **Búsqueda y ordenamiento:** libros, usuarios y préstamos.
- **KPIs:** totales, disponibles, prestados, activos, vencidos y devueltos.
- **Comparación:** `Libro[]` frente a `List<Libro>`.

## Implementación de POO

La aplicación sigue un enfoque de programación orientada a objetos (POO), separando las entidades de la lógica de negocio:

- `Program`: inicia los servicios y controla el menú de consola.
- `LibroService`, `UsuarioService` y `PrestamoService`: aplican las reglas de negocio en `Services/` y delegan la persistencia a los repositorios.
- `Libro`, `Usuario`, `Prestamo` y `EstadoPrestamo`: definen los datos y comportamiento propio de las entidades en `Models/`.
- `Database` y los repositorios: crean y consultan la base SQLite.

La estructura principal del proyecto es:

```text
SistemaBibliotecaEV08/
├── Models/
│   ├── EstadoPrestamo.cs
│   ├── Libro.cs
│   ├── Prestamo.cs
│   └── Usuario.cs
├── Services/
│   ├── LibroService.cs
│   ├── PrestamoService.cs
│   └── UsuarioService.cs
├── Data/
│   └── Database.cs
├── Repositories/
│   ├── ILibroRepository.cs
│   ├── IPrestamoRepository.cs
│   ├── IUsuarioRepository.cs
│   ├── LibroRepository.cs
│   ├── PrestamoRepository.cs
│   └── UsuarioRepository.cs
├── Program.cs
└── Proyecto-Bliblotecta.csproj
```

`Program.cs` inicializa SQLite, construye una sola instancia de cada servicio y prepara datos de ejemplo. Desde el menú se pueden registrar libros y usuarios; SQLite asigna sus identificadores y conserva los registros entre ejecuciones. La base `biblioteca.db` se guarda en la carpeta `LocalApplicationData` del usuario; los préstamos y devoluciones se registran mediante transacciones. Las claves foráneas preservan la integridad y bloquean la eliminación de libros o usuarios con historial de préstamos.

## Requisitos

- .NET 10 SDK

## Compilar y ejecutar

Desde la carpeta del proyecto:

```bash
dotnet build
dotnet run
```

El punto de entrada principal está en [`Program.cs`](./Program.cs).
