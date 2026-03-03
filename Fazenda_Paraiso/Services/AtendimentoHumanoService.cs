using Fazenda_Paraiso.Data;
using Fazenda_Paraiso.Models;
using Microsoft.EntityFrameworkCore;

namespace Fazenda_Paraiso.Services;

public class AtendimentoHumanoService
{
    private readonly AppDbContext _context;

    public AtendimentoHumanoService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<AtendimentoHumano> CriarAsync(AtendimentoHumano dado)
    {
        _context.AtendimentosHumanos.Add(dado);
        await _context.SaveChangesAsync();
        return dado;
    }

    public async Task<List<AtendimentoHumano>> ListarAbertosAsync()
    {
        return await _context.AtendimentosHumanos
            .Where(x => !x.Resolvido)
            .OrderByDescending(x => x.DataSolicitacao)
            .ToListAsync();
    }

    public async Task ResolverAsync(int id)
    {
        var item = await _context.AtendimentosHumanos.FindAsync(id);
        if (item != null)
        {
            item.Resolvido = true;
            await _context.SaveChangesAsync();
        }
    }
}
