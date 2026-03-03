using Fazenda_Paraiso.Services;
using Microsoft.AspNetCore.SignalR;

namespace Fazenda_Paraiso.Hubs
{
    public class AtendimentoHub : Hub
    {
        private static Dictionary<string, string> Conexoes = new();
        private readonly ChatNotificationService _notificationService;


        public AtendimentoHub(ChatNotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        public async Task NovaMensagem(string chatId, int userId, string texto)
        {
            // 1️⃣ Incrementa no banco
            await _notificationService.IncrementUnreadAsync(userId, chatId);

            // 2️⃣ Envia para o frontend (grupo SignalR do usuário)
            await Clients.User(userId.ToString())
                .SendAsync("NovaMensagemCliente", new { chatId, body = texto });
        }

        public async Task AbrirChat(string chatId, int userId)
        {
            // Zera notificações ao abrir
            await _notificationService.ClearUnreadAsync(userId, chatId);
        }

    public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var entry = Conexoes.FirstOrDefault(x => x.Value == Context.ConnectionId);
            if (!string.IsNullOrEmpty(entry.Key))
                Conexoes.Remove(entry.Key);

            await base.OnDisconnectedAsync(exception);
        }

        // Operador entra no atendimento
        public async Task RegistrarAtendimento(string phone)
        {
            Conexoes[phone] = Context.ConnectionId;
            await Groups.AddToGroupAsync(Context.ConnectionId, phone);
        }

        // Envio direto para um atendente específico
        public async Task EnviarMensagem(string phone, string mensagem)
        {
            if (Conexoes.TryGetValue(phone, out var connectionId))
            {
                await Clients.Client(connectionId).SendAsync(
                    "NovaMensagemCliente",
                    new
                    {
                        chatId = phone,
                        body = mensagem,
                        from = "cliente",
                        timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                    }
                );
            }
        }

        // Broadcast para todos (webhook WAHA)
        public async Task BroadcastMensagem(string phone, string mensagem)
        {
            await Clients.All.SendAsync(
                "NovaMensagemCliente",
                new
                {
                    chatId = phone,
                    body = mensagem,
                    from = "cliente",
                    timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                }
            );
        }
    }
}
