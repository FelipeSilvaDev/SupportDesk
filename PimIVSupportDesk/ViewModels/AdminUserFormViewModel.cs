using System.ComponentModel.DataAnnotations;
using PimIVSupportDesk.Models;

namespace PimIVSupportDesk.ViewModels
{
    public class AdminUserFormViewModel
    {
        public int? Id { get; set; }

        [Required]
        [Display(Name = "Nome")]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Matrícula")]
        public string? Matricula { get; set; }

        [Display(Name = "Setor")]
        public string? Setor { get; set; }

        [Required]
        [Display(Name = "Perfil")]
        public UserRole Role { get; set; } = UserRole.Colaborador;

        [Display(Name = "Senha (apenas para criação)")]
        [DataType(DataType.Password)]
        public string? Password { get; set; }
    }
}
