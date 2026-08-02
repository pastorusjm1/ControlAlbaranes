using ControlAlbaranes.Models;
using Microsoft.EntityFrameworkCore;

namespace ControlAlbaranes.Data;

public class AppDbContext : DbContext 
{
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<Albaran> Albaranes => Set<Albaran>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // La bd sqlite se creara en la misma carpeta.Funciona igual en Ubuntu y Windows
        optionsBuilder.UseSqlite("Data Source=albaranes.db");
    }
}