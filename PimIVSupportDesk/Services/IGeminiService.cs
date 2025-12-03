using System.Threading;
using System.Threading.Tasks;
using PimIVSupportDesk.Models;

namespace PimIVSupportDesk.Services
{
    public interface IGeminiService
    {
        Task<string?> GerarSugestaoAsync(
            Ticket ticket,
            CancellationToken cancellationToken = default);

        Task<string?> ContinuarConversaAsync(
            Ticket ticket,
            string mensagemUsuario,
            string? historicoAnterior,
            CancellationToken cancellationToken = default);

        // 🔹 Novo método para o resumo gerencial dos chamados
        Task<string?> GerarResumoChamadosAsync(
            string prompt,
            CancellationToken cancellationToken = default);
    }
}
