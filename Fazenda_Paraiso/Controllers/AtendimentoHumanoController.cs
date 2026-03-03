using Fazenda_Paraiso.Data;
using Fazenda_Paraiso.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Fazenda_Paraiso.Models;

namespace Fazenda_Paraiso.Controllers;

public class AtendimentoHumanoController : Controller
{
    private readonly AppDbContext _context;

    public AtendimentoHumanoController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> IndexAtendimento(string? nome, int pagina = 1)
    {
        int tamanhoPagina = 10;

        var query = _context.AtendimentosHumanos
            .AsNoTracking();

        // 🔍 FILTRO POR NOME
        if (!string.IsNullOrWhiteSpace(nome))
        {
            query = query.Where(a =>
                a.NomeOuPushName != null &&
                a.NomeOuPushName.Contains(nome));
        }

        query = query.OrderBy(a => a.Resolvido);

        int totalRegistros = await query.CountAsync();

        var itens = await query
            .Skip((pagina - 1) * tamanhoPagina)
            .Take(tamanhoPagina)
            .ToListAsync();

        var vm = new AtendimentoHumanoPaginadoViewModel
        {
            Itens = itens,
            PaginaAtual = pagina,
            TotalPaginas = (int)Math.Ceiling(totalRegistros / (double)tamanhoPagina),
            NomePesquisa = nome // 👈 guardar pesquisa
        };

        return View(vm);
    }

    // 🔵 Marcar como resolvido
    public async Task<IActionResult> Resolver(int id)
    {
        var registro = await _context.AtendimentosHumanos.FindAsync(id);
        if (registro == null)
            return NotFound();

        registro.Resolvido = true;
        await _context.SaveChangesAsync();

        return RedirectToAction("IndexAtendimento");
    }

    // 🟡 Voltar para pendente
    public async Task<IActionResult> VoltarParaPendente(int id)
    {
        var registro = await _context.AtendimentosHumanos.FindAsync(id);
        if (registro == null)
            return NotFound();

        registro.Resolvido = false;
        await _context.SaveChangesAsync();

        return RedirectToAction("IndexAtendimento");
    }

    [HttpGet]
    public async Task<IActionResult> PendentesCount()
    {
        int count = await _context.AtendimentosHumanos
            .Where(a => !a.Resolvido)
            .CountAsync();

        return Json(new { count });
    }
}
