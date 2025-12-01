using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Services.Dtos.WorkflowHttpClient;
using Services.Interfaces;

namespace Services.HttpClients;

public class WorkflowHttpClient : IWorkflowHttpClient
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<WorkflowHttpClient> _logger;

    public WorkflowHttpClient(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<WorkflowHttpClient> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;

        var baseUrl = _configuration["WorkflowController:BaseUrl"] ?? "http://localhost:8003";
        _httpClient.BaseAddress = new Uri(baseUrl);
        _httpClient.Timeout = TimeSpan.FromSeconds(
            _configuration.GetValue<int>("WorkflowController:TimeoutSeconds", 30)
        );
    }

    public async Task<WorkflowRunResponseDto> RunWorkflowByNameAsync(
        string workflowName,
        string orderId,
        string? callbackUrl = null,
        Dictionary<string, object>? parameters = null,
        string? kioskId = null)
    {
        try
        {
            var request = new WorkflowRunRequestDto
            {
                WorkflowName = workflowName,
                OrderId = orderId,
                KioskId = kioskId, // Gửi KioskId để Workflow_Controll biết kiosk nào
                CallbackUrl = callbackUrl,
                Params = parameters
            };

            _logger.LogInformation(
                "Calling Workflow_Controll API: POST /api/run-by-name with workflow={WorkflowName}, orderId={OrderId}, kioskId={KioskId}",
                workflowName, orderId, kioskId);

            var response = await _httpClient.PostAsJsonAsync("/api/run-by-name", request);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<WorkflowRunResponseDto>();
                _logger.LogInformation("Workflow_Controll API responded successfully: RunId={RunId}", result?.RunId);
                return result ?? new WorkflowRunResponseDto { Ok = false, Message = "Empty response" };
            }

            var errorContent = await response.Content.ReadAsStringAsync();
            _logger.LogError("Workflow_Controll API failed: Status={StatusCode}, Content={Content}",
                response.StatusCode, errorContent);

            return new WorkflowRunResponseDto
            {
                Ok = false,
                Message = $"HTTP {response.StatusCode}: {errorContent}"
            };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to call Workflow_Controll API: {Message}", ex.Message);
            return new WorkflowRunResponseDto
            {
                Ok = false,
                Message = $"Network error: {ex.Message}"
            };
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "Workflow_Controll API timeout");
            return new WorkflowRunResponseDto
            {
                Ok = false,
                Message = "Request timeout"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error calling Workflow_Controll API");
            return new WorkflowRunResponseDto
            {
                Ok = false,
                Message = $"Unexpected error: {ex.Message}"
            };
        }
    }

    public async Task<WorkflowStatusResponseDto> GetWorkflowStatusAsync(string runId)
    {
        try
        {
            _logger.LogInformation("Calling Workflow_Controll API: GET /api/run-status/{RunId}", runId);

            var response = await _httpClient.GetAsync($"/api/run-status/{runId}");

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<WorkflowStatusResponseDto>();
                return result ?? new WorkflowStatusResponseDto { Ok = false, Message = "Empty response" };
            }

            var errorContent = await response.Content.ReadAsStringAsync();
            _logger.LogError("Workflow_Controll API failed: Status={StatusCode}, Content={Content}",
                response.StatusCode, errorContent);

            return new WorkflowStatusResponseDto
            {
                Ok = false,
                Message = $"HTTP {response.StatusCode}: {errorContent}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get workflow status from Workflow_Controll API");
            return new WorkflowStatusResponseDto
            {
                Ok = false,
                Message = $"Error: {ex.Message}"
            };
        }
    }

    public async Task<WorkflowSyncResponseDto> SyncWorkflowAsync(
        string workflowName,
        Dictionary<string, object> workflowJson)
    {
        try
        {
            _logger.LogInformation(
                "Syncing workflow to Workflow_Controll: WorkflowName={WorkflowName}",
                workflowName);

            // Đảm bảo workflowName không có extension .json
            var cleanName = workflowName;
            if (cleanName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                cleanName = cleanName.Substring(0, cleanName.Length - 5);
            }

            // Tạo request body theo format Workflow_Controll API
            var requestBody = new Dictionary<string, object>
            {
                ["name"] = cleanName
            };

            // Merge workflowJson vào requestBody, nhưng giữ nguyên name/id chuẩn hoá
            foreach (var kvp in workflowJson)
            {
                // Tránh ghi đè name đã clean
                if (string.Equals(kvp.Key, "name", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                requestBody[kvp.Key] = kvp.Value;
            }

            // Nếu thiếu id thì dùng cleanName để đảm bảo file hợp lệ
            if (!requestBody.ContainsKey("id"))
            {
                requestBody["id"] = cleanName;
            }

            var response = await _httpClient.PostAsJsonAsync("/api/workflows", requestBody);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();
                _logger.LogInformation(
                    "Workflow synced successfully: WorkflowName={WorkflowName}",
                    workflowName);

                return new WorkflowSyncResponseDto
                {
                    Ok = true,
                    WorkflowName = cleanName,
                    Message = "Workflow synced successfully"
                };
            }

            var errorContent = await response.Content.ReadAsStringAsync();
            _logger.LogError(
                "Failed to sync workflow: Status={StatusCode}, Content={Content}",
                response.StatusCode, errorContent);

            return new WorkflowSyncResponseDto
            {
                Ok = false,
                WorkflowName = cleanName,
                Message = $"HTTP {response.StatusCode}: {errorContent}"
            };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Network error syncing workflow: {WorkflowName}", workflowName);
            return new WorkflowSyncResponseDto
            {
                Ok = false,
                WorkflowName = workflowName,
                Message = $"Network error: {ex.Message}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error syncing workflow: {WorkflowName}", workflowName);
            return new WorkflowSyncResponseDto
            {
                Ok = false,
                WorkflowName = workflowName,
                Message = $"Unexpected error: {ex.Message}"
            };
        }
    }
}

