using AutomaticBrewingCoffee.Repository.Pagination;
using Services.Base;
using Services.Dtos.WorkflowExecution;

namespace Services.Interfaces;

public interface IWorkflowExecutionService
{
    Task<BaseResult<CreateWorkflowExecutionDto, WorkflowExecutionDto>> CreateExecutionAsync(
        CreateWorkflowExecutionDto dto);

    Task<BaseResult<string, WorkflowExecutionDto>> GetExecutionByRunIdAsync(string runId);

    Task<BaseResult<WorkflowExecutionQueryDto, Paginate<WorkflowExecutionDto>>> GetExecutionsAsync(
        WorkflowExecutionQueryDto queryDto);

    Task<BaseResult<string, WorkflowExecutionDto>> UpdateExecutionStatusAsync(
        string executionId,
        string status,
        object? results = null,
        string? errorMessage = null);

    Task<BaseResult<string, WorkflowExecutionDto>> GetExecutionAsync(string executionId);
}

