using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;

public class ApiKeyAuthAttribute : Attribute, IAsyncActionFilter
{
    private const string ApiKeyHeaderName = "X-Api-Key";

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var config = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var apiKey = config.GetValue<string>("ApiSettings:ApiKey");

        // Verifica se a API Key do servidor está configurada
        if (string.IsNullOrEmpty(apiKey))
        {
            context.Result = new UnauthorizedObjectResult(new { message = "API Key do servidor não configurada." });
            return;
        }

        // Verifica se o header foi enviado
        if (!context.HttpContext.Request.Headers.TryGetValue(ApiKeyHeaderName, out var providedKey))
        {
            context.Result = new UnauthorizedObjectResult(new { message = "API Key ausente" });
            return;
        }

        // Compara as chaves
        if (!apiKey.Equals(providedKey))
        {
            context.Result = new UnauthorizedObjectResult(new { message = "API Key inválida" });
            return;
        }

        // Segue para o endpoint
        await next();
    }
}
