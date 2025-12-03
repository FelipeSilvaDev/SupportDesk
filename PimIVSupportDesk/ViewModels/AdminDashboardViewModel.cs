using PimIVSupportDesk.Models;

namespace PimIVSupportDesk.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalTickets { get; set; }
        public int OpenTickets { get; set; }
        public int ClosedTickets { get; set; }
        public int TotalUsers { get; set; }
        public int AdminCount { get; set; }
    }
}
