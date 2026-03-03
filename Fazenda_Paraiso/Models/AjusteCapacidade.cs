namespace Fazenda_Paraiso.Models;

public class AjusteCapacidade
{
    public int Id { get; set; }

    public DateTime Data { get; set; }

    public string? Tipo { get; set; }

    public string? TipoExperiencia { get; set; }

    public int LimiteExtra { get; set; }

    public DateTime DataCriacao { get; set; } = DateTime.Now;
}
