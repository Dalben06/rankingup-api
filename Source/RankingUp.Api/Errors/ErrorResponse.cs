using Microsoft.AspNetCore.Mvc;
using RankingUp.Domain.Common;

namespace RankingUp.Api.Errors
{
    /// <summary>
    /// The failure side of the response envelope (tech plan decision 13): <c>{ success: false, errors: [{ code, args }] }</c>.
    /// The API sends only codes, never text (R2).
    /// </summary>
    public static class ErrorResponse
    {
        public static object Envelope(IEnumerable<Notification> notifications) => new
        {
            success = false,
            errors = notifications.Select(notification => new { code = notification.Code, args = notification.Args }).ToList(),
        };

        public static object Envelope(string code) => Envelope([new Notification(code)]);

        /// <summary>
        /// Shape validation (DataAnnotations) reports the catalog code set as each attribute's <c>ErrorMessage</c>; anything
        /// else the model binder reports (malformed JSON, a value of the wrong type) becomes <see cref="RequestErrors.FieldInvalid"/>
        /// with the field it is about.
        /// </summary>
        public static IActionResult InvalidModelState(ActionContext context)
        {
            var notifications = context.ModelState
                .Where(entry => entry.Value is not null)
                .SelectMany(entry => entry.Value!.Errors.Select(error => ErrorCatalog.Contains(error.ErrorMessage)
                    ? new Notification(error.ErrorMessage)
                    : new Notification(RequestErrors.FieldInvalid, new Dictionary<string, object> { ["field"] = entry.Key })))
                .DistinctBy(notification => (notification.Code, string.Join(',', notification.Args.Values)));

            return new BadRequestObjectResult(Envelope(notifications));
        }
    }
}
