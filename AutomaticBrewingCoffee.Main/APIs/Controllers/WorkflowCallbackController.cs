using AutomaticBrewingCoffee.API.Attribute;
using AutomaticBrewingCoffee.API.Constants;
using AutomaticBrewingCoffee.Domain.Enums;
using AutomaticBrewingCoffee.Domain.Models;
using AutomaticBrewingCoffee.Repository.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Services.Base;
using Services.Dtos.WorkflowCallback;
using Services.Interfaces;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json;

namespace AutomaticBrewingCoffee.API.Controllers;

[Route($"{ApiEndpointsConstant.API_ENDPOINT}/workflow-callback")]
[ApiController]
[TrimStrings]
public class WorkflowCallbackController : ControllerBase
{
    private readonly IWorkflowExecutionService _workflowExecutionService;
    private readonly IOrderService _orderService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<WorkflowCallbackController> _logger;

    public WorkflowCallbackController(
        IWorkflowExecutionService workflowExecutionService,
        IOrderService orderService,
        IUnitOfWork unitOfWork,
        ILogger<WorkflowCallbackController> logger)
    {
        _workflowExecutionService = workflowExecutionService;
        _orderService = orderService;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    [HttpPost]
    [SwaggerOperation(
        Summary = "Handle workflow execution callback",
        Description = "Receives callbacks from Workflow_Controll when workflow execution completes or fails"
    )]
    public async Task<ActionResult> HandleCallback([FromBody] WorkflowCallbackDto callbackDto)
    {
        try
        {
            _logger.LogInformation(
                "Received workflow callback: RunId={RunId}, OrderId={OrderId}, Status={Status}",
                callbackDto.RunId, callbackDto.OrderId, callbackDto.Status);

            // Lấy execution theo RunId
            var executionResult = await _workflowExecutionService.GetExecutionByRunIdAsync(callbackDto.RunId);
            if (!executionResult.IsSuccess || executionResult.Response == null)
            {
                _logger.LogWarning("Workflow execution not found: RunId={RunId}", callbackDto.RunId);
                return NotFound(new { message = "Workflow execution not found", runId = callbackDto.RunId });
            }

            var execution = executionResult.Response;

            // Update execution status
            var status = callbackDto.Status.ToLower();
            object? results = null;
            string? errorMessage = null;

            if (callbackDto.Results != null)
            {
                results = callbackDto.Results;
            }

            if (status == "failed" && !string.IsNullOrEmpty(callbackDto.Error))
            {
                errorMessage = callbackDto.Error;
            }

            // Parse dates
            DateTime? completedAt = null;
            DateTime? failedAt = null;

            if (!string.IsNullOrEmpty(callbackDto.CompletedAt))
            {
                if (DateTime.TryParse(callbackDto.CompletedAt, out var parsedCompleted))
                {
                    completedAt = parsedCompleted;
                }
            }

            if (!string.IsNullOrEmpty(callbackDto.FailedAt))
            {
                if (DateTime.TryParse(callbackDto.FailedAt, out var parsedFailed))
                {
                    failedAt = parsedFailed;
                }
            }

            // Update execution
            var updateResult = await _workflowExecutionService.UpdateExecutionStatusAsync(
                execution.ExecutionId,
                status,
                results,
                errorMessage
            );

            if (!updateResult.IsSuccess)
            {
                _logger.LogError("Failed to update workflow execution: {ExecutionId}", execution.ExecutionId);
                return StatusCode(500, new { message = "Failed to update workflow execution" });
            }

            // Update Order status nếu có OrderId (thông qua WorkflowCallbackController đã xử lý trong OrderService)
            // Note: Order status sẽ được update tự động khi WorkflowExecution status thay đổi
            // hoặc có thể gọi trực tiếp OrderService methods nếu cần

            _logger.LogInformation(
                "Workflow callback processed successfully: RunId={RunId}, Status={Status}",
                callbackDto.RunId, status);

            return Ok(new { message = "Callback processed successfully", runId = callbackDto.RunId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing workflow callback: RunId={RunId}", callbackDto.RunId);
            return StatusCode(500, new { message = "Error processing callback", error = ex.Message });
        }
    }
}

