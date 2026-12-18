using Microsoft.AspNetCore.Mvc;
using RankingUp.Api.Errors;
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
                return BadRequest(ErrorResponse.Envelope(result.Notificacoes.Notifications));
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
                return BadRequest(ErrorResponse.Envelope(notifications.Notifications));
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
                return BadRequest(ErrorResponse.Envelope(model.Notificacoes.Notifications));
            }
            else
            {
                return NoContent();
            }
        }
    }
}
