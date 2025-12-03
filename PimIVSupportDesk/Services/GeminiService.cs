using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using PimIVSupportDesk.Models;

namespace PimIVSupportDesk.Services
{
    public class GeminiService : IGeminiService
    {
        private readonly HttpClient _httpClient;
        private readonly GeminiOptions _options;

        public GeminiService(HttpClient httpClient, IOptions<GeminiOptions> options)
        {
            _httpClient = httpClient;
            _options = options.Value;
        }

        public Task<string?> GerarSugestaoAsync(
            Ticket ticket,
            CancellationToken cancellationToken = default)
        {
            var prompt =
                "Você é um assistente de suporte de TI de uma empresa brasileira. " +
                "Com base no chamado abaixo, sugira uma possível causa, passos iniciais de resolução " +
                "e indique se deve ser encaminhado para um técnico especialista.\n\n" +
                $"Título: {ticket.Title}\n" +
                $"Descrição: {ticket.Description}\n" +
                $"Categoria: {ticket.Category?.Name}\n" +
                $"Urgência: {ticket.Urgency}\n";

            return EnviarParaGeminiAsync(prompt, cancellationToken);
        }

        public Task<string?> ContinuarConversaAsync(
            Ticket ticket,
            string mensagemUsuario,
            string? historicoAnterior,
            CancellationToken cancellationToken = default)
        {
            var prompt =
                "Você é um assistente de suporte de TI de uma empresa brasileira. " +
                "Continue o atendimento do chamado abaixo, considerando o histórico e a nova mensagem do usuário. " +
                "Traga novos passos práticos e, se for o caso, recomende encaminhamento para a equipe de suporte.\n\n" +
                "=== Dados do chamado ===\n" +
                $"Título: {ticket.Title}\n" +
                $"Descrição: {ticket.Description}\n" +
                $"Categoria: {ticket.Category?.Name}\n" +
                $"Urgência: {ticket.Urgency}\n\n";

            if (!string.IsNullOrWhiteSpace(historicoAnterior))
            {
                prompt += "=== Histórico anterior do atendimento (IA e usuário) ===\n" +
                          historicoAnterior + "\n\n";
            }

            prompt += "=== Nova mensagem do usuário ===\n" +
                      mensagemUsuario + "\n\n" +
                      "Responda de forma clara, em tópicos quando fizer sentido, " +
                      "indicando próximos passos e possíveis encaminhamentos.";

            return EnviarParaGeminiAsync(prompt, cancellationToken);
        }

        // 🔹 Novo método: reaproveita o mesmo fluxo para gerar o resumo
        public Task<string?> GerarResumoChamadosAsync(
            string prompt,
            CancellationToken cancellationToken = default)
        {
            // Aqui o prompt já vem montado no controller (lista de chamados + instruções)
            return EnviarParaGeminiAsync(prompt, cancellationToken);
        }

        // método interno reaproveitado pelos três fluxos
        private async Task<string?> EnviarParaGeminiAsync(
            string prompt,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(_options.ApiKey))
            {
                return null;
            }

            var endpoint =
                $"https://generativelanguage.googleapis.com/v1beta/models/{_options.Model}:generateContent";

            var body = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                }
            };

            var json = JsonSerializer.Serialize(body);

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Add("x-goog-api-key", _options.ApiKey);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var root = doc.RootElement;

            if (root.TryGetProperty("candidates", out var candidates) &&
                candidates.ValueKind == JsonValueKind.Array &&
                candidates.GetArrayLength() > 0)
            {
                var candidate = candidates[0];

                if (candidate.TryGetProperty("content", out var content) &&
                    content.TryGetProperty("parts", out var parts) &&
                    parts.ValueKind == JsonValueKind.Array &&
                    parts.GetArrayLength() > 0)
                {
                    var part = parts[0];
                    if (part.TryGetProperty("text", out var textElement))
                    {
                        return textElement.GetString();
                    }
                }
            }

            return null;
        }
    }
}
