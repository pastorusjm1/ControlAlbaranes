namespace ControlAlbaranes.Models;

public class Albaran
{
    public int Id { get; set; }
    public DateTime Fecha { get; set; } = DateTime.Now;
    
    public decimal PrecioCompra { get; set; }
    public decimal PrecioVenta { get; set; }

    // Relación con Proveedor
    public int ProveedorId { get; set; }
    public Proveedor? Proveedor { get; set; }

    // Propiedad calculada: Margen real obtenido en importe y porcentaje
    public decimal Beneficio => PrecioVenta - PrecioCompra;
    public decimal MargenRealPorcentaje => PrecioCompra > 0 
        ? ((PrecioVenta - PrecioCompra) / PrecioCompra) * 100 
        : 0;
}