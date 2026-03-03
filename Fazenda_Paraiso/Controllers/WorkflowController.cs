using Fazenda_Paraiso.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Net.Http;
using System.Text.Json;

public class WorkflowController : Controller
{
    private readonly N8NSettings _settings;
    private static readonly HttpClient _httpClient = new HttpClient();

    public WorkflowController(IOptions<N8NSettings> settings)
    {
        _settings = settings.Value;

        // Configure apenas se ainda não estiver configurado
        if (_httpClient.Timeout == default)
            _httpClient.Timeout = TimeSpan.FromSeconds(60);

        if (!_httpClient.DefaultRequestHeaders.Contains("X-N8N-API-KEY"))
            _httpClient.DefaultRequestHeaders.Add("X-N8N-API-KEY", _settings.ApiKey);
    }

    [HttpGet]
    public async Task<JsonResult> GetWorkflowStatus(string workflowId)
    {
        string url = $"{_settings.BaseUrl}{workflowId}";

        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        client.DefaultRequestHeaders.Add("X-N8N-API-KEY", _settings.ApiKey);

        try
        {
            var res = await client.GetAsync(url);
            var body = await res.Content.ReadAsStringAsync();

            if (!res.IsSuccessStatusCode)
                return Json(new { success = false });

            var json = JsonDocument.Parse(body);
            bool active = json.RootElement.GetProperty("active").GetBoolean();

            return Json(new { success = true, active });
        }
        catch
        {
            return Json(new { success = false });
        }
    }

    [HttpPost]
    public async Task<JsonResult> ToggleWorkflow(string workflowId, bool activate)
    {
        string action = activate ? "activate" : "deactivate";
        string url = $"{_settings.BaseUrl}{workflowId}/{action}";

        try
        {
            var response = await _httpClient.PostAsync(url, null);
            string content = await response.Content.ReadAsStringAsync();

            return Json(new
            {
                success = response.IsSuccessStatusCode,
                message = content
            });
        }
        catch (TaskCanceledException)
        {
            return Json(new { success = false, message = "A requisição demorou muito e foi cancelada." });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }
}
