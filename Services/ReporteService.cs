using ControlAlbaranes.Data;
using Microsoft.EntityFrameworkCore;
using Spectre.Console;

namespace ControlAlbaranes.Services;

public class ReporteService
{
    public void MostrarMenuReportes()
    {
        Console.Clear();
        AnsiConsole.MarkupLine("[bold cyan]=== REPORTES Y ANÁLISIS DE MÁRGENES ===[/]\n");

        using var db = new AppDbContext();

        // 1. Obtener los años disponibles en la base de datos
        var anosDisponibles = db.Albaranes
            .Select(a => a.Fecha.Year)
            .Distinct()
            .OrderByDescending(a => a)
            .ToList();

        if (!anosDisponibles.Any())
        {
            AnsiConsole.MarkupLine("[yellow]No hay albaranes en el sistema para generar reportes.[/]");
            AnsiConsole.MarkupLine("\nPresiona [yellow]ENTER[/] para volver...");
            Console.ReadLine();
            return;
        }

        // Selección del Año
        var anioSeleccionado = AnsiConsole.Prompt(
            new SelectionPrompt<int>()
                .Title("Selecciona el [yellow]Año[/]:")
                .AddChoices(anosDisponibles)
        );

        // Selección del Mes (o Año completo)
        var opcionesMes = new List<string> { "Todos los meses (Año completo)" };
        for (int m = 1; m <= 12; m++)
        {
            opcionesMes.Add($"{m:D2} - {new DateTime(2000, m, 1):MMMM}");
        }

        var mesOpcion = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("Selecciona el [yellow]Mes[/]:")
                .AddChoices(opcionesMes)
        );

        int? mesSeleccionado = null;
        if (mesOpcion != "Todos los meses (Año completo)")
        {
            mesSeleccionado = int.Parse(mesOpcion.Substring(0, 2));
        }

        GenerarInforme(anioSeleccionado, mesSeleccionado);
    }

    private void GenerarInforme(int anio, int? mes)
    {
        Console.Clear();
        string periodoTexto = mes.HasValue 
            ? $"{new DateTime(anio, mes.Value, 1):MMMM} / {anio}".ToUpper() 
            : $"AÑO {anio}";

        AnsiConsole.MarkupLine($"[bold green]INFORME DE MÁRGENES - PERIODO: {periodoTexto}[/]\n");

        using var db = new AppDbContext();

        // Filtrar albaranes por período
        var query = db.Albaranes
            .Include(a => a.Proveedor)
            .Where(a => a.Fecha.Year == anio);

        if (mes.HasValue)
        {
            query = query.Where(a => a.Fecha.Month == mes.Value);
        }

        var albaranes = query.ToList();

        if (!albaranes.Any())
        {
            AnsiConsole.MarkupLine($"[yellow]No se encontraron albaranes para el período {periodoTexto}.[/]");
            AnsiConsole.MarkupLine("\nPresiona [yellow]ENTER[/] para continuar...");
            Console.ReadLine();
            return;
        }

        // Agrupar por Proveedor
        var resumenPorProveedor = albaranes
            .GroupBy(a => a.Proveedor)
            .Select(g => new
            {
                Proveedor = g.Key?.Nombre ?? "Sin Proveedor",
                MargenAcordado = g.Key?.MargenAcordado ?? 0,
                TotalCompra = g.Sum(a => a.PrecioCompra),
                TotalVenta = g.Sum(a => a.PrecioVenta),
                Beneficio = g.Sum(a => a.Beneficio),
                MargenReal = g.Sum(a => a.PrecioCompra) > 0
                    ? ((g.Sum(a => a.PrecioVenta) - g.Sum(a => a.PrecioCompra)) / g.Sum(a => a.PrecioCompra)) * 100
                    : 0
            })
            .OrderBy(r => r.Proveedor)
            .ToList();

        // Crear la Tabla en Spectre.Console
        var table = new Table();
        table.Border(TableBorder.DoubleEdge);
        table.AddColumn("[bold yellow]Proveedor[/]");
        table.AddColumn("[bold yellow]Tot. Compra[/]");
        table.AddColumn("[bold yellow]Tot. PVP[/]");
        table.AddColumn("[bold yellow]Beneficio[/]");
        table.AddColumn("[bold yellow]M. Real %[/]");
        table.AddColumn("[bold yellow]M. Acordado %[/]");
        table.AddColumn("[bold yellow]Estado / Alerta[/]");

        decimal totalGlobalCompra = 0;
        decimal totalGlobalVenta = 0;

        foreach (var item in resumenPorProveedor)
        {
            totalGlobalCompra += item.TotalCompra;
            totalGlobalVenta += item.TotalVenta;

            // Lógica de alerta en Rojo
            bool margenNegativo = item.MargenReal < 0;
            bool noCumpleAcordado = item.MargenReal < item.MargenAcordado;

            string colorMargen = (margenNegativo || noCumpleAcordado) ? "red" : "green";
            string estadoAlerta = "✓ OK";

            if (margenNegativo)
            {
                estadoAlerta = "[bold white on red] ¡PÉRDIDA! [/]";
            }
            else if (noCumpleAcordado)
            {
                estadoAlerta = "[red]↓ Bajo Acordado[/]";
            }

            table.AddRow(
                item.Proveedor,
                $"{item.TotalCompra:C2}",
                $"{item.TotalVenta:C2}",
                $"{item.Beneficio:C2}",
                $"[{colorMargen}]{item.MargenReal:F2}%[/]",
                $"{item.MargenAcordado:F2}%",
                estadoAlerta
            );
        }

        // Fila de Totales Globales
        decimal beneficioGlobal = totalGlobalVenta - totalGlobalCompra;
        decimal margenGlobal = totalGlobalCompra > 0 
            ? (beneficioGlobal / totalGlobalCompra) * 100 
            : 0;

        table.AddEmptyRow();
        table.AddRow(
            "[bold white]TOTALES GLOBALES[/]",
            $"[bold white]{totalGlobalCompra:C2}[/]",
            $"[bold white]{totalGlobalVenta:C2}[/]",
            $"[bold white]{beneficioGlobal:C2}[/]",
            $"[bold white]{margenGlobal:F2}%[/]",
            "-",
            "-"
        );

        AnsiConsole.Write(table);

        AnsiConsole.MarkupLine("\nPresiona [yellow]ENTER[/] para volver al menú...");
        Console.ReadLine();
    }
}