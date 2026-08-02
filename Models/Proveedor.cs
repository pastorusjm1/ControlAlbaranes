namespace ControlAlbaranes.Models;

public class Proveedor
{
    public int Id { get; set; }
    public required string Nombre { get; set; }
    
    // Porcentaje de margen acordado (ej. 20.0 para 20%)
    public decimal MargenAcordado { get; set; }

    // Relación uno a muchos
    public ICollection<Albaran> Albaranes { get; set; } = [];
}