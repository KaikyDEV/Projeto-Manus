using System.ComponentModel.DataAnnotations;

namespace Fazenda_Paraiso.Models;

public class AtendimentoHumano
{
    [Key]
    public int Id { get; set; }

    [Required]
    public string? NumeroUsuario { get; set; }  

    [Required]
    public string? NomeOuPushName { get; set; }
    
    [Required]
    public string? MensagemOriginal { get; set; } 

    public DateTime DataSolicitacao { get; set; } = DateTime.Now;

    public bool Resolvido { get; set; } = false;

}
