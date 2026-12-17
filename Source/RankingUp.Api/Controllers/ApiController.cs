using Microsoft.AspNetCore.Mvc;
using RankingUp.Domain.Common;
using RankingUp.Application.Common.Responses;

namespace RankingUp.Api.Controllers
{
    public abstract class ApiController : ControllerBase
    {
        //protected readonly SessaoUsuario _sessaoUsuario;
        public ApiController()
        {
            //_sessaoUsuario = autenticacaoService.SessaoUsuario;
        }

        protected IActionResult HttpResponse<T>(RequestResponse<T> result) where T : class
        {

            if (result != null && (result?.Notificacoes?.HasNotifications ?? false))
            {
                return BadRequest(new
                {
                    success = false,
                    errors = Messages(result.Notificacoes)
                });
            }
            else if (result == null)
            {
                return NoContent();
            }
            else
            {
                return Ok(new
                {
                    success = true,
                    data = result.Model
                });
            }
        }

        /// <summary>201 with the created resource at <paramref name="location"/>, or 400 with the errors.</summary>
        protected IActionResult CreatedResponse<T>(string location, RequestResponse<T> result) where T : class
        {
            if (result.Notificacoes.HasNotifications)
                return HttpResponse(result);

            return Created(location, new
            {
                success = true,
                data = result.Model
            });
        }

        protected IActionResult HttpResponse(Notifiable notifications)
        {

            if (!notifications.Valid)
            {
                return BadRequest(new
                {
                    success = false,
                    errors = Messages(notifications)
                });
            }
            else
            {
                return NoContent();
            }
        }

        protected IActionResult HttpResponse(NoContentResponse model)
        {

            if (model.Notificacoes.HasNotifications)
            {
                return BadRequest(new
                {
                    success = false,
                    errors = Messages(model.Notificacoes)
                });
            }
            else
            {
                return NoContent();
            }
        }

        /// <remarks>Until plan step 3.4b the API sends the legacy Portuguese texts; the notification codes stay internal.</remarks>
        private static List<string> Messages(Notifiable notifications)
            => notifications.Notifications.Select(notification => notification.Message).ToList();
    }
}
