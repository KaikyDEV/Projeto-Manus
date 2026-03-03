using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace Fazenda_Paraiso.Services
{
    public class WahaService
    {
        private readonly HttpClient _http;

        private readonly string _baseUrl = "https://waha.srv1057464.hstgr.cloud"; // seu WAHA endpoint
        private readonly string _session = "default"; // se usa multiclient, troque aqui

        private const string N8N_PROD = "https://n8n.srv1057464.hstgr.cloud/webhook/atendimentoHumano";

        // 👉 TESTE (SÓ FUNCIONA COM WORKFLOW ABERTO)
        private const string N8N_TEST = "https://n8n.srv1057464.hstgr.cloud/webhook-test/atendimentoHumano";

        public WahaService(HttpClient http)
        {
            _http = http;
        }

        public async Task EnviarAtendimentoParaN8n(object payload)
        {
            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _http.PostAsync(N8N_PROD, content);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception($"Erro ao enviar atendimento para N8N: {responseBody}");
        }



        public async Task<string> BuscarMensagens(string chatId, int limit = 50)
        {
            var url =
                $"{_baseUrl}/api/messages" +
                $"?session={_session}" +
                $"&chatId={Uri.EscapeDataString(chatId)}" +
                $"&limit={limit}";

            var response = await _http.GetAsync(url);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsStringAsync();
        }
    }
}


public class NovoAtendimentoDto
{
    public int Id { get; set; }
    public string Numero { get; set; }
    public string Nome { get; set; }
    public string Mensagem { get; set; }
    public string Data { get; set; }
}