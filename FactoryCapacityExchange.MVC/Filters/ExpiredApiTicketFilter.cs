using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FactoryCapacityExchange.MVC.Filters;

public sealed class ExpiredApiTicketFilter : IAsyncResultFilter
{
    public const string ExpiredTicketItemKey = "FactoryCapacityExchange.ApiTicketExpired";

    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.HttpContext.Items.ContainsKey(ExpiredTicketItemKey))
        {
            context.Result = new RedirectToActionResult(
                "Login",
                "Account",
                new { expired = true });
        }

        await next();
    }
}
