using Fazenda_Paraiso.Models;

namespace Fazenda_Paraiso.ViewModels;

public class AtendimentoHumanoPaginadoViewModel
{
    public IEnumerable<AtendimentoHumano> Itens { get; set; }
    public int PaginaAtual { get; set; }
    public int TotalPaginas { get; set; }
    public string? NomePesquisa { get; set; }

    public bool TemPaginaAnterior => PaginaAtual > 1;
    public bool TemProximaPagina => PaginaAtual < TotalPaginas;
}
