namespace Fazenda_Paraiso.Models
{
    public class Reserva
    {
        public int Id { get; set; }
        public DateTime Data { get; set; }
        public TimeOnly HorarioChegada { get; set; }
        public string? Tipo { get; set; } 
        public int QuantidadeAdultos { get; set; }
        public int QuantidadeCriancas { get; set; }
        public int QuantidadeBebes { get; set; }
        public string? Nome { get; set; }
        public string? Telefone { get; set; }
        public ReservaStatus? Status { get; set; }
        public string? TipoExperiencia { get; set; }
        public float? Calcao { get; set; }
        public string? Email { get; set; }
        public string? Observacao { get; set; }
        public DateTime DataCriacao { get; set; } = DateTime.Now;

    }
}
