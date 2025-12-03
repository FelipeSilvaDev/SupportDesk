using System.ComponentModel.DataAnnotations;

namespace PimIVSupportDesk.Models
{
    public enum TicketUrgency
    {
        [Display(Name = "Baixa")]
        Baixa = 0,

        [Display(Name = "Média")]
        Media = 1,

        [Display(Name = "Alta")]
        Alta = 2,

        [Display(Name = "Crítica")]
        Critica = 3
    }
}
