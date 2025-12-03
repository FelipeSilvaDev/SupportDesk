using System;

namespace PimIVSupportDesk.Models
{
    public class IaReport
    {
        public int Id { get; set; }

        public DateTime CreatedAt { get; set; }

        // Período em dias usado no relatório
        public int PeriodoDias { get; set; }

        // Quantos tickets foram considerados
        public int TicketsConsiderados { get; set; }

        // Texto gerado pela IA
        public string Conteudo { get; set; } = string.Empty;
    }
}

