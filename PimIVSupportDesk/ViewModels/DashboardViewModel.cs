using System.Collections.Generic;
using PimIVSupportDesk.Models;

namespace PimIVSupportDesk.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalTickets { get; set; }
        public int OpenTickets { get; set; }
        public int OtherTickets { get; set; }

        public List<Ticket> RecentTickets { get; set; } = new();
    }
}

