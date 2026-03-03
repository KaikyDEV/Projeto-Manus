using Fazenda_Paraiso.Models;
using System.Collections.Generic;

namespace Fazenda_Paraiso.ViewModels
{
    public class ReservaFormViewModel
    {
        public List<Reserva> Reservas { get; set; }
        public string TipoExperienciaFiltro { get; set; }
        public string Tipo { get; set; }
        public string PesquisaFiltro { get; set; }
        public string DataFiltro { get; set; }
        public int TotalPaginas { get; set; }
        public int PaginaAtual { get; set; }
        public int TotalReservas { get; set; }
        public int ReservasAtivas { get; set; }
        public int ReservasFinalizadas { get; set; }
        public int TotalAdultos { get; set; }
        public int TotalCriancas { get; set; }
        public int TotalBebes { get; set; }
    }
}
