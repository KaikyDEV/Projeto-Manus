using Fazenda_Paraiso.Models;
using Fazenda_Paraiso.Data;
using Microsoft.EntityFrameworkCore;

namespace Fazenda_Paraiso.Services;

public class AtribuimentoService
{
    private readonly AppDbContext _context;

    public AtribuimentoService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Atribuimento?> ObterAtivo(string chatId)
    {
        return await _context.Atribuimentos
            .Include(a => a.Usuario)
            .FirstOrDefaultAsync(a => a.ChatId == chatId && a.Ativo);
    }

    public async Task<Atribuimento> Assumir(string chatId, ApplicationUser usuario)
    {
        var atual = await ObterAtivo(chatId);

        if (atual != null)
            throw new InvalidOperationException("Este chat já está em atendimento.");

        var novo = new Atribuimento
        {
            ChatId = chatId,
            UsuarioId = usuario.Id,
            AtribuidoEm = DateTime.UtcNow,
            Ativo = true
        };

        _context.Atribuimentos.Add(novo);
        await _context.SaveChangesAsync();

        return novo;
    }

    public async Task Encerrar(string chatId)
    {
        var atual = await ObterAtivo(chatId);
        if (atual == null) return;

        atual.Ativo = false;
        await _context.SaveChangesAsync();
    }
}