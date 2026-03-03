using Fazenda_Paraiso.Services;
using Fazenda_Paraiso.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Fazenda_Paraiso.Data;
using Microsoft.EntityFrameworkCore;

namespace Fazenda_Paraiso.Controllers;

[ApiController]
[Route("api/atribuimento")]
[Authorize] // 🔒 somente usuários logados
public class AtribuimentoController : ControllerBase
{
    private readonly AtribuimentoService _service;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _context;

    public AtribuimentoController(
        AtribuimentoService service,
        UserManager<ApplicationUser> userManager, AppDbContext context)
    {
        _service = service;
        _userManager = userManager;
        _context = context;
    }

    // 🔍 Ver quem está atendendo
    [HttpGet("ativo")]
    public async Task<IActionResult> ObterAtivo([FromQuery] string chatId)
    {
        var atrib = await _service.ObterAtivo(chatId);

        if (atrib == null)
        {
            // 🔹 Retorna objeto padrão, mas com Usuario e AtribuidoEm nulos
            return Ok(new
            {
                Id = (int?)null,
                ChatId = chatId,
                Usuario = (string?)null,
                AtribuidoEm = (string?)null
            });
        }

        return Ok(new
        {
            atrib.Id,
            atrib.ChatId,
            Usuario = atrib.Usuario.Email,                // email do usuário
            AtribuidoEm = atrib.AtribuidoEm.ToString("o") // ISO 8601
        });
    }


    // ✋ Assumir atendimento
    [HttpPost("assumir")]
    public async Task<IActionResult> Assumir([FromBody] AssumirRequest request)
    {
        var usuario = await _userManager.GetUserAsync(User);
        if (usuario == null)
            return Unauthorized();

        try
        {
            var atrib = await _service.Assumir(request.ChatId, usuario);

            return Ok(new
            {
                atrib.Id,
                atrib.ChatId,
                Usuario = usuario.UserName,
                atrib.AtribuidoEm
            });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("encerrar")]
    public async Task<IActionResult> Encerrar([FromBody] EncerrarRequest request)
    {
        if (request == null || string.IsNullOrEmpty(request.ChatId))
            return BadRequest("ChatId é obrigatório.");

        var usuarioLogado = User.Identity?.Name;

        if (string.IsNullOrEmpty(usuarioLogado))
            return Unauthorized();

        var atrib = await _context.Atribuimentos
            .Include(a => a.Usuario)
            .FirstOrDefaultAsync(a => a.ChatId == request.ChatId && a.Ativo);

        if (atrib == null)
            return BadRequest("Nenhum atendimento ativo.");

        // 🔒 regra de segurança
        if (atrib.Usuario.UserName != usuarioLogado)
            return Forbid("Você não pode encerrar um atendimento que não assumiu.");

        atrib.Ativo = false;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Atendimento encerrado com sucesso." });
    }
}

// =====================
// DTOs
// =====================
public class AssumirRequest
{
    public string ChatId { get; set; }
}

public class EncerrarRequest
{
    public string ChatId { get; set; }
}
