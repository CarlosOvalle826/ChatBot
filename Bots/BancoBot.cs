using Microsoft.Bot.Builder;
using Microsoft.Bot.Schema;
using System.Threading;
using System.Threading.Tasks;
using ChatBot.Services;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;
using System.Linq;
using System.Collections.Generic;

namespace ChatBot.Bots
{
    public class BancoBot : ActivityHandler
    {
        private readonly SqlKnowledgeService _kb;
        private readonly AgencyService _agencyService;
        private readonly ILogger<BancoBot> _logger;
        private const double SCORE_THRESHOLD = 0.25; // ajusta según pruebas

        public BancoBot(SqlKnowledgeService kb, AgencyService agencyService, ILogger<BancoBot> logger)
        {
            _kb = kb;
            _agencyService = agencyService;
            _logger = logger;
        }

        protected override async Task OnMessageActivityAsync(ITurnContext<IMessageActivity> turnContext, CancellationToken cancellationToken)
        {
            var mensaje = turnContext.Activity.Text ?? "";
            var text = mensaje.ToLowerInvariant();

            // 1️⃣ Consultar KB primero
            var (item, score) = _kb.FindBestMatch(mensaje);
            if (item != null && score >= SCORE_THRESHOLD)
            {
                _logger.LogInformation("KB match id={Id} score={Score:F3} q='{Question}'", item.Id, score, item.Question);

                // Respuestas más naturales si es "horario"
                if (item.Question.ToLowerInvariant().Contains("horario"))
                {
                    var respuestasHorario = new[]
                    {
                        "Nuestro horario de atención es de lunes a viernes de 9:00 a 17:00 y sábados de 9:00 a 13:00.",
                        "Atendemos de lunes a viernes de 9 am a 5 pm, y los sábados de 9 am a 1 pm.",
                        "Puede visitarnos entre semana de 9 a 17 hrs y los sábados hasta las 13 hrs."
                    };
                    var respHorario = respuestasHorario[new System.Random().Next(respuestasHorario.Length)];
                    await turnContext.SendActivityAsync(MessageFactory.Text(respHorario), cancellationToken);
                    return;
                }

                await turnContext.SendActivityAsync(MessageFactory.Text(item.Answer), cancellationToken);
                return;
            }

            // 2️⃣ Manejo de agencias
            if (IsAgencyRelated(text))
            {
                var zoneMatch = Regex.Match(mensaje, @"\b(?:zona|z)\.?\s*([0-9]{1,2})\b", RegexOptions.IgnoreCase);
                string? zone = zoneMatch.Success ? $"Zona {zoneMatch.Groups[1].Value}" : null;

                string cityCandidate = NormalizeCityFromText(mensaje);
                string? city = string.IsNullOrWhiteSpace(cityCandidate) ? null : cityCandidate;

                if (string.IsNullOrWhiteSpace(city) && zone != null)
                {
                    city = "Guatemala";
                    _logger.LogInformation("Ciudad inferida automáticamente: {City} (por zona detectada)", city);
                }

                // Ciudad + zona
                if (!string.IsNullOrWhiteSpace(city) && !string.IsNullOrWhiteSpace(zone))
                {
                    var agency = _agencyService.FindByCityAndZone(city, zone);
                    if (agency != null)
                    {
                        var url = $"https://maps.google.com/?q={Uri.EscapeDataString(agency.Address)}";
                        var resp = $"Agencia en {agency.City} - {agency.Zone}:\nDirección: {agency.Address}\nTeléfono: {agency.Phone}\nMapa: {url}";
                        await turnContext.SendActivityAsync(MessageFactory.Text(resp), cancellationToken);
                        return;
                    }
                }

                // Solo ciudad
                if (!string.IsNullOrWhiteSpace(city) && string.IsNullOrWhiteSpace(zone))
                {
                    var list = _agencyService.Search(city, null).ToList();
                    if (list.Any())
                    {
                        var zonas = string.Join(", ", list.Select(a => a.Zone).Distinct());
                        var lines = list.Select(a => $"- {a.Zone}: {a.Address} (Tel: {a.Phone})");
                        var resp = $"Agencias en {city}.\nZonas disponibles: {zonas}\n\nDetalles:\n{string.Join("\n", lines)}";
                        await turnContext.SendActivityAsync(MessageFactory.Text(resp), cancellationToken);
                        return;
                    }
                }

                // Solo zona
                if (!string.IsNullOrWhiteSpace(zone) && string.IsNullOrWhiteSpace(city))
                {
                    var list = _agencyService.Search(null, zone).ToList();
                    if (list.Any())
                    {
                        var lines = list.Select(a => $"{a.City} - {a.Zone}: {a.Address} (Tel: {a.Phone})");
                        var resp = $"Agencias encontradas para {zone}:\n" + string.Join("\n", lines);
                        await turnContext.SendActivityAsync(MessageFactory.Text(resp), cancellationToken);
                        return;
                    }
                }

                // Sin ciudad ni zona → solo nombres de ciudades
                if (string.IsNullOrWhiteSpace(city) && string.IsNullOrWhiteSpace(zone))
                {
                    var all = _agencyService.Search(null, null).ToList();
                    if (all.Any())
                    {
                        var cities = all.Select(a => a.City).Distinct();
                        var resp = $"Contamos con agencias en {string.Join(", ", cities)}.";
                        await turnContext.SendActivityAsync(MessageFactory.Text(resp), cancellationToken);
                        return;
                    }
                }

                await turnContext.SendActivityAsync(MessageFactory.Text("No encontré una agencia con esos datos. Puedes preguntarme por ciudad (Guatemala, Mixco...) o por zona (Zona 1, Zona 4...) para que te ayude a ubicar la más cercana."), cancellationToken);
                return;
            }

            // 3️⃣ Fallback general
            if (text.Contains("horario"))
            {
                await turnContext.SendActivityAsync(MessageFactory.Text("Nuestro horario de atención es de lunes a viernes de 9:00 a 17:00 y sábados de 9:00 a 13:00."), cancellationToken);
                return;
            }

            await turnContext.SendActivityAsync(MessageFactory.Text("No encontré la agencia ni la respuesta exacta. ¿Quieres que te transfiera a un asesor?"), cancellationToken);
        }

        private string NormalizeCityFromText(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";

            var t = raw.ToLowerInvariant();

            // Errores comunes y abreviaturas
            if (Regex.IsMatch(t, @"\b(xela|xelaju|xelaj|quetzaltenango)\b")) return "Quetzaltenango";
            if (Regex.IsMatch(t, @"\b(cobán|coban|cobn)\b")) return "Cobán";
            if (t.Contains("mixco")) return "Mixco";
            if (t.Contains("villa nueva") || t.Contains("v. nueva")) return "Villa Nueva";
            if (t.Contains("escuintla")) return "Escuintla";
            if (t.Contains("antigua")) return "Antigua Guatemala";
            if (t.Contains("chimaltenango") || t.Contains("chimal")) return "Chimaltenango";
            if (t.Contains("mazatenango") || t.Contains("xetulul")) return "Mazatenango";
            if (t.Contains("jalapa")) return "Jalapa";

            // Inferencia por zona
            if (t.Contains("zona")) return "Guatemala";

            // Guatemala variantes
            if (t.Contains("guatemala") || t.Contains("ciudad de guatemala") || t.Contains("capital")) return "Guatemala";

            return "";
        }

        private bool IsAgencyRelated(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            text = text.ToLowerInvariant();

            // Palabras clave y frases comunes
            string[] keywords = new[]
            {
                "agencia", "sucursal", "oficina", "dirección", "ubicación",
                "dónde queda", "donde está", "zona", "dirección de", "quiero ir a",
                "buscar agencia", "ubicación más cercana", "sucursales cercanas"
            };

            return keywords.Any(k => text.Contains(k));
        }
    }
}
