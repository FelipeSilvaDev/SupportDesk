using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace PimIVSupportDesk.Models
{
    public class ApplicationUser
    {
        public int Id { get; set; }

        [Required, StringLength(120)]
        [Display(Name = "Nome")]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(120)]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(20)]
        [Display(Name = "Matrícula")]
        public string Matricula { get; set; } = string.Empty;

        [Required, StringLength(80)]
        [Display(Name = "Setor")]
        public string Setor { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Display(Name = "Perfil")]
        public UserRole Role { get; set; } = UserRole.Colaborador;

        [Display(Name = "Aceitou LGPD?")]
        public bool ConsentLgpd { get; set; }

        [Display(Name = "Data do consentimento")]
        public DateTime? ConsentDate { get; set; }

        public ICollection<Ticket>? TicketsAbertos { get; set; }
        public ICollection<Ticket>? TicketsAtribuidos { get; set; }
    }
}
