using System.Linq;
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
    [Authorize(Roles = "Administrador")]
    public class UsersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // LISTA / PAINEL
        public async Task<IActionResult> Index()
        {
            var users = await _context.Users
                .OrderBy(u => u.Name)
                .ToListAsync();

            return View(users);
        }

        // CRIAR
        [HttpGet]
        public IActionResult Create()
        {
            var vm = new AdminUserFormViewModel();
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminUserFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var emailExists = await _context.Users
                .AnyAsync(u => u.Email == model.Email);

            if (emailExists)
            {
                ModelState.AddModelError(nameof(model.Email), "Já existe um usuário com esse e-mail.");
                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.Password))
            {
                ModelState.AddModelError(nameof(model.Password), "Informe uma senha para o novo usuário.");
                return View(model);
            }

            var user = new ApplicationUser
            {
                Name = model.Name,
                Email = model.Email,
                Matricula = model.Matricula,
                Setor = model.Setor,
                Role = model.Role,
                ConsentLgpd = true,
                ConsentDate = System.DateTime.Now,
                PasswordHash = PasswordHasher.HashPassword(model.Password)
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // EDITAR (trocar dados + perfil)
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null)
            {
                return NotFound();
            }

            var vm = new AdminUserFormViewModel
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Matricula = user.Matricula,
                Setor = user.Setor,
                Role = user.Role
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AdminUserFormViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null)
            {
                return NotFound();
            }

            // Se quiser impedir que o admin edite ele mesmo para "deslogar", dá pra colocar regra aqui.
            user.Name = model.Name;
            user.Email = model.Email;
            user.Matricula = model.Matricula;
            user.Setor = model.Setor;
            user.Role = model.Role; // 👈 aqui troca entre Colaborador / Tecnico / Administrador

            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // EXCLUIR
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null)
            {
                return NotFound();
            }

            var ticketCount = await _context.Tickets.CountAsync(t => t.UserId == id);
            ViewBag.TicketCount = ticketCount;

            return View(user);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null)
            {
                return NotFound();
            }

            // 🔹 Verifica se existem chamados associados a esse usuário
            var hasTickets = await _context.Tickets.AnyAsync(t => t.UserId == id);

            if (hasTickets)
            {
                // Não deixa excluir, guarda mensagem e volta para a tela de confirmação
                TempData["UserDeleteError"] = "Não é possível excluir este usuário, pois ele possui chamados registrados no sistema.";
                return RedirectToAction(nameof(Delete), new { id });
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
