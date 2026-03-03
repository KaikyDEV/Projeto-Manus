using Fazenda_Paraiso.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using static Fazenda_Paraiso.Controllers.ReservaApiController;

namespace Fazenda_Paraiso.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options) { }

    public DbSet<Reserva> Reservas { get; set; }

    public DbSet<AtendimentoHumano> AtendimentosHumanos { get; set; }

    public DbSet<DiaEncerrado> DiasEncerrados { get; set; } = null!;

    public DbSet<Atribuimento> Atribuimentos { get; set; }

    public DbSet<ChatNotification> ChatNotifications { get; set; }

    public DbSet<AjusteCapacidade> AjustesCapacidade { get; set; }
}