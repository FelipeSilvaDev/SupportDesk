using System.ComponentModel.DataAnnotations;

namespace PimIVSupportDesk.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Categoria")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Descrição")]
        public string? Description { get; set; }

        // 👇 Novo campo: urgência padrão da categoria
        [Display(Name = "Urgência padrão")]
        public TicketUrgency DefaultUrgency { get; set; } = TicketUrgency.Media;
    }
}
