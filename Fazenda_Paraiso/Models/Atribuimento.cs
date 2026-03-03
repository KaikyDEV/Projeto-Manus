namespace Fazenda_Paraiso.Models;

public class Atribuimento
{
    public int Id { get; set; }

    // Chat canônico
    public string ChatId { get; set; } = null!;

    // FK do Identity
    public string UsuarioId { get; set; } = null!;
    public ApplicationUser Usuario { get; set; } = null!;

    public DateTime AtribuidoEm { get; set; }
    public bool Ativo { get; set; }
}
