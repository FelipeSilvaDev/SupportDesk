using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PimIVSupportDesk.Data;
using PimIVSupportDesk.Models;
using PimIVSupportDesk.ViewModels;

namespace PimIVSupportDesk.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        private int GetCurrentUserId()
        {
            var id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.Parse(id!);
        }

        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            bool isTecnicoOuAdmin =
                role == UserRole.Tecnico.ToString() ||
                role == UserRole.Administrador.ToString();

            IQueryable<Ticket> query;

            if (isTecnicoOuAdmin)
            {
                // Técnico/Admin enxergam todos os chamados
                query = _context.Tickets
                    .Include(t => t.Category)
                    .Include(t => t.User);
            }
            else
            {
                // Colaborador enxergar só os próprios
                query = _context.Tickets
                    .Include(t => t.Category)
                    .Include(t => t.User)
                    .Where(t => t.UserId == userId);
            }

            var total = await query.CountAsync();
            var abertos = await query.CountAsync(t => t.Status == TicketStatus.Aberto);
            var outros = total - abertos;

            var recentes = await query
                .OrderByDescending(t => t.CreatedAt)
                .Take(5)
                .ToListAsync();

            var vm = new DashboardViewModel
            {
                TotalTickets = total,
                OpenTickets = abertos,
                OtherTickets = outros,
                RecentTickets = recentes
            };

            return View(vm);
        }
    }
}
