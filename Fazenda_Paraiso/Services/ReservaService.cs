using Fazenda_Paraiso.Data;
using Fazenda_Paraiso.Models;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Globalization;
using System.Text.Json;
using Fazenda_Paraiso.Helpers;

namespace Fazenda_Paraiso.Services;

public class ReservaService
{
    private readonly AppDbContext _context;
    private readonly IHttpClientFactory _httpClientFactory;

    public ReservaService(AppDbContext context, IHttpClientFactory httpClientFactory)
    {
        _context = context;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<(bool ok, string message, Reserva reserva)> CriarReservaAsync(Reserva reserva)
    {
        string tipo = TextoHelper.Normalizar(reserva.Tipo);
        string experiencia = TextoHelper.Normalizar(reserva.TipoExperiencia);

        int pessoas = reserva.QuantidadeAdultos + reserva.QuantidadeCriancas + reserva.QuantidadeBebes;

        int limite = LimiteReservas.GetLimite(tipo, experiencia);

        if (limite == 0)
            return (false, "Tipo de reserva inválido.", reserva);

        // Verifica ocupação ativa por Tipo + Experiência
        int ocupacaoAtual = await _context.Reservas
            .Where(r =>
                r.Data.Date == reserva.Data.Date &&
                r.HorarioChegada == reserva.HorarioChegada &&
                r.Tipo.ToLower() == tipo &&
                r.TipoExperiencia.ToLower() == experiencia &&
                r.Status == ReservaStatus.Ativo)
            .SumAsync(r => r.QuantidadeAdultos + r.QuantidadeCriancas + r.QuantidadeBebes);

        // Se ultrapassa o limite, verifica fila específica por Tipo + Experiência
        if (ocupacaoAtual + pessoas > limite)
        {
            int totalFila = await _context.Reservas
                .Where(r =>
                    r.Data.Date == reserva.Data.Date &&
                    r.HorarioChegada == reserva.HorarioChegada &&
                    r.Tipo.ToLower() == tipo &&
                    r.TipoExperiencia.ToLower() == experiencia &&
                    r.Status == ReservaStatus.Fila)
                .SumAsync(r => r.QuantidadeAdultos + r.QuantidadeCriancas + r.QuantidadeBebes);

            if (totalFila + pessoas > 30)
                return (false, "Fila de espera esgotada para esta experiência.", reserva);

            reserva.Status = ReservaStatus.Fila;
            reserva.DataCriacao = DateTime.Now;

            _context.Reservas.Add(reserva);
            await _context.SaveChangesAsync();

            _ = EnviarNotificacaoN8N(reserva);

            return (true, "Limite atingido. O cliente foi colocado na Fila de Espera desta experiência.", reserva);
        }

        // Reserva ativa normalmente
        reserva.Status = ReservaStatus.Ativo;
        reserva.DataCriacao = DateTime.Now;

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        _ = EnviarNotificacaoN8N(reserva);

        return (true, "Reserva criada com sucesso!", reserva);
    }

    public async Task<bool> DiaBloqueadoAsync(DateTime data)
    {
        return await _context.DiasEncerrados
            .AnyAsync(d => d.Data.Date == data.Date);
    }

    public class DiaEncerrado
    {
        public int Id { get; set; }
        public DateTime Data { get; set; }
        public string? Motivo { get; set; } // opcional
    }


    // --------------------------------------------------------------------
    // 🔥 MÉTODO NOVO — Notificação para o n8n
    // --------------------------------------------------------------------

    public string Normalizar(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return "";

        var normalized = texto.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();

        foreach (var c in normalized)
        {
            if (Char.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }

        return sb.ToString().ToLower().Trim();
    }

    public async Task EnviarNotificacaoN8N(Reserva reserva)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("n8n");

           var url = "/webhook/nova-reserva";

          //var url = "https://n8n.srv1057464.hstgr.cloud/webhook-test/nova-reserva";

            var payload = new
            {
                id = reserva.Id,
                nome = reserva.Nome ?? "",
                telefone = reserva.Telefone ?? "",
                tipo = reserva.Tipo ?? "",
                experiencia = reserva.TipoExperiencia ?? "",
                data = reserva.Data.ToString("yyyy-MM-dd"),
                horario = reserva.HorarioChegada.ToString("HH:mm"),
                adultos = reserva.QuantidadeAdultos,
                criancas = reserva.QuantidadeCriancas,
                bebes = reserva.QuantidadeBebes,
                status = reserva.Status.ToString() ?? "
ToString() ?? "",
                observacao = reserva.Observacao ?? "",
                calcao = reserva.Calcao ?? 0,
                criadoEm = reserva.DataCriacao.ToString("yyyy-MM-dd HH:mm:ss")
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            await client.PostAsync(url, content);
        }
        catch (Exception ex)
        {
            // log opcional
            Console.WriteLine($"Erro ao enviar para n8n: {ex.Message}");
        }
    }
}

