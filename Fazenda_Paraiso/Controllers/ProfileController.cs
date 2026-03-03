using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class ProfileController : ControllerBase
{
    private readonly RedisService _redisService;

    public ProfileController(RedisService redisService)
    {
        _redisService = redisService;
    }

    // ======================================
    // 🔵 VERIFICAR STATUS DE BLOQUEIO
    // ======================================
    [HttpGet("check-block-status")]
    public async Task<IActionResult> CheckBlockStatus([FromQuery] string number)
    {
        Console.WriteLine($"Iniciando verificação de bloqueio para o número: {number}");

        var (isBlocked, daysLeft) = await _redisService.IsNumberBlockedAsync(number);

        Console.WriteLine($"Resultado da verificação: isBlocked={isBlocked}, daysLeft={daysLeft}");

        return Ok(new { isBlocked, daysLeft });
    }

    // ======================================
    // 🔵 BLOQUEAR NÚMERO
    // ======================================
    [HttpPost("block")]
    public async Task<IActionResult> BlockNumber([FromBody] BlockNumberRequest request)
    {
        try
        {
            await _redisService.BlockNumberAsync(request.Number, request.Days);
            return Ok(new { message = $"Número {request.Number} bloqueado por {request.Days} dias." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    // ======================================
    // 🔵 DESBLOQUEAR NÚMERO
    // ======================================
    [HttpPost("unblock")]
    public async Task<IActionResult> UnblockNumber([FromQuery] string number)
    {
        await _redisService.UnblockNumberAsync(number);
        return Ok(new { message = "Número desbloqueado com sucesso!" });
    }
}
                                                
// ======================================
// 🔵 CLASSE DE REQUISIÇÃO PARA BLOQUEIO
// ======================================
public class BlockNumberRequest
{
    public string Number { get; set; }
    public int Days { get; set; }
}
