using System.Text;
using ControlAlbaranes.Data;
using ControlAlbaranes.Services;
using Spectre.Console;

Console.OutputEncoding = Encoding.UTF8;

using (var db = new AppDbContext())
{
    db.Database.EnsureCreated();
}

var proveedorService = new ProveedorService();
var albaranService = new AlbaranService();
var reporteService = new ReporteService();

bool salir = false;
while (!salir)
{
    Console.Clear();
    
    AnsiConsole.Write(
        new FigletText("Control Albaranes")
            .Color(Color.Green));

    var opcion = AnsiConsole.Prompt(
        new SelectionPrompt<OpcionesMenu>()
            .Title("[yellow]¿Qué deseas hacer?[/]")
            .PageSize(10)
            .UseConverter(o => o switch
            {
                OpcionesMenu.GestionarProveedores => "1. Gestionar Proveedores",
                OpcionesMenu.NuevoAlbaran => "2. Nuevo Albarán",
                OpcionesMenu.GestionarUltimos10 => "3. Editar/Borrar Últimos Albaranes",
                OpcionesMenu.Reportes => "4. Reportes y Márgenes",
                OpcionesMenu.Salir => "5. Salir",
                _ => o.ToString()
            })
            .AddChoices(Enum.GetValues<OpcionesMenu>()));

    switch (opcion)
    {
        case OpcionesMenu.GestionarProveedores:
            proveedorService.MostrarMenu();
            break;
        case OpcionesMenu.NuevoAlbaran:
            albaranService.CrearAlbaran();
            break;
        case OpcionesMenu.GestionarUltimos10:
            albaranService.GestionarUltimos10();
            break;
        case OpcionesMenu.Reportes:
            reporteService.MostrarMenuReportes();
            break;
        case OpcionesMenu.Salir:
            salir = true;
            break;
    }
}

AnsiConsole.MarkupLine("[bold green]¡Hasta pronto![/]");

// Enum para evitar errores de coincidencias en cadenas de texto
enum OpcionesMenu
{
    GestionarProveedores,
    NuevoAlbaran,
    GestionarUltimos10,
    Reportes,
    Salir
}