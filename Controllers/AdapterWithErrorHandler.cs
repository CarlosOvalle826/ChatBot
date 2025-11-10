using System;
using System.Threading.Tasks;
using Microsoft.Bot.Builder.Integration.AspNet.Core;
using Microsoft.Bot.Builder;
using Microsoft.Bot.Connector.Authentication;
using Microsoft.Extensions.Logging;

namespace ChatBot.Controllers
{
    public class AdapterWithErrorHandler : CloudAdapter
    {
        public AdapterWithErrorHandler(BotFrameworkAuthentication botFrameworkAuthentication, ILogger<CloudAdapter> logger)
            : base(botFrameworkAuthentication, logger)
        {
            OnTurnError = async (turnContext, exception) =>
            {
                // Log the exception
                logger.LogError(exception, "Error manejando el turno del bot.");

                // Send a friendly message to the user
                await turnContext.SendActivityAsync(MessageFactory.Text("Lo siento, ocurrió un error. Intenta de nuevo más tarde."));

                // Optionally clear state, etc. (agrega tu lógica de recuperación si la necesitas)
            };
        }
    }
}
