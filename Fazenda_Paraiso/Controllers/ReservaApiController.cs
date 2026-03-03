using Fazenda_Paraiso.Data;
using Fazenda_Paraiso.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System;
using System.Linq;
using System.Text;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using ClosedXML.Excel;
using Fazenda_Paraiso.Services;
using Fazenda_Paraiso.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace Fazenda_Paraiso.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReservaApiController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ReservaService _reservaService;
        private readonly IHubContext<AtendimentoHub> _hub;
        private readonly WahaService _wahaService;

        public ReservaApiController(AppDbContext context, ReservaService reservaService, IHubContext<AtendimentoHub> hub, WahaService wahaService)
        {
            _context = context;
            _reservaService = reservaService;
            _hub = hub;
            _wahaService = wahaService;
        }

        

        

        private (bool ok, string status, string message) CalcularStatusReserva(
            int totalAtual, int novaQuantidade, int limite, int limiteFila)
        {
            if (totalAtual + novaQuantidade <= limite)
                return (true, "ativa", "Reserva criada como ativa.");

            if (totalAtual + novaQuantidade <= limite + limiteFila)
                return (true, "fila de espera", "Capacidade cheia, reserva adicionada à fila de espera.");

            return (false, "", "Não há disponibilidade para essa data.");
        }

        private async Task<(bool ok, string status, string message)> ValidarHorarioCapacidadeAsync(
    Reserva novaReserva, string tipo, int limite, int limiteFila)
        {
            if (!HorariosValidos.ContainsKey(tipo))
            {
                return (false, "", "Horário não permitido para esse tipo de reserva.");
            }

            var (inicio, fim) = HorariosValidos[tipo];

            if (novaReserva.HorarioChegada < inicio || novaReserva.HorarioChegada > fim)
            {
                return (false, "", "Horário não permitido para esse tipo de reserva.");
            }

            int novasPessoas = novaReserva.QuantidadeAdultos +
                               novaReserva.QuantidadeCriancas +
                               novaReserva.QuantidadeBebes;

            int ocupacaoAtual = await _context.Reservas
                .Where(r =>
                    r.Data.Date == novaReserva.Data.Date &&
                    r.HorarioChegada == novaReserva.HorarioChegada &&
                    NormalizarTipo(r.Tipo) == tipo &&
                    r.Status == ReservaStatus.Ativo)
                .SumAsync(r =>
                    r.QuantidadeAdultos +
                    r.QuantidadeCriancas +
                    r.QuantidadeBebes);

            if (ocupacaoAtual + novasPessoas > limite)
            {
                int filaAtual = await _context.Reservas
                    .Where(r =>
                        r.Data.Date == novaReserva.Data.Date &&
                        r.HorarioChegada == novaReserva.HorarioChegada &&
                        NormalizarTipo(r.Tipo) == tipo &&
                        r.Status == ReservaStatus.Fila)
                    .SumAsync(r =>
                        r.QuantidadeAdultos +
                        r.QuantidadeCriancas +
                        r.QuantidadeBebes);

                if (filaAtual + novasPessoas > limiteFila)
                {
                    return (false, "", "Fila de espera esgotada para esse horário.");
                }

                return (true, "fila", "Horário cheio. Cliente colocado na fila de espera.");
            }

            return (true, "ativa", "Reserva criada como ativa.");
        }

        private bool HorarioValidoParaTipo(string tipo, TimeOnly horario)
        {
            tipo = TextoHelper.Normalizar(tipo);

            if (!HorariosValidos.ContainsKey(tipo))
                return false;

            var (inicio, fim) = HorariosValidos[tipo];

            return horario >= inicio && horario <= fim;
        }

        private static readonly Dictionary<string, (TimeOnly Inicio, TimeOnly Fim)> HorariosValidos = new()
        {
            ["cafe"] = (
                new TimeOnly(08, 00),
                new TimeOnly(11, 45)
            ),

            ["almoco"] = (
                new TimeOnly(12, 00),
                new TimeOnly(16, 30)
            ),

            ["deck"] = (
                new TimeOnly(12, 00),
                new TimeOnly(16, 30)
            ),

            ["cafe e almoco"] = (
                new TimeOnly(08, 00),
                new TimeOnly(16, 30)
            )
        };

        private bool HorarioPermitido(string tipo, TimeOnly horario)
        {
            return tipo switch
            {
                "cafe" => horario >= new TimeOnly(08, 00) && horario <= new TimeOnly(12, 00),
                "almoco" => horario >= new TimeOnly(12, 00) && horario <= new TimeOnly(16, 45),
                "deck" => horario >= new TimeOnly(12, 00) && horario <= new TimeOnly(16, 45),
                _ => false
            };
        }

        [ApiKeyAuth]
        [HttpPost("createservice")]
        public async Task<IActionResult> CriarAtendimento([FromBody] AtendimentoHumano atendimento)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            _context.AtendimentosHumanos.Add(atendimento);
            await _context.SaveChangesAsync();

            var payloadAtendimento = new
            {
                id = atendimento.Id,
                numero = atendimento.NumeroUsuario,
                nome = atendimento.NomeOuPushName,
                mensagem = atendimento.MensagemOriginal,
                data = atendimento.DataSolicitacao.ToString("dd/MM/yyyy HH:mm")
            };

            await _wahaService.EnviarAtendimentoParaN8n(payloadAtendimento);

            await _hub.Clients.All.SendAsync("NovoAtendimento", payloadAtendimento);

            return Ok(new
            {
                message = "Solicitação registrada com sucesso!",
                id = atendimento.Id
            });
        }

        private async Task PromoverFilaParaAtivo(DateTime data, string tipo, string tipoExperiencia)
        {
            string experienciaNormalizada = Normalizar(tipoExperiencia);

            int limiteBase = LimiteReservas.GetLimite(tipo, tipoExperiencia);

            var ajuste = await _context.AjustesCapacidade
                .Where(a => a.Data.Date == data.Date && a.Tipo == tipo)
                .ToListAsync();

            var ajusteFiltrado = ajuste.FirstOrDefault(a =>
                TextoHelper.Normalizar(a.TipoExperiencia) == experienciaNormalizada);

            int limiteExtra = ajusteFiltrado?.LimiteExtra ?? 0;

            int limiteFinal = limiteBase + limiteExtra;

            var reservas = await _context.Reservas
                .Where(r =>
                    r.Data.Date == data.Date &&
                    r.Tipo == tipo)
                .ToListAsync();

            var reservasFiltradas = reservas
                .Where(r => TextoHelper.Normalizar(r.TipoExperiencia) == experienciaNormalizada)
                .ToList();

            int totalAtivo = reservasFiltradas
                .Where(r => r.Status == "Ativo")
                .Sum(r => r.QuantidadeAdultos + r.QuantidadeCriancas + r.QuantidadeBebes);

            int vagasDisponiveis = limiteFinal - totalAtivo;

            if (vagasDisponiveis <= 0)
                return;

            var filaOrdenada = reservasFiltradas
                .Where(r => r.Status == "Fila")
                .OrderBy(r => r.DataCriacao)
                .ToList();

            foreach (var reserva in filaOrdenada)
            {
                int pessoasReserva =
                    reserva.QuantidadeAdultos +
                    reserva.QuantidadeCriancas +
                    reserva.QuantidadeBebes;

                if (pessoasReserva <= vagasDisponiveis)
                {
                    reserva.Status = "Ativo";
                    vagasDisponiveis -= pessoasReserva;
                }
                else
                {
                    break;
                }
            }

            await _context.SaveChangesAsync();
        }

        [ApiKeyAuth]
        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] Reserva reserva)
        {
            if (reserva == null)
                return BadRequest(new { message = "Reserva inválida." });

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                string tipoExpNormalizado = TextoHelper.Normalizar(reserva.TipoExperiencia);

                bool diaEncerrado = await _context.DiasEncerrados.AnyAsync(d =>
                    d.Data.Date == reserva.Data.Date &&
                    d.TipoExperiencia == tipoExpNormalizado
                );

                if (diaEncerrado)
                {
                    return BadRequest(new
                    {
                        message = $"Não é possível criar reservas para {reserva.Data:yyyy-MM-dd}, com o tipo: {reserva.TipoExperiencia}. Data bloqueada para este dia e experiência"
                    });
                }

                string tipo = TextoHelper.Normalizar(reserva.Tipo);
                if (string.IsNullOrWhiteSpace(tipo))
                    return BadRequest(new { message = "Tipo de reserva é obrigatório." });

                if (!HorarioValidoParaTipo(tipo, reserva.HorarioChegada))
                    return BadRequest(new { message = "Horário inválido para o tipo de reserva selecionado." });

                int limite = LimiteReservas.GetLimite(tipo, reserva.TipoExperiencia);
                int limiteFila = 30;

                var (ok, status, message) = await ValidarHorarioCapacidadeAsync(reserva, tipo, limite, limiteFila);

                if (!ok)
                    return BadRequest(new { message });

                if (!string.IsNullOrEmpty(reserva.Nome) && !string.IsNullOrEmpty(reserva.Telefone))
                {
                    var duplicadas = await _context.Reservas
                        .Where(r =>
                            r.Data.Date == reserva.Data.Date &&
                            r.Nome.ToLower() == reserva.Nome.ToLower() &&
                            r.Telefone == reserva.Telefone)
                        .ToListAsync();

                    if (duplicadas.Any())
                    {
                        return BadRequest(new
                        {
                            message = "Já existe uma reserva com esses dados para essa data.",
                            duplicadas = duplicadas.Select(d => new
                            {
                                d.Id,
                                d.Nome,
                                d.Telefone,
                                d.Data
                            })
                        });
                    }
                }

                reserva.Tipo = tipo;
                reserva.Status = Enum.Parse<ReservaStatus>(status, true);
                reserva.DataCriacao = DateTime.Now;
                reserva.Id = 0;

                reserva.Calcao ??= 0;
                reserva.Observacao ??= "";
                reserva.Email ??= "";

                _context.Reservas.Add(reserva);
                await _reservaService.EnviarNotificacaoN8N(reserva);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = $"Reserva criada com status: {reserva.Status}",
                    reservaId = reserva.Id
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Erro ao salvar reserva",
                    details = ex.ToString()
                });
            }
        }

        [ApiKeyAuth]
        [HttpPost("bloquear-data")]
        public async Task<IActionResult> BloquearData([FromBody] BloquearDataRequest request)
        {
            if (request == null || request.Data == default || string.IsNullOrWhiteSpace(request.TipoExperiencia))
                return BadRequest("Data ou tipo de experiência inválido.");

            string tipoExpNormalizado = Normalizar(request.TipoExperiencia);

            bool jaBloqueado = await _context.DiasEncerrados.AnyAsync(d =>
                d.Data.Date == request.Data.Date &&
                d.TipoExperiencia == tipoExpNormalizado
            );

            if (jaBloqueado)
                return Conflict("Esta data já está bloqueada para esse tipo de experiência.");

            _context.DiasEncerrados.Add(new DiaEncerrado
            {
                Data = request.Data.Date,
                TipoExperiencia = tipoExpNormalizado
            });

            await _context.SaveChangesAsync();

            return Ok(new
            {
                ok = true,
                message = $"Data {request.Data:dd/MM/yyyy} bloqueada para {request.TipoExperiencia}."
            });
        }

        [ApiKeyAuth]
        [HttpPost("quantidade-total")]
        public async Task<IActionResult> QuantidadeTotal([FromBody] QuantidadeTotalRequest request)
        {
            try
            {
                DateTime dia = request?.Data?.Date ?? DateTime.Today;

                bool filtrarTipos =
                    request?.Tipos?.Cafe == true ||
                    request?.Tipos?.AlmocoBuffet == true ||
                    request?.Tipos?.AlmocoDeck == true;

                string CAFE = TextoHelper.Normalizar("sistema de Buffet Livre");
                string ALMOCO_BUFFET = TextoHelper.Normalizar("buffet livre Fogao à Lenha");
                string ALMOCO_DECK = TextoHelper.Normalizar("a lá carte espaço Deck da Villa");

                var reservasDia = await _context.Reservas
                    .Where(r =>
                        r.Data >= dia &&
                        r.Data < dia.AddDays(1) &&
                        r.TipoExperiencia != null &&
                        r.Status != null)
                    .ToListAsync();

                int Somar(IEnumerable<Reserva> lista) =>
                    lista.Sum(r => r.QuantidadeAdultos + r.QuantidadeCriancas + r.QuantidadeBebes);

                int cafe = (!filtrarTipos || request?.Tipos?.Cafe == true)
                    ? Somar(reservasDia.Where(r =>
                        TextoHelper.Normalizar(r.TipoExperiencia) == CAFE &&
                        r.Status == ReservaStatus.Ativo))
                    : 0;

                int cafeFila = (!filtrarTipos || request?.Tipos?.Cafe == true)
                    ? Somar(reservasDia.Where(r =>
                        TextoHelper.Normalizar(r.TipoExperiencia) == CAFE &&
                        r.Status == ReservaStatus.Fila))
                    : 0;

                int almocoBuffet = (!filtrarTipos || request?.Tipos?.AlmocoBuffet == true)
                    ? Somar(reservasDia.Where(r =>
                        TextoHelper.Normalizar(r.TipoExperiencia) == ALMOCO_BUFFET &&
                        r.Status == ReservaStatus.Ativo))
                    : 0;

                int almocoBuffetFila = (!filtrarTipos || request?.Tipos?.AlmocoBuffet == true)
                    ? Somar(reservasDia.Where(r =>
                        TextoHelper.Normalizar(r.TipoExperiencia) == ALMOCO_BUFFET &&
                        r.Status == ReservaStatus.Fila))
                    : 0;

                int almocoDeck = (!filtrarTipos || request?.Tipos?.AlmocoDeck == true)
                    ? Somar(reservasDia.Where(r =>
                        TextoHelper.Normalizar(r.TipoExperiencia) == ALMOCO_DECK &&
                        r.Status == ReservaStatus.Ativo))
                    : 0;

                int almocoDeckFila = (!filtrarTipos || request?.Tipos?.AlmocoDeck == true)
                    ? Somar(reservasDia.Where(r =>
                        TextoHelper.Normalizar(r.TipoExperiencia) == ALMOCO_DECK &&
                        r.Status == ReservaStatus.Fila))
                    : 0;

                return Ok(new
                {
                    sucesso = true,
                    data = dia.ToString("yyyy-MM-dd"),
                    resultado = new
                    {
                        cafe,
                        cafeFila,
                        almocoBuffet,
                        almocoBuffetFila,
                        almocoDeck,
                        almocoDeckFila
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    sucesso = false,
                    message = "Erro ao obter quantidade total de reservas",
                    details = ex.Message
                });
            }
        }

        public class QuantidadeTotalRequest
        {
            public DateTime? Data { get; set; }
            public TiposQuantidadeRequest? Tipos { get; set; }
        }

        public class TiposQuantidadeRequest
        {
            public bool Cafe { get; set; }
            public bool AlmocoBuffet { get; set; }
            public bool AlmocoDeck { get; set; }
        }

        [ApiKeyAuth]
        [HttpPost("encerrar")]
        public async Task<IActionResult> EncerrarReserva([FromBody] EncerrarReservaRequest request)
        {
            try
            {
                var reserva = await _context.Reservas.FindAsync(request.Id);

                if (reserva == null)
                    return NotFound(new { sucesso = false, message = "Reserva não encontrada." });

                reserva.Status = ReservaStatus.Finalizado;
                await _context.SaveChangesAsync();

                string tipo = TextoHelper.Normalizar(reserva.Tipo);

                var reservaFila = await _context.Reservas
                    .Where(r =>
                        r.Data.Date == reserva.Data.Date &&
                        NormalizarTipo(r.Tipo) == tipo &&
                        r.Status == ReservaStatus.Fila)
                    .OrderBy(r => r.DataCriacao)
                    .FirstOrDefaultAsync();

                if (reservaFila != null)
                {
                    reservaFila.Status = ReservaStatus.Ativo;
                    await _context.SaveChangesAsync();

                    return Ok(new
                    {
                        sucesso = true,
                        message = "Reserva encerrada e pessoa da fila promovida.",
                        reservaEncerrada = reserva.Id,
                        reservaPromovida = reservaFila.Id
                    });
                }

                return Ok(new
                {
                    sucesso = true,
                    message = "Reserva encerrada. Não havia fila de espera.",
                    reservaEncerrada = reserva.Id
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { sucesso = false, erro = ex.Message });
            }
        }

        [HttpPost("editar-parcial")]
        public async Task<IActionResult> EditarReservaParcial([FromBody] ReservaEditViewModelSecund model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.Nome))
                return BadRequest(new { sucesso = false, message = "Nome inválido." });

            var reservas = await _context.Reservas
                .Where(r => r.Nome.ToLower() == model.Nome.Trim().ToLower())
                .ToListAsync();

            if (reservas.Count == 0)
                return NotFound(new { sucesso = false, message = "Nenhuma reserva encontrada para esse nome." });

            if (reservas.Count > 1)
                return Conflict(new
                {
                    sucesso = false,
                    message = "Mais de uma reserva encontrada com esse nome. Por favor, forneça um identificador único (Id ou telefone).",
                    reservasEncontradas = reservas.Select(r => new { r.Id, r.Data, r.HorarioChegada, r.Telefone })
                });

            var reserva = reservas.First();

            reserva.Telefone = model.Telefone ?? reserva.Telefone;
            if(model.Status != null) reserva.Status = Enum.Parse<ReservaStatus>(model.Status, true);
            reserva.Data = model.Data ?? reserva.Data;
            if (!string.IsNullOrWhiteSpace(model.HorarioChegada))
            {
                if (TimeOnly.TryParse(model.HorarioChegada, out var horario))
                    reserva.HorarioChegada = horario;
            }
            reserva.Tipo = model.Tipo ?? reserva.Tipo;
            reserva.QuantidadeAdultos = model.QuantidadeAdultos ?? reserva.QuantidadeAdultos;
            reserva.QuantidadeCriancas = model.QuantidadeCriancas ?? reserva.QuantidadeCriancas;
            reserva.QuantidadeBebes = model.QuantidadeBebes ?? reserva.QuantidadeBebes;
            reserva.TipoExperiencia = model.TipoExperiencia ?? reserva.TipoExperiencia;
            reserva.Calcao = model.Calcao ?? reserva.Calcao;
            reserva.Observacao = model.Observacao ?? reserva.Observacao;

            _context.Reservas.Update(reserva);
            await _context.SaveChangesAsync();

            return Ok(new { sucesso = true, message = "Reserva atualizada com sucesso!", reservaId = reserva.Id });
        }

        public class ReservaEditViewModelSecund
        {
            public string Nome { get; set; } = "";
            public string? Telefone { get; set; }
            public string? Status { get; set; }
            public DateTime? Data { get; set; }
            public string? HorarioChegada { get; set; }
            public string? Tipo { get; set; }
            public int? QuantidadeAdultos { get; set; }
            public int? QuantidadeCriancas { get; set; }
            public int? QuantidadeBebes { get; set; }
            public string? TipoExperiencia { get; set; }
            public float? Calcao { get; set; }
            public string? Observacao { get; set; }
        }

        

        [ApiKeyAuth]
        [HttpPost("aumentar-capacidade")]
        public async Task<IActionResult> AumentarCapacidade([FromBody] AjusteCapacidade ajuste)
        {
            if (ajuste == null)
                return BadRequest("Dados inválidos.");

            string tipoNormalizado = TextoHelper.Normalizar(ajuste.Tipo);
            string experienciaNormalizada = TextoHelper.Normalizar(ajuste.TipoExperiencia);

            var existente = await _context.AjustesCapacidade
                .Where(a =>
                    a.Data.Date == ajuste.Data.Date &&
                    a.Tipo == tipoNormalizado)
                .ToListAsync();

            var ajusteExistente = existente.FirstOrDefault(a =>
                TextoHelper.Normalizar(a.TipoExperiencia) == experienciaNormalizada);

            if (ajusteExistente != null)
            {
                ajusteExistente.LimiteExtra = ajuste.LimiteExtra;
            }
            else
            {
                ajuste.Tipo = tipoNormalizado;
                ajuste.DataCriacao = DateTime.Now;
                _context.AjustesCapacidade.Add(ajuste);
            }

            await _context.SaveChangesAsync();
            await PromoverFilaParaAtivo(ajuste.Data, tipoNormalizado, ajuste.TipoExperiencia);

            return Ok(new
            {
                message = "Capacidade ajustada com sucesso.",
                limiteExtra = ajuste.LimiteExtra
            });
        }

        public class DiaEncerrado
        {
            public int Id { get; set; }
            public DateTime Data { get; set; }
            public string TipoExperiencia { get; set; } = "";
        }

        public class EncerrarDiaRequest
        {
            public DateTime? Data { get; set; }
        }

        public class ZerarReservasRequest
        {
            public DateTime? Data { get; set; }
            public ZerarTipos Zerar { get; set; }
        }

        public class ZerarTipos
        {
            public bool Cafe { get; set; }
            public bool AlmocoBuffet { get; set; }
            public bool AlmocoDeck { get; set; }
        }

        public class AjusteReservasRequest
        {
            public DateTime? Data { get; set; } 
            public AcoesReservas Acao { get; set; }
        }

        public class AcoesReservas
        {
            public bool Zerar { get; set; }
            public int? DiminuirCapacidade { get; set; }
            public int? AumentarCapacidade { get; set; }
            public bool Cafe { get; set; }
            public bool AlmocoBuffet { get; set; }
            public bool AlmocoDeck { get; set; }
        }

        public class BloquearDataRequest
        {
            public DateTime Data { get; set; }
            public string TipoExperiencia { get; set; } = "";
        }
    }
}
