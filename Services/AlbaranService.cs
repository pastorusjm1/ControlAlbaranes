using ControlAlbaranes.Data;
using ControlAlbaranes.Models;
using Microsoft.EntityFrameworkCore;
using Spectre.Console;
using System.Globalization;

namespace ControlAlbaranes.Services;

public class AlbaranService
{
    private readonly ProveedorService _proveedorService = new();

    // 1. Alta de un nuevo albarán
    public void CrearAlbaran()
    {
        Console.Clear();
        AnsiConsole.MarkupLine("[bold green]=== NUEVO ALBARÁN ===[/]\n");

        var proveedor = _proveedorService.SeleccionarProveedor();
        if (proveedor == null) return;

        var fecha = AnsiConsole.Ask<DateTime>("Fecha del albarán (AAAA-MM-DD):", DateTime.Now.Date);

        

        var precioCompra = AnsiConsole.Prompt(
            new TextPrompt<decimal>("Precio de Compra (€):")
                .Validate(p => p >= 0 ? ValidationResult.Success() : ValidationResult.Error("[red]El precio debe ser mayor o igual a 0[/]"))
        );

        var precioVenta = AnsiConsole.Prompt(
            new TextPrompt<decimal>("Precio de Venta / PVP (€):")
                .Validate(p => p >= 0 ? ValidationResult.Success() : ValidationResult.Error("[red]El precio debe ser mayor o igual a 0[/]"))
        );

        using var db = new AppDbContext();
        var albaran = new Albaran
        {
            Fecha = fecha,
            ProveedorId = proveedor.Id,
            PrecioCompra = precioCompra,
            PrecioVenta = precioVenta
        };

        db.Albaranes.Add(albaran);
        db.SaveChanges();

        AnsiConsole.MarkupLine($"\n[bold green]✓ Albarán guardado correctamente con ID {albaran.Id}.[/]");
        Thread.Sleep(1500);
    }

    // 2. Menú para ver los últimos 10 albaranes, editar o borrar
    public void GestionarUltimos10()
    {
        bool volver = false;
        while (!volver)
        {
            Console.Clear();
            AnsiConsole.MarkupLine("[bold cyan]=== ÚLTIMOS 10 ALBARANES ===[/]\n");

            using var db = new AppDbContext();
            var ultimos10 = db.Albaranes
                .Include(a => a.Proveedor)
                .OrderByDescending(a => a.Id)
                .Take(10)
                .ToList();

            if (!ultimos10.Any())
            {
                AnsiConsole.MarkupLine("[yellow]No hay albaranes registrados todavía.[/]");
                AnsiConsole.MarkupLine("\nPresiona [yellow]ENTER[/] para volver...");
                Console.ReadLine();
                return;
            }

            MostrarTablaAlbaranes(ultimos10);

            var opcion = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("\n¿Qué deseas hacer?")
                    .AddChoices(new[] {
                        "Editar un albarán",
                        "Borrar un albarán",
                        "Volver al menú principal"
                    }));

            switch (opcion)
            {
                case "Editar un albarán":
                    EditarAlbaran(ultimos10);
                    break;
                case "Borrar un albarán":
                    BorrarAlbaran(ultimos10);
                    break;
                case "Volver al menú principal":
                    volver = true;
                    break;
            }
        }
    }

    private void MostrarTablaAlbaranes(List<Albaran> albaranes)
    {
        var table = new Table();
        table.Border(TableBorder.Rounded);
        table.AddColumn("[bold yellow]ID[/]");
        table.AddColumn("[bold yellow]Fecha[/]");
        table.AddColumn("[bold yellow]Proveedor[/]");
        table.AddColumn("[bold yellow]P. Compra[/]");
        table.AddColumn("[bold yellow]PVP[/]");
        table.AddColumn("[bold yellow]Beneficio[/]");
        table.AddColumn("[bold yellow]Margen %[/]");

        foreach (var a in albaranes)
        {
            string colorMargen = a.MargenRealPorcentaje < 0 ? "red" : "green";
            table.AddRow(
                a.Id.ToString(),
                a.Fecha.ToString("yyyy-MM-dd"),
                a.Proveedor?.Nombre ?? "N/A",
                $"{a.PrecioCompra:C2}",
                $"{a.PrecioVenta:C2}",
                $"{a.Beneficio:C2}",
                $"[{colorMargen}]{a.MargenRealPorcentaje:F2}%[/]"
            );
        }

        AnsiConsole.Write(table);
    }

    private void EditarAlbaran(List<Albaran> listaReciente)
    {
        var seleccionado = AnsiConsole.Prompt(
            new SelectionPrompt<Albaran>()
                .Title("Selecciona el albarán a [yellow]EDITAR[/]:")
                .UseConverter(a => $"ID: {a.Id} | Fecha: {a.Fecha:yyyy-MM-dd} | {a.Proveedor?.Nombre} | PVP: {a.PrecioVenta:C2}")
                .AddChoices(listaReciente)
        );

        AnsiConsole.MarkupLine($"\n[bold yellow]Editando Albarán ID {seleccionado.Id}[/]");

        var nuevaFecha = AnsiConsole.Ask<DateTime>($"Fecha [{seleccionado.Fecha:yyyy-MM-dd}]:", seleccionado.Fecha);
        
        var nuevoPrecioCompra = AnsiConsole.Ask<decimal>($"Precio Compra [{seleccionado.PrecioCompra:C2}]:", seleccionado.PrecioCompra);

        var nuevoPrecioVenta = AnsiConsole.Ask<decimal>($"PVP [{seleccionado.PrecioVenta:C2}]:", seleccionado.PrecioVenta);

        bool cambiarProveedor = AnsiConsole.Confirm("¿Deseas cambiar el proveedor asignado?", false);
        int nuevoProveedorId = seleccionado.ProveedorId;

        if (cambiarProveedor)
        {
            var prov = _proveedorService.SeleccionarProveedor();
            if (prov != null) nuevoProveedorId = prov.Id;
        }

        using var db = new AppDbContext();
        var dbAlbaran = db.Albaranes.Find(seleccionado.Id);
        if (dbAlbaran != null)
        {
            dbAlbaran.Fecha = nuevaFecha;
            dbAlbaran.PrecioCompra = nuevoPrecioCompra;
            dbAlbaran.PrecioVenta = nuevoPrecioVenta;
            dbAlbaran.ProveedorId = nuevoProveedorId;

            db.SaveChanges();
            AnsiConsole.MarkupLine("\n[bold green]✓ Albarán actualizado con éxito.[/]");
            Thread.Sleep(1500);
        }
    }

    private void BorrarAlbaran(List<Albaran> listaReciente)
    {
        var seleccionado = AnsiConsole.Prompt(
            new SelectionPrompt<Albaran>()
                .Title("Selecciona el albarán a [red]BORRAR[/]:")
                .UseConverter(a => $"ID: {a.Id} | Fecha: {a.Fecha:yyyy-MM-dd} | {a.Proveedor?.Nombre} | PVP: {a.PrecioVenta:C2}")
                .AddChoices(listaReciente)
        );

        bool confirmar = AnsiConsole.Confirm($"[bold red]¿Estás seguro de que deseas eliminar el albarán ID {seleccionado.Id}?[/]", false);

        if (confirmar)
        {
            using var db = new AppDbContext();
            var dbAlbaran = db.Albaranes.Find(seleccionado.Id);
            if (dbAlbaran != null)
            {
                db.Albaranes.Remove(dbAlbaran);
                db.SaveChanges();
                AnsiConsole.MarkupLine("\n[bold red]✓ Albarán eliminado correctamente.[/]");
                Thread.Sleep(1500);
            }
        }
    }
}