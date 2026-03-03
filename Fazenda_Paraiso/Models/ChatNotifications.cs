using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace Fazenda_Paraiso.Models;

[Table("ChatNotifications")]
public class ChatNotification
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int UserId { get; set; } // usuário logado

    [Required]
    [MaxLength(50)]
    public string ChatId { get; set; } // chatId ex: 553592344030@c.us

    [Required]
    public int UnreadCount { get; set; } = 0;

    [Required]
    public DateTime LastMessageAt { get; set; } = DateTime.UtcNow;
}