using Fazenda_Paraiso.Data;
using Fazenda_Paraiso.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System;
using System.Linq;
using System.Text;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using ClosedXML.Excel;
using Fazenda_Paraiso.Services;
using Fazenda_Paraiso.Hubs;
using Microsoft.AspNetCore.SignalR;
using Fazenda_Paraiso.ViewModels;
using Fazenda_Paraiso.Helpers;

namespace Fazenda_Paraiso.Controllers
{
    [Authorize]
    public class ReservaController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ReservaService _reservaService;
        private readonly WahaService _wahaService;
        public ReservaController(AppDbContext context, ReservaService reservaService, WahaService wahaService)
        {
            _context = context;
            _reservaService = reservaService;
            _wahaService = wahaService;
        }

        public async Task<IActionResult> Form(string tipoExperiencia = "todos", string tipo = "todos", string pesquisa = "", string? data = null, int page = 1)
        {
            int pageSize = 10;

            var query = _context.Reservas
    .AsNoTracking()
    .Where(r =>
        r.Status == null ||
        (
            r.Status != ReservaStatus.Finalizado && r.Status != ReservaStatus.Encerrado
        )
    )
    .AsQueryable();

            query = query
    .OrderBy(r => r.DataCriacao)
    .ThenBy(r => r.HorarioChegada);

            if (!string.IsNullOrWhiteSpace(tipoExperiencia) && tipoExperiencia != "todos")
                query = query.Where(r => r.TipoExperiencia != null &&
                                         r.TipoExperiencia.ToLower() == tipoExperiencia.ToLower());


            if (!string.IsNullOrWhiteSpace(tipo) && tipo != "todos")
                query = query.Where(r => r.Tipo != null &&
                                         r.Tipo.ToLower() == tipo.ToLower());


            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                var termo = pesquisa.ToLower().Trim();
                query = query.Where(r => r.Nome != null && r.Nome.ToLower().Contains(termo));
            }


            DateTime parsedData;
            if (!string.IsNullOrWhiteSpace(data)
                && DateTime.TryParseExact(data, "yyyy-MM-dd",
                   CultureInfo.InvariantCulture, DateTimeStyles.None,
                   out parsedData))
            {
                query = query.Where(r => r.Data.Date == parsedData.Date);
                
            }
            else
            {
                
            }


            var estatisticas = await query
                .GroupBy(r => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Ativas = g.Count(r => r.Status == ReservaStatus.Ativo || r.Status == ReservaStatus.Confirmado),
                    Finalizadas = g.Count(r => r.Status == ReservaStatus.Finalizado || r.Status == ReservaStatus.Encerrado),
                    TotalAdultos = g.Sum(r => (int?)r.QuantidadeAdultos) ?? 0,
                    TotalCriancas = g.Sum(r => (int?)r.QuantidadeCriancas) ?? 0,
                    TotalBebes = g.Sum(r => (int?)r.QuantidadeBebes) ?? 0
                })
                .FirstOrDefaultAsync() ?? new { Total = 0, Ativas = 0, Finalizadas = 0, TotalAdultos = 0, TotalCriancas = 0, TotalBebes = 0 };


            var totalPaginas = (int)Math.Ceiling(estatisticas.Total / (double)pageSize);

            var reservasHoje = await query
                .OrderByDescending(r => r.Data)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();


            
            
            
            
            

            
            
            
            
            
            

            var viewModel = new ReservaFormViewModel
            {
                Reservas = reservasHoje,
                TipoExperienciaFiltro = tipoExperiencia,
                Tipo = tipo,
                PesquisaFiltro = pesquisa,
                DataFiltro = data,
                TotalPaginas = totalPaginas,
                PaginaAtual = page,
                TotalReservas = estatisticas.Total,
                ReservasAtivas = estatisticas.Ativas,
                ReservasFinalizadas = estatisticas.Finalizadas,
                TotalAdultos = estatisticas.TotalAdultos,
                TotalCriancas = estatisticas.TotalCriancas,
                TotalBebes = estatisticas.TotalBebes
            };

            return View(viewModel);

        }


        public IActionResult Index()
        {
            return RedirectToAction("Form");
        }

        [HttpGet]
        public IActionResult Chat()
        {
            ViewBag.HideFooter = true;
            return View("Chat");
        }

        [HttpGet]
        public IActionResult CreateManual()
        {
            return View("CreateM");
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateM(Reserva reserva)
        {
            if (!ModelState.IsValid)
                return View(reserva);

            string tipoExpNormalizado = TextoHelper.Normalizar(reserva.TipoExperiencia);

            bool diaEncerrado = await _context.DiasEncerrados.AnyAsync(d =>
                d.Data.Date == reserva.Data.Date &&
                d.TipoExperiencia == tipoExpNormalizado
            );

            if (reserva.Data == default)
            {
                ModelState.AddModelError(nameof(reserva.Data), "Data inválida.");
                return View(reserva);
            }

            if (reserva.Data.Date < DateTime.Today)
            {
                ModelState.AddModelError(nameof(reserva.Data), "Não é permitido criar reservas para datas passadas.");
                return View(reserva);
            }


            if (diaEncerrado)
            {
                TempData["MensagemErro"] = $"Não é possível criar reservas para {reserva.Data:yyyy-MM-dd}, dia encerrado.";
                return View(reserva);
            }

            var result = await _reservaService.CriarReservaAsync(reserva);

            if (!result.ok)
            {
                TempData["MensagemErro"] = result.message;
                return View(reserva);
            }

            if (result.reserva.Status == ReservaStatus.Fila)
                TempData["MensagemAviso"] = result.message;
            else
                TempData["MensagemSucesso"] = result.message;

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            var reserva = _context.Reservas.Find(id);
            if (reserva == null)
                return NotFound();

            _context.Reservas.Remove(reserva);
            _context.SaveChanges();

            return RedirectToAction("Form");
        }
        [HttpGet]
        public IActionResult ExportarExcel(
            string tipo = "todos",
            string tipoExperiencia = "todos",
            string pesquisa = "",
            string? data = null
        )
        {
            var query = _context.Reservas
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(tipo) && tipo != "todos")
                query = query.Where(r => r.Tipo != null && r.Tipo.ToLower() == tipo.ToLower());

            if (!string.IsNullOrWhiteSpace(tipoExperiencia) && tipoExperiencia != "todos")
                query = query.Where(r => r.TipoExperiencia != null && r.TipoExperiencia.ToLower() == tipoExperiencia.ToLower());

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                var termo = pesquisa.ToLower().Trim();
                query = query.Where(r => r.Nome != null && r.Nome.ToLower().Contains(termo));
            }

            if (!string.IsNullOrWhiteSpace(data) &&
                DateTime.TryParse(data, out var dataFiltro))
            {
                query = query.Where(r => r.Data.Date == dataFiltro.Date);
            }

            var reservas = query
                .OrderBy(r => r.Data)
                .ThenBy(r => r.HorarioChegada)
                .ToList();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Reservas");
                var currentRow = 1;

                // Cabeçalho
                worksheet.Cell(currentRow, 1).Value = "Data";
                worksheet.Cell(currentRow, 2).Value = "Nome";
                worksheet.Cell(currentRow, 3).Value = "Email";
                worksheet.Cell(currentRow, 4).Value = "Adultos";
                worksheet.Cell(currentRow, 5).Value = "Crianças";
                worksheet.Cell(currentRow, 6).Value = "Bebês";
                worksheet.Cell(currentRow, 7).Value = "Telefone";
                worksheet.Cell(currentRow, 8).Value = "Observação";
                worksheet.Cell(currentRow, 9).Value = "Status";
                worksheet.Cell(currentRow, 10).Value = "Horário Chegada";

                // Dados
                foreach (var r in reservas)
                {
                    currentRow++;
                    worksheet.Cell(currentRow, 1).Value = r.Data.ToString("dd/MM/yyyy");
                    worksheet.Cell(currentRow, 2).Value = r.Nome;
                    worksheet.Cell(currentRow, 3).Value = r.Email;
                    worksheet.Cell(currentRow, 4).Value = r.QuantidadeAdultos;
                    worksheet.Cell(currentRow, 5).Value = r.QuantidadeCriancas;
                    worksheet.Cell(currentRow, 6).Value = r.QuantidadeBebes;
                    worksheet.Cell(currentRow, 7).Value = r.Telefone;
                    worksheet.Cell(currentRow, 8).Value = r.Observacao;
                    worksheet.Cell(currentRow, 9).Value = r.Status.ToString();
                    worksheet.Cell(currentRow, 10).Value = r.HorarioChegada.ToString();
                }

                using (var stream = new System.IO.MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    return File(
                        content,
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        "reservas.xlsx"
                    );
                }
            }
        }

        [HttpGet]
        public async Task<IActionResult> Editar(int id)
        {
            var reserva = await _context.Reservas.FindAsync(id);
            if (reserva == null)
                return NotFound();

            return View("Editar", reserva);
        }

        [HttpPost]
        public async Task<IActionResult> Editar([FromBody] ReservaEditViewModel model)
        {
            if (model == null)
                return BadRequest(new { sucesso = false, message = "Dados inválidos." });

            if (!int.TryParse(model.Id, out int reservaId))
                return BadRequest(new { sucesso = false, message = "Id inválido." });

            var reserva = await _context.Reservas.FindAsync(reservaId);
            if (reserva == null)
                return NotFound(new { sucesso = false, message = "Reserva não encontrada." });

            try
            {
                reserva.Nome = model.Nome;
                reserva.Telefone = model.Telefone;
                reserva.Status = model.Status;
                reserva.Data = model.Data;
                reserva.HorarioChegada = model.HorarioChegada;
                reserva.Tipo = model.Tipo;
                reserva.QuantidadeAdultos = model.QuantidadeAdultos;
                reserva.QuantidadeCriancas = model.QuantidadeCriancas;
                reserva.QuantidadeBebes = model.QuantidadeBebes;
                reserva.TipoExperiencia = model.TipoExperiencia;
                reserva.Calcao = model.Calcao;
                reserva.Observacao = model.Observacao;


                _context.Reservas.Update(reserva);
                await _context.SaveChangesAsync();

                return Ok(new { sucesso = true, message = "Reserva atualizada com sucesso!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { sucesso = false, message = ex.Message });
            }
        }


        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Finalizadas(string? pesquisa = null, int page = 1)
        {
            const int pageSize = 10;

            var query = _context.Reservas
                .Where(r =>
                    r.Status == ReservaStatus.Finalizado
                )
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                string termo = pesquisa.Trim().ToLower();
                query = query.Where(r =>
                    r.Nome != null &&
                    r.Nome.ToLower().Contains(termo)
                );
            }

            var totalRegistros = await query.CountAsync();

            var reservasFinalizadas = await query
                .OrderByDescending(r => r.Data)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.PesquisaFiltro = pesquisa ?? "";
            ViewBag.Page = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalRegistros / (double)pageSize);

            return View("Finalizadas", reservasFinalizadas);
        }

        [HttpGet]
        [Authorize]
        public async Task<JsonResult> BuscarFinalizadas(string? termo = null, string? data = null)
        {
            termo = termo?.Trim().ToLower() ?? "";

            var query = _context.Reservas
                .Where(r => r.Status == ReservaStatus.Finalizado);

            if (!string.IsNullOrEmpty(termo))
                query = query.Where(r => r.Nome != null && r.Nome.ToLower().Contains(termo));

            if (!string.IsNullOrEmpty(data) && DateTime.TryParse(data, out var dataFiltro))
                query = query.Where(r => r.Data.Date == dataFiltro.Date);

            var reservas = await query
                .OrderByDescending(r => r.Data)
                .Select(r => new
                {
                    r.Id,
                    Data = r.Data.ToString("dd/MM/yyyy"),
                    r.HorarioChegada,
                    r.Tipo,
                    r.QuantidadeAdultos,
                    r.QuantidadeCriancas,
                    r.QuantidadeBebes,
                    r.Nome,
                    r.Telefone,
                    r.Status,
                    r.TipoExperiencia,
                    r.Calcao,
                    r.Observacao,
                    DataCriacao = r.DataCriacao.ToString("dd/MM/yyyy HH:mm")
                })
                .ToListAsync();

            return Json(reservas);
        }


        public class ReservaEditViewModel
        {
            public string Id { get; set; } = "";
            public string Nome { get; set; } = "";
            public string Telefone { get; set; } = "";
            public string Status { get; set; } = "";
            public DateTime Data { get; set; }
            public TimeOnly HorarioChegada { get; set; }
            public string Tipo { get; set; } = "";
            public int QuantidadeAdultos { get; set; }
            public int QuantidadeCriancas { get; set; }
            public int QuantidadeBebes { get; set; }
            public string TipoExperiencia { get; set; } = "";
            public float Calcao { get; set; }
            public string Observacao { get; set; } = "";
        }
    }
}
