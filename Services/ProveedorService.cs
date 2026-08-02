using ControlAlbaranes.Data;
using ControlAlbaranes.Models;
using Spectre.Console;

namespace ControlAlbaranes.Services;

public class ProveedorService
{
    public void MostrarMenu()
    {
        bool volver = false;
        while (!volver)
        {
            Console.Clear();
            AnsiConsole.MarkupLine("[bold cyan]=== GESTIÓN DE PROVEEDORES ===[/]\n");

            var opcion = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("Selecciona una opción:")
                    .AddChoices(new[] {
                        "Ver lista de proveedores",
                        "Dar de alta nuevo proveedor",
                        "Volver al menú principal"
                    }));

            switch (opcion)
            {
                case "Ver lista de proveedores":
                    ListarProveedores();
                    AnsiConsole.MarkupLine("\nPresiona [yellow]ENTER[/] para continuar...");
                    Console.ReadLine();
                    break;

                case "Dar de alta nuevo proveedor":
                    CrearProveedor();
                    break;

                case "Volver al menú principal":
                    volver = true;
                    break;
            }
        }
    }

    public void ListarProveedores()
    {
        using var db = new AppDbContext();
        var proveedores = db.Proveedores.OrderBy(p => p.Nombre).ToList();

        if (!proveedores.Any())
        {
            AnsiConsole.MarkupLine("[yellow]No hay proveedores registrados todavía.[/]");
            return;
        }

        var table = new Table();
        table.Border(TableBorder.Rounded);
        table.AddColumn("[bold yellow]ID[/]");
        table.AddColumn("[bold yellow]Nombre[/]");
        table.AddColumn("[bold yellow]Margen Acordado (%)[/]");

        foreach (var p in proveedores)
        {
            table.AddRow(
                p.Id.ToString(),
                p.Nombre,
                $"{p.MargenAcordado:N2}%"
            );
        }

        AnsiConsole.Write(table);
    }

    public void CrearProveedor()
    {
        Console.Clear();
        AnsiConsole.MarkupLine("[bold green]Alta de Nuevo Proveedor[/]\n");

        var nombre = AnsiConsole.Ask<string>("Nombre del proveedor:");
        
        var margen = AnsiConsole.Prompt(
            new TextPrompt<decimal>("Porcentaje de margen acordado (ej. 20.5):")
                .ValidationErrorMessage("[red]Por favor, introduce un número válido[/]")
                .Validate(m => m >= 0 
                    ? ValidationResult.Success() 
                    : ValidationResult.Error("[red]El margen no puede ser negativo[/]"))
        );

        using var db = new AppDbContext();
        var nuevo = new Proveedor
        {
            Nombre = nombre,
            MargenAcordado = margen
        };

        db.Proveedores.Add(nuevo);
        db.SaveChanges();

        AnsiConsole.MarkupLine($"\n[bold green]✓ Proveedor '{nombre}' guardado correctamente con ID {nuevo.Id}.[/]");
        Thread.Sleep(1500);
    }
    // Metdod aux para seleccionar el proveedor,con prov 1 por defecto
    public Proveedor? SeleccionarProveedor()
    {
        using var db = new AppDbContext();
        var proveedores = db.Proveedores.ToList();

        if (!proveedores.Any())
        {
            AnsiConsole.MarkupLine("[red]No hay proveedores cargados. Debes dar de alta uno primero.[/]");
            return null;
        }

    // Ordenamos: primero el de ID = 1 (si existe), y el resto alfabéticamente por Nombre
        var proveedoresOrdenados = proveedores
            .OrderByDescending(p => p.Id == 1) // Los `true` (Id 1) quedan arriba
            .ThenBy(p => p.Nombre)
            .ToList();

        return AnsiConsole.Prompt(
            new SelectionPrompt<Proveedor>()
                .Title("Selecciona el proveedor:")
                .UseConverter(p => p.Id == 1 
                    ? $"[green]★ {p.Nombre} (ID: {p.Id} | Margen: {p.MargenAcordado}% - POR DEFECTO)[/]" 
                    : $"{p.Nombre} (ID: {p.Id} | Margen: {p.MargenAcordado}%)")
                .AddChoices(proveedoresOrdenados)
        );
    }
                                    
}