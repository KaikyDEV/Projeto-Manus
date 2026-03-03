using Fazenda_Paraiso.Models;
using Fazenda_Paraiso.Data;
using Microsoft.EntityFrameworkCore;

namespace Fazenda_Paraiso.Services;

public class ChatNotificationService
{
    private readonly AppDbContext _context;

    public ChatNotificationService(AppDbContext context)
    {
        _context = context;
    }

    // Incrementa contagem ou cria registro
    public async Task IncrementUnreadAsync(int userId, string chatId)
    {
        var normalizedChatId = NormalizeChatId(chatId);

        var notification = await _context.ChatNotifications
            .FirstOrDefaultAsync(n => n.UserId == userId && n.ChatId == normalizedChatId);

        if (notification != null)
        {
            notification.UnreadCount += 1;
            notification.LastMessageAt = DateTime.UtcNow;
        }
        else
        {
            notification = new ChatNotification
            {
                UserId = userId,
                ChatId = normalizedChatId,
                UnreadCount = 1,
                LastMessageAt = DateTime.UtcNow
            };
            _context.ChatNotifications.Add(notification);
        }

        await _context.SaveChangesAsync();
    }

    // Zera contagem de mensagens não lidas
    public async Task ClearUnreadAsync(int userId, string chatId)
    {
        var normalizedChatId = NormalizeChatId(chatId);

        var notification = await _context.ChatNotifications
            .FirstOrDefaultAsync(n => n.UserId == userId && n.ChatId == normalizedChatId);

        if (notification != null)
        {
            notification.UnreadCount = 0;
            notification.LastMessageAt = DateTime.UtcNow; // opcional, marca atualização
            await _context.SaveChangesAsync();
        }
        // Se não existir, não faz nada — evita erro 500
    }

    // Busca todas notificações não lidas
    public async Task<List<ChatNotification>> GetUnreadAsync(int userId)
    {
        return await _context.ChatNotifications
            .Where(n => n.UserId == userId && n.UnreadCount > 0)
            .OrderByDescending(n => n.LastMessageAt)
            .ToListAsync();
    }

    // Normaliza chatId para evitar problemas no banco
    private string NormalizeChatId(string chatId)
    {
        if (string.IsNullOrWhiteSpace(chatId))
            return string.Empty;

        return chatId.Replace("@c.us", "").Replace("@lid", "");
    }
}
