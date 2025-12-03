using System;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PimIVSupportDesk.Data;
using PimIVSupportDesk.Models;
using PimIVSupportDesk.Services;

namespace PimIVSupportDesk.Controllers
{
    [Authorize]
    public class TicketsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IGeminiService _geminiService;

        public TicketsController(ApplicationDbContext context, IGeminiService geminiService)
        {
            _context = context;
            _geminiService = geminiService;
        }

        [Authorize]
        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            var query = _context.Tickets
                .Include(t => t.Category)
                .Include(t => t.User)
                .AsQueryable();

            // Colaborador vê só os próprios chamados.
            // Técnico e Administrador veem todos.
            if (role == UserRole.Colaborador.ToString())
            {
                query = query.Where(t => t.UserId == userId);
            }

            var tickets = await query
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            return View(tickets);
        }

        public async Task<IActionResult> Details(int id)
        {
            var userId = GetCurrentUserId();
            var isPrivilegiado =
                User.IsInRole(UserRole.Administrador.ToString()) ||
                User.IsInRole(UserRole.Tecnico.ToString());

            var query = _context.Tickets
                .Include(t => t.Category)
                .Include(t => t.User)
                .AsQueryable();

            if (!isPrivilegiado)
            {
                query = query.Where(t => t.UserId == userId);
            }

            var ticket = await query.FirstOrDefaultAsync(t => t.Id == id);

            if (ticket == null)
            {
                return NotFound();
            }

            return View(ticket);
        }

        public IActionResult Create()
        {
            ViewBag.Categories = _context.Categories.OrderBy(c => c.Name).ToList();
            return View(new Ticket());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Ticket ticket)
        {
            var userId = GetCurrentUserId();

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = _context.Categories.OrderBy(c => c.Name).ToList();
                return View(ticket);
            }

            ticket.UserId = userId;
            ticket.Status = TicketStatus.Aberto;
            ticket.CreatedAt = DateTime.Now;

            // 1) Salva o chamado
            _context.Tickets.Add(ticket);
            await _context.SaveChangesAsync();   // aqui o ticket.Id já é preenchido

            // 2) Chama a IA e grava a sugestão
            try
            {
                ticket.Category = await _context.Categories.FindAsync(ticket.CategoryId);
                var suggestion = await _geminiService.GerarSugestaoAsync(ticket);

                if (!string.IsNullOrWhiteSpace(suggestion))
                {
                    ticket.AiSuggestion = suggestion;
                    _context.Tickets.Update(ticket);
                    await _context.SaveChangesAsync();
                }
            }
            catch
            {
                // Se der erro na IA, segue a vida com o chamado aberto
            }

            // 3) Redireciona para a "tela de chat" desse chamado
            return RedirectToAction("Chat", new { id = ticket.Id });
        }



        public async Task<IActionResult> Edit(int id)
        {
            var userId = GetCurrentUserId();
            var isPrivilegiado =
                User.IsInRole(UserRole.Administrador.ToString()) ||
                User.IsInRole(UserRole.Tecnico.ToString());

            var query = _context.Tickets.AsQueryable();

            if (!isPrivilegiado)
            {
                query = query.Where(t => t.UserId == userId);
            }

            var ticket = await query.FirstOrDefaultAsync(t => t.Id == id);

            if (ticket == null)
            {
                return NotFound();
            }

            ViewBag.Categories = _context.Categories.OrderBy(c => c.Name).ToList();
            return View(ticket);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Ticket ticket)
        {
            var userId = GetCurrentUserId();
            if (id != ticket.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = _context.Categories.OrderBy(c => c.Name).ToList();
                return View(ticket);
            }

            var existing = await _context.Tickets
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

            if (existing == null)
            {
                return NotFound();
            }

            var isSuporte =
                User.IsInRole(UserRole.Administrador.ToString()) ||
                User.IsInRole(UserRole.Tecnico.ToString());

            existing.Title = ticket.Title;
            existing.Description = ticket.Description;
            existing.CategoryId = ticket.CategoryId;

            //  Só técnico/admin podem alterar a urgência
            if (isSuporte)
            {
                existing.Urgency = ticket.Urgency;
            }

            existing.Status = ticket.Status;
            existing.UpdatedAt = DateTime.Now;

            _context.Tickets.Update(existing);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var userId = GetCurrentUserId();
            var isPrivilegiado =
                User.IsInRole(UserRole.Administrador.ToString()) ||
                User.IsInRole(UserRole.Tecnico.ToString());

            var query = _context.Tickets
                .Include(t => t.Category)
                .AsQueryable();

            if (!isPrivilegiado)
            {
                query = query.Where(t => t.UserId == userId);
            }

            var ticket = await query.FirstOrDefaultAsync(t => t.Id == id);

            if (ticket == null)
            {
                return NotFound();
            }

            return View(ticket);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = GetCurrentUserId();
            var isPrivilegiado =
                User.IsInRole(UserRole.Administrador.ToString()) ||
                User.IsInRole(UserRole.Tecnico.ToString());

            var query = _context.Tickets.AsQueryable();

            if (!isPrivilegiado)
            {
                query = query.Where(t => t.UserId == userId);
            }

            var ticket = await query.FirstOrDefaultAsync(t => t.Id == id);

            if (ticket != null)
            {
                _context.Tickets.Remove(ticket);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private int GetCurrentUserId()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.Parse(userIdStr!);
        }

        [Authorize]
        public async Task<IActionResult> Chat(int id)
        {
            var userId = GetCurrentUserId();
            var isPrivilegiado =
                User.IsInRole(UserRole.Administrador.ToString()) ||
                User.IsInRole(UserRole.Tecnico.ToString());

            var query = _context.Tickets
                .Include(t => t.Category)
                .Include(t => t.User)
                .AsQueryable();

            if (!isPrivilegiado)
            {
                query = query.Where(t => t.UserId == userId);
            }

            var ticket = await query.FirstOrDefaultAsync(t => t.Id == id);

            if (ticket == null)
            {
                return NotFound();
            }

            // 🔹 Se estiver Aberto, muda automaticamente para EmAndamento
            if (ticket.Status == TicketStatus.Aberto)
            {
                ticket.Status = TicketStatus.EmAndamento; // ajuste o nome se for outro
                ticket.UpdatedAt = DateTime.Now;

                _context.Tickets.Update(ticket);
                await _context.SaveChangesAsync();
            }

            return View(ticket);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Chat(int id, string mensagem)
        {
            var userId = GetCurrentUserId();
            var isPrivilegiado =
                User.IsInRole(UserRole.Administrador.ToString()) ||
                User.IsInRole(UserRole.Tecnico.ToString());

            var query = _context.Tickets
                .Include(t => t.Category)
                .Include(t => t.User)
                .AsQueryable();

            // Colaborador só pode conversar em chamados dele
            if (!isPrivilegiado)
            {
                query = query.Where(t => t.UserId == userId);
            }

            var ticket = await query.FirstOrDefaultAsync(t => t.Id == id);

            if (ticket == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(mensagem))
            {
                // nada digitado, só volta a tela
                return View(ticket);
            }

            string? resposta = null;

            try
            {
                // conversa contínua: usa tudo que já está em AiSuggestion como histórico
                resposta = await _geminiService.ContinuarConversaAsync(
                    ticket,
                    mensagem,
                    ticket.AiSuggestion);

                if (!string.IsNullOrWhiteSpace(resposta))
                {
                    var sb = new StringBuilder();

                    if (!string.IsNullOrWhiteSpace(ticket.AiSuggestion))
                    {
                        sb.AppendLine(ticket.AiSuggestion);
                        sb.AppendLine();
                    }

                    sb.AppendLine("-----");
                    sb.AppendLine("Usuário:");
                    sb.AppendLine(mensagem);
                    sb.AppendLine();
                    sb.AppendLine("Assistente IA:");
                    sb.AppendLine(resposta);

                    ticket.AiSuggestion = sb.ToString();

                    _context.Tickets.Update(ticket);
                    await _context.SaveChangesAsync();
                }
            }
            catch
            {
                // se der erro na IA, resposta fica null
            }

            // passa a última pergunta/resposta pra view mostrar em destaque
            ViewBag.UltimaPergunta = mensagem;
            ViewBag.UltimaResposta = resposta;

            return View(ticket);
        }

        [Authorize(Roles = "Tecnico,Administrador")]
        public async Task<IActionResult> Fila(string? urgencia = null)
        {
            var query = _context.Tickets
                .Include(t => t.Category)
                .Include(t => t.User)
                .Where(t => t.Status == TicketStatus.Aberto
                         || t.Status == TicketStatus.EmAndamento); // 👈 só o que ainda está em atendimento

            if (!string.IsNullOrWhiteSpace(urgencia))
            {
                query = query.Where(t => t.Urgency.ToString() == urgencia);
            }

            var tickets = await query
                .OrderByDescending(t => t.Urgency) // mais urgente primeiro
                .ThenBy(t => t.CreatedAt)         // mais antigo primeiro
                .ToListAsync();

            ViewBag.UrgenciaSelecionada = urgencia;

            return View(tickets);
        }

        [Authorize(Roles = "Tecnico,Administrador")]
        public async Task<IActionResult> Recentes(int? categoriaId, TicketStatus? status)
        {
            var query = _context.Tickets
                .Include(t => t.Category)
                .Include(t => t.User)
                .AsQueryable();

            // Filtro por categoria
            if (categoriaId.HasValue)
            {
                query = query.Where(t => t.CategoryId == categoriaId.Value);
            }

            // Filtro por status
            if (status.HasValue)
            {
                query = query.Where(t => t.Status == status.Value);
            }

            var tickets = await query
                .OrderByDescending(t => t.CreatedAt)
                .Take(100) // pega até 100 mais recentes
                .ToListAsync();

            // lista de categorias para o dropdown
            ViewBag.Categories = await _context.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.CategoriaSelecionada = categoriaId;
            ViewBag.StatusSelecionado = status;

            return View(tickets);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Tecnico,Administrador")]
        public async Task<IActionResult> Encerrar(int id)
        {
            var userId = GetCurrentUserId();
            var isPrivilegiado =
                User.IsInRole(UserRole.Administrador.ToString()) ||
                User.IsInRole(UserRole.Tecnico.ToString());

            var query = _context.Tickets.AsQueryable();

            // técnico/admin podem ver tudo; se quiser, pode até tirar esse if
            if (!isPrivilegiado)
            {
                query = query.Where(t => t.UserId == userId);
            }

            var ticket = await query.FirstOrDefaultAsync(t => t.Id == id);

            if (ticket == null)
            {
                return NotFound();
            }

            ticket.Status = TicketStatus.Resolvido;   // ajuste o nome do enum se for outro
            ticket.UpdatedAt = DateTime.Now;

            _context.Tickets.Update(ticket);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Chat), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Cancelar(int id)
        {
            var userId = GetCurrentUserId();
            var isPrivilegiado =
                User.IsInRole(UserRole.Administrador.ToString()) ||
                User.IsInRole(UserRole.Tecnico.ToString());

            var query = _context.Tickets.AsQueryable();

            if (!isPrivilegiado)
            {
                query = query.Where(t => t.UserId == userId);
            }

            var ticket = await query.FirstOrDefaultAsync(t => t.Id == id);

            if (ticket == null)
            {
                return NotFound();
            }

            ticket.Status = TicketStatus.Cancelado; // ajuste o nome se for outro
            ticket.UpdatedAt = DateTime.Now;

            _context.Tickets.Update(ticket);
            await _context.SaveChangesAsync();

            // depois de cancelar, faz sentido voltar pra lista
            return RedirectToAction(nameof(Index));
        }
    }
}
