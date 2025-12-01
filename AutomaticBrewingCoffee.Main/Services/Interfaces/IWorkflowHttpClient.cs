using Services.Dtos.WorkflowHttpClient;

namespace Services.Interfaces;

public interface IWorkflowHttpClient
{
    Task<WorkflowRunResponseDto> RunWorkflowByNameAsync(
        string workflowName, 
        string orderId, 
        string? callbackUrl = null, 
        Dictionary<string, object>? parameters = null,
        string? kioskId = null);

    Task<WorkflowStatusResponseDto> GetWorkflowStatusAsync(string runId);
    
    Task<WorkflowSyncResponseDto> SyncWorkflowAsync(
        string workflowName,
        Dictionary<string, object> workflowJson);
}

