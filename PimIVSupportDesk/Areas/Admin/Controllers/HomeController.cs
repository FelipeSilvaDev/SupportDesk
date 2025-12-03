using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PimIVSupportDesk.Data;
using PimIVSupportDesk.Models;
using PimIVSupportDesk.Services;
using PimIVSupportDesk.ViewModels;

namespace PimIVSupportDesk.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Administrador,Tecnico")]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IGeminiService _geminiService;

        public HomeController(ApplicationDbContext context, IGeminiService geminiService)
        {
            _context = context;
            _geminiService = geminiService;
        }

        // Painel de suporte (cards)
        public async Task<IActionResult> Index()
        {
            var totalTickets = await _context.Tickets.CountAsync();
            var openTickets = await _context.Tickets
                .CountAsync(t => t.Status == TicketStatus.Aberto);
            var closedTickets = totalTickets - openTickets;

            var totalUsers = await _context.Users.CountAsync();
            var adminCount = await _context.Users
                .CountAsync(u => u.Role == UserRole.Administrador);

            var vm = new AdminDashboardViewModel
            {
                TotalTickets = totalTickets,
                OpenTickets = openTickets,
                ClosedTickets = closedTickets,
                TotalUsers = totalUsers,
                AdminCount = adminCount
            };

            return View(vm);
        }

        // ========== RESUMO IA DOS CHAMADOS (somente ADMIN) ==========

        [HttpGet]
        [Authorize(Roles = "Administrador")]
        public IActionResult ResumoIA()
        {
            // Tela com o formulário (período em dias + botão Gerar)
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> ResumoIA(int dias = 7)
        {
            var limite = DateTime.Now.AddDays(-dias);

            var tickets = await _context.Tickets
                .Include(t => t.Category)
                .Include(t => t.User)
                .Where(t => t.CreatedAt >= limite)
                .OrderByDescending(t => t.CreatedAt)
                .Take(100) // limite de segurança
                .ToListAsync();

            if (!tickets.Any())
            {
                ViewBag.Mensagem = $"Não há chamados nos últimos {dias} dias.";
                return View();
            }

            var sb = new StringBuilder();

            sb.AppendLine("Você é um assistente de gestão de suporte de TI.");
            sb.AppendLine($"Analise os seguintes chamados registrados nos últimos {dias} dias e gere um resumo gerencial em português do Brasil.");
            sb.AppendLine();
            sb.AppendLine("FORMATO OBRIGATÓRIO DA RESPOSTA (em Markdown):");
            sb.AppendLine("1. **Principais tipos de problema**");
            sb.AppendLine("   - Liste e descreva os tipos mais comuns de incidente.");
            sb.AppendLine("2. **Categorias mais afetadas**");
            sb.AppendLine("   - Quais categorias aparecem com maior frequência.");
            sb.AppendLine("3. **Análise geral**");
            sb.AppendLine("   - Comente padrões, causas prováveis e impactos.");
            sb.AppendLine("4. **Sugestões de melhoria**");
            sb.AppendLine("   - Sugestões práticas de melhoria para processos, documentação e equipe de suporte.");
            sb.AppendLine();
            sb.AppendLine("Use sempre essas 4 seções, nessa ordem, em texto corrido e organizado.");
            sb.AppendLine();
            sb.AppendLine("LISTA DE CHAMADOS:");
            sb.AppendLine();

            foreach (var t in tickets)
            {
                sb.AppendLine(
                    $"Título: {t.Title} | Categoria: {t.Category?.Name} | " +
                    $"Urgência: {t.Urgency} | Status: {t.Status} | Usuário: {t.User?.Name} | " +
                    $"Criado em: {t.CreatedAt:dd/MM/yyyy HH:mm}");
                sb.AppendLine($"Descrição: {t.Description}");
                sb.AppendLine("-----");
            }

            var prompt = sb.ToString();

            var resumo = await _geminiService.GerarResumoChamadosAsync(prompt);

            // Se a IA retornou algo, grava no histórico
            if (!string.IsNullOrWhiteSpace(resumo))
            {
                var report = new IaReport
                {
                    CreatedAt = DateTime.Now,
                    PeriodoDias = dias,
                    TicketsConsiderados = tickets.Count,
                    Conteudo = resumo
                };

                _context.IaReports.Add(report);
                await _context.SaveChangesAsync();
            }

            ViewBag.ResumoIA = resumo;
            ViewBag.QtdeChamados = tickets.Count;
            ViewBag.Dias = dias;

            return View();
        }

        // ========== HISTÓRICO DE RELATÓRIOS IA (somente ADMIN) ==========

        [HttpGet]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> HistoricoIA()
        {
            var reports = await _context.IaReports
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(reports);
        }

        [HttpGet]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> DetalheIA(int id)
        {
            var report = await _context.IaReports
                .FirstOrDefaultAsync(r => r.Id == id);

            if (report == null)
                return NotFound();

            return View(report);
        }
    }
}

