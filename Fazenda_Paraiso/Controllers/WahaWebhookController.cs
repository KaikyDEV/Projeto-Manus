using System.Net.Http;
using System.Text;
using Fazenda_Paraiso.Hubs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using DocumentFormat.OpenXml.Office2010.PowerPoint;
using DocumentFormat.OpenXml.Wordprocessing;
using Fazenda_Paraiso.Services;


[Route("api/waha")]
[ApiController]
public class WahaController : ControllerBase
{
    private readonly HttpClient _http;
    private readonly IHubContext<AtendimentoHub> _hub;
    private readonly string _wahaBaseUrl;
    private readonly string _apiKey = "waha-plus-2026@prod";
    private const string SESSION = "default";
    private readonly ChatNotificationService _service;

    public WahaController(
        IHttpClientFactory httpClientFactory,
        IHubContext<AtendimentoHub> hub,
        IConfiguration configuration, ChatNotificationService service)
    {
        _wahaBaseUrl = configuration["WAHA:BaseUrl"];
        _hub = hub;
        _service = service;

        // Cria o HttpClient manualmente com a key embutida
        _http = new HttpClient();
        _http.BaseAddress = new Uri(_wahaBaseUrl);
        _http.DefaultRequestHeaders.Add("X-Api-Key", _apiKey);
        _http.Timeout = TimeSpan.FromMinutes(3);
    }

    // ======================================
    // 🔵 NOTIFICAÇÕES NÃO LIDAS
    // ======================================
    [HttpGet("unread-notifications")]
    public async Task<IActionResult> GetUnreadNotifications()
    {
        int userId = 1; // 🔥 fixo igual ao resto do sistema

        var unread = await _service.GetUnreadAsync(userId);

        return Ok(unread.Select(n => new
        {
            chatId = n.ChatId,
            unreadCount = n.UnreadCount
        }));
    }

    [HttpGet]
    public async Task<IActionResult> GetUnread()
    {
        int userId = 1;

        var unread = await _service.GetUnreadAsync(userId);

        return Ok(unread.Select(n => new
        {
            id = n.ChatId,
            unreadCount = n.UnreadCount
        }));
    }

    // ======================================
    // 🔵 HISTÓRICO DE MENSAGENS
    // ======================================
    [HttpGet("mensagens")]
    public async Task<IActionResult> GetMensagens([FromQuery] string chatId, [FromQuery] int limit = 30)
    {
        if (string.IsNullOrWhiteSpace(chatId))
            return BadRequest("chatId inválido");

        var chatIdEncoded = Uri.EscapeDataString(chatId);
        var url = $"{_wahaBaseUrl}/{SESSION}/chats/{chatIdEncoded}/messages?limit={limit}";
        var response = await _http.GetAsync(url);
        var result = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            return BadRequest(result);

        return Content(result, "application/json");
    }

    // ======================================
    // 🔵 LISTAR CONTATOS
    // ======================================
    [HttpGet("contatos")]
    public async Task<IActionResult> GetContatos([FromQuery] int limit = 500, [FromQuery] int offset = 0)
    {
        // ⚡ Constrói URL WAHA
        var url = $"{_wahaBaseUrl}/{SESSION}/chats/overview?limit={limit}&offset={offset}";

        try
        {
            // 🔹 Usa o HttpClient com a key embutida
            var response = await _http.GetAsync(url);
            var result = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine("❌ Erro GetContatos WAHA:");
                Console.WriteLine($"URL: {url}");
                Console.WriteLine($"StatusCode: {response.StatusCode}");
                Console.WriteLine($"Body: {result}");
                return BadRequest(result);
            }

            Console.WriteLine("✅ Contatos carregados com sucesso");
            return Content(result, "application/json");
        }
        catch (Exception ex)
        {
            Console.WriteLine("❌ Exceção GetContatos WAHA:");
            Console.WriteLine(ex);
            return StatusCode(500, ex.Message);
        }
    }

    // ======================================
    // 🔵 ENVIAR MENSAGEM PARA O WAHA
    // ======================================
    private async Task EnviarParaWaha(string chatId, string mensagem)
    {
        async Task<bool> TentarEnvio(string id)
        {
            var payload = new
            {
                session = SESSION,
                chatId = id,
                text = mensagem
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            // ✅ Usa o HttpClient com key já configurada
            var response = await _http.PostAsync($"{_wahaBaseUrl}/sendText", content);

            return response.IsSuccessStatusCode;
        }

        // 1️⃣ tenta com o chatId original
        if (await TentarEnvio(chatId))
            return;

        // 2️⃣ fallback automático
        if (chatId.EndsWith("@lid"))
        {
            var fallback = chatId.Replace("@lid", "@c.us");
            if (await TentarEnvio(fallback))
                return;
        }
        else if (chatId.EndsWith("@c.us"))
        {
            var fallback = chatId.Replace("@c.us", "@lid");
            if (await TentarEnvio(fallback))
                return;
        }

        // 3️⃣ erro definitivo
        throw new Exception($"Erro ao enviar mensagem WAHA para {chatId}");
    }



    // ======================================
    // 🔵 NORMALIZAR CHAT ID
    // ======================================
    private string ResolverChatIdParaEnvio(string chatId)
    {
        if (string.IsNullOrWhiteSpace(chatId))
            throw new Exception("ChatId inválido");

        // Grupo → não altera
        if (chatId.EndsWith("@g.us"))
            return chatId;

        // Contato lid → converte para envio
        if (chatId.EndsWith("@lid"))
            return chatId.Replace("@lid", "@c.us");

        // Contato normal
        if (chatId.EndsWith("@c.us"))
            return chatId;

        // Número puro
        if (chatId.All(char.IsDigit))
            return chatId + "@c.us";

        return chatId;
    }

    [HttpPost("clear-unread")]
    public async Task<IActionResult> ClearUnread([FromQuery] string chatId)
    {
        if (string.IsNullOrWhiteSpace(chatId))
            return BadRequest("chatId inválido");

        int userId = 1; // ⚠️ ID fixo para testes
        await _service.ClearUnreadAsync(userId, chatId);

        return Ok(new { success = true });
    }

    //[HttpPost("notify-signalr")]
    //public async Task<IActionResult> NotifySignalR([FromBody] WahaWebhookRoot data)
    //{
    //    if (data?.Payload == null)
    //        return Ok();

    //    try
    //    {
    //        var chatId = data.Payload.From;

    //        await _hub.Clients.All.SendAsync("NovaMensagemCliente", new
    //        {
    //            chatId = chatId,
    //            body = data.Payload.Body,
    //            fromMe = false,
    //            fromBot = true,
    //            hasMedia = data.Payload.HasMedia,
    //            media = data.Payload.Media,
    //            timestamp = data.Payload.Timestamp,
    //            incrementarNotificacao = false
    //        });

    //        Console.WriteLine("🔥 SIGNALR DISPARADO notify-signalr");
    //        return Ok();
    //    }
    //    catch (Exception ex)
    //    {
    //        Console.WriteLine("❌ ERRO notify-signalr:");
    //        Console.WriteLine(ex);
    //        return StatusCode(500);
    //    }
    //}

    [HttpPost("webhook")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Webhook([FromBody] WahaWebhookRoot data)
    {
        try
        {
            if (data?.Payload == null || data.Payload.FromMe)
                return Ok();

            // ======================================
            // 🔐 ANTI-REPLAY NGROK (mensagens antigas)
            // ======================================
            var agora = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            // Ignora mensagens mais antigas que 2 minutos
            if (data.Payload.Timestamp < agora - 120)
            {
                Console.WriteLine("⚠️ Webhook antigo ignorado (ngrok replay)");
                return Ok();
            }

            var chatId = data.Payload.From;
            var body = data.Payload.Body;

            int userId = 1; // ⚠️ ID fixo para testes

            // Incrementa notificações não lidas
            await _service.IncrementUnreadAsync(userId, chatId);

            // 🔥 Sincroniza em tempo real todos os navegadores
            await _hub.Clients.All.SendAsync("NovaMensagemCliente", new
            {
                chatId = chatId,
                body = body,
                fromMe = false,
                hasMedia = data.Payload.HasMedia,
                media = data.Payload.Media,
                timestamp = data.Payload.Timestamp, // 🔥 mantém timestamp real
                incrementarNotificacao = true
            });

            return Ok();
        }
        catch (Exception ex)
        {
            Console.WriteLine("❌ ERRO WEBHOOK:");
            Console.WriteLine(ex);
            return StatusCode(500);
        }
    }

    // ======================================
    // 🔵 ENVIAR MENSAGEM (API → WAHA → FRONT)
    // ======================================
    [HttpPost("enviar")]
    public async Task<IActionResult> EnviarMensagem([FromBody] EnviarMensagemDto dto)
    {
        // 1️⃣ Envia para o WhatsApp via WAHA
        await EnviarParaWaha(dto.ChatId, dto.Mensagem);

        // 2️⃣ Sincroniza em tempo real TODOS os navegadores
        await _hub.Clients.All.SendAsync("NovaMensagemCliente", new
        {
            chatId = dto.ChatId,
            body = dto.Mensagem,
            fromMe = true,
            hasMedia = false,
            media = (object?)null,
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            incrementarNotificacao = false // 🔥 importante!
        });

        return Ok(new { success = true });
    }

    [HttpGet("media")]
    public async Task<IActionResult> GetMedia([FromQuery] string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return BadRequest("URL inválida");

        var request = new HttpRequestMessage(HttpMethod.Get, url);

        // 🔥 Propaga Range (essencial)
        if (Request.Headers.ContainsKey("Range"))
        {
            request.Headers.TryAddWithoutValidation(
                "Range",
                Request.Headers["Range"].ToString()
            );
        }

        var response = await _http.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead
        );

        if (!response.IsSuccessStatusCode)
            return StatusCode((int)response.StatusCode);

        var contentType =
            response.Content.Headers.ContentType?.ToString()
            ?? "application/octet-stream";

        var stream = await response.Content.ReadAsStreamAsync();

        // 🔥 NÃO copie headers manualmente
        // 🔥 NÃO mexa no StatusCode
        // 🔥 NÃO force Content-Length

        return File(stream, contentType, enableRangeProcessing: true);
    }

    [HttpPost("enviar-imagem")]
    public async Task<IActionResult> EnviarImagem(
        [FromForm] string chatId,
        [FromForm] IFormFile imagem,
        [FromForm] string? legenda)
    {
        if (imagem == null || imagem.Length == 0)
            return BadRequest("Imagem inválida");

        if (imagem.Length > 5 * 1024 * 1024)
            return BadRequest("Imagem maior que 5MB");

        using var ms = new MemoryStream();
        await imagem.CopyToAsync(ms);

        var base64 = Convert.ToBase64String(ms.ToArray());
        var mime = imagem.ContentType;

        var chatFinal = chatId;
        Console.WriteLine($"CHAT ID FINAL: {chatFinal}");

        var payload = new
        {
            session = SESSION,
            chatId = chatFinal,
            file = new
            {
                data = base64
            },
            mimetype = imagem.ContentType, // ex: image/png
            caption = legenda
        };

        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _http.PostAsync(
            $"{_wahaBaseUrl}/sendImage",
            content
        );

        var wahaResponse = await response.Content.ReadAsStringAsync();

        Console.WriteLine("====== WAHA STATUS ======");
        Console.WriteLine(response.StatusCode);
        Console.WriteLine("====== WAHA BODY ======");
        Console.WriteLine(wahaResponse);
        Console.WriteLine("========================");

        return StatusCode((int)response.StatusCode, wahaResponse);

        return Ok();
    }

    [HttpPost("enviar-video")]
    public async Task<IActionResult> EnviarVideo(
    [FromForm] string chatId,
    [FromForm] IFormFile arquivo,
    [FromForm] string? legenda)
    {
        if (arquivo == null || arquivo.Length == 0)
            return BadRequest("Vídeo inválido");

        if (arquivo.Length > 20 * 1024 * 1024) // limite 20MB (ajuste se quiser)
            return BadRequest("Vídeo maior que 20MB");

        using var ms = new MemoryStream();
        await arquivo.CopyToAsync(ms);

        var base64 = Convert.ToBase64String(ms.ToArray());

        var payload = new
        {
            session = SESSION,
            chatId = chatId,
            file = new
            {
                data = base64
            },
            mimetype = arquivo.ContentType, // video/mp4
            caption = legenda
        };

        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _http.PostAsync(
            $"{_wahaBaseUrl}/sendVideo",
            content
        );

        var wahaResponse = await response.Content.ReadAsStringAsync();

        return StatusCode((int)response.StatusCode, wahaResponse);
    }

    [HttpPost("send-file")]
    public async Task<IActionResult> EnviarArquivo([FromBody] DocumentoDto dto)
    {
        var payload = new
        {
            session = SESSION,
            chatId = dto.ChatId,
            file = new
            {
                mimetype = "application/pdf",
                filename = dto.FileName,
                data = dto.Base64
            },
            caption = dto.Caption
        };

        var response = await _http.PostAsJsonAsync($"{_wahaBaseUrl}/sendFile", payload);
        var body = await response.Content.ReadAsStringAsync();
        return StatusCode((int)response.StatusCode, body);
    }

    private int GetUserId()
    {
        // Pega o Claim "sub" ou "userId" do usuário logado
        var claim = User.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == "userId");

        if (claim == null)
            throw new Exception("Usuário não autenticado");

        return int.Parse(claim.Value);
    }
}


// ======================================
// DTO
// ======================================

public class WahaPayload
{
    public string From { get; set; }
    public string Body { get; set; }
    public string Type { get; set; }
}


public class WahaMensagemDto
{
    public string ChatId { get; set; }
    public string Mensagem { get; set; }
}

public class WahaWebhookDto
{
    public string Event { get; set; }
    public string Session { get; set; }
    public WahaPayload Payload { get; set; }
}


public class WahaWebhookPayload
{
    public string From { get; set; }
    public bool FromMe { get; set; }
    public string? Body { get; set; }
    public bool HasMedia { get; set; }
    public WahaMediaData? Media { get; set; }
    public long Timestamp { get; set; }
}


public class WahaMensagemData
{
    public string ChatId { get; set; }
    public bool FromMe { get; set; }
    public string Body { get; set; }
    public bool HasMedia { get; set; }
    public WahaMediaData Media { get; set; }
    public long Timestamp { get; set; }
}

public class WahaMediaData
{
    public string Url { get; set; }
    public string Mimetype { get; set; }
}

public class EnviarMensagemDto
{
    public string ChatId { get; set; }
    public string Mensagem { get; set; }
}


public class WahaWebhookMessage
{
    public string ChatId { get; set; }
    public string From { get; set; }
    public bool FromMe { get; set; }
    public string Body { get; set; }
    public bool HasMedia { get; set; }
    public WahaMediaData? Media { get; set; }
    public long Timestamp { get; set; }
}

public class WahaWebhookRoot
{
    public string Event { get; set; }
    public string Session { get; set; }
    public WahaWebhookPayload Payload { get; set; }
}

public class DocumentoDto
{
    public string ChatId { get; set; }
    public string Base64 { get; set; }
    public string FileName { get; set; }
    public string Caption { get; set; }
}