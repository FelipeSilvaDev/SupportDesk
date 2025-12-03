using System;
using System.ComponentModel.DataAnnotations;

namespace PimIVSupportDesk.Models
{
    public class Ticket
    {
        public int Id { get; set; }

        [Required, StringLength(120)]
        [Display(Name = "Título")]
        public string Title { get; set; } = string.Empty;

        [Required, StringLength(1000)]
        [Display(Name = "Descrição")]
        public string Description { get; set; } = string.Empty;

        [Display(Name = "Categoria")]
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        [Display(Name = "Urgência")]
        public TicketUrgency Urgency { get; set; }

        [Display(Name = "Status")]
        public TicketStatus Status { get; set; } = TicketStatus.Aberto;

        [Display(Name = "Data de abertura")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Display(Name = "Última atualização")]
        public DateTime? UpdatedAt { get; set; }

        [Display(Name = "Usuário")]
        public int UserId { get; set; }
        public ApplicationUser? User { get; set; }

        [Display(Name = "Técnico responsável")]
        public int? TechnicianId { get; set; }
        public ApplicationUser? Technician { get; set; }

        [Display(Name = "Sugestão da IA")]
        public string? AiSuggestion { get; set; }
    }
}
