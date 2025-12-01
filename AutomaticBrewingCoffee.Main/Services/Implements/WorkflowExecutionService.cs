using System.Linq.Expressions;
using System.Net;
using System.Text.Json;
using AutomaticBrewingCoffee.Domain.Models;
using AutomaticBrewingCoffee.Repository.Interfaces;
using AutomaticBrewingCoffee.Repository.Pagination;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Services.Base;
using Services.Dtos.WorkflowExecution;
using Services.Interfaces;
using Services.Utils;

namespace Services.Implements;

public class WorkflowExecutionService : BaseService<WorkflowExecutionService>, IWorkflowExecutionService
{
    private readonly IWorkflowHttpClient _workflowHttpClient;
    private readonly IConfiguration _configuration;

    public WorkflowExecutionService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILoggerFactory loggerFactory,
        IHttpContextAccessor httpContextAccessor,
        IWorkflowHttpClient workflowHttpClient,
        IConfiguration configuration
    ) : base(unitOfWork, mapper, loggerFactory, httpContextAccessor)
    {
        _workflowHttpClient = workflowHttpClient;
        _configuration = configuration;
    }

    public async Task<BaseResult<CreateWorkflowExecutionDto, WorkflowExecutionDto>> CreateExecutionAsync(
        CreateWorkflowExecutionDto dto)
    {
        try
        {
            // Tạo ExecutionId và RunId
            var executionId = Guid.NewGuid().ToString();
            var runId = dto.OrderId != null
                ? $"wf_{dto.OrderId}_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}"
                : Guid.NewGuid().ToString();

            // Tạo callback URL
            var baseUrl = _configuration["BaseUrl"] ?? "http://localhost:7554";
            var callbackUrl = dto.CallbackUrl ?? $"{baseUrl}/api/v1/workflow-callback";

            // Tạo WorkflowExecution entity
            var execution = new WorkflowExecution
            {
                ExecutionId = executionId,
                RunId = runId,
                WorkflowId = dto.WorkflowId,
                OrderId = dto.OrderId,
                KioskId = dto.KioskId, // Lưu KioskId để phân biệt kiosk
                ProductId = dto.ProductId,
                WorkflowName = dto.WorkflowName,
                Status = "queued",
                QueuedDate = DateTime.UtcNow,
                CallbackUrl = callbackUrl,
                EstimatedTimeSeconds = 0
            };

            await _unitOfWork.GetRepository<WorkflowExecution>().InsertAsync(execution);
            await _unitOfWork.CommitAsync();

            // Gọi Workflow_Controll API
            var workflowResponse = await _workflowHttpClient.RunWorkflowByNameAsync(
                dto.WorkflowName,
                dto.OrderId ?? "",
                callbackUrl,
                dto.Parameters,
                dto.KioskId // Gửi KioskId để Workflow_Controll biết kiosk nào
            );

            if (!workflowResponse.Ok)
            {
                // Update execution với error
                execution.Status = "failed";
                execution.FailedDate = DateTime.UtcNow;
                execution.ErrorMessage = workflowResponse.Message;
                execution.UpdatedDate = DateTime.UtcNow;
                await _unitOfWork.CommitAsync();

                return new BaseResult<CreateWorkflowExecutionDto, WorkflowExecutionDto>
                {
                    IsSuccess = false,
                    Message = $"Failed to start workflow: {workflowResponse.Message}",
                    StatusCode = (int)HttpStatusCode.BadGateway,
                    Request = dto,
                    Response = null
                };
            }

            // Update với run_id từ response (nếu có)
            if (!string.IsNullOrEmpty(workflowResponse.RunId))
            {
                execution.RunId = workflowResponse.RunId;
            }

            if (workflowResponse.EstimatedTime.HasValue)
            {
                execution.EstimatedTimeSeconds = workflowResponse.EstimatedTime.Value;
            }

            execution.Status = "running";
            execution.StartedDate = DateTime.UtcNow;
            execution.UpdatedDate = DateTime.UtcNow;
            await _unitOfWork.CommitAsync();

            // Update Order nếu có OrderId
            if (!string.IsNullOrEmpty(dto.OrderId))
            {
                var order = await _unitOfWork.GetRepository<Order>()
                    .SingleOrDefaultAsync(predicate: x => x.OrderId == dto.OrderId);

                if (order != null)
                {
                    order.WorkflowExecutionId = executionId;
                    order.WorkflowRunId = runId;
                    order.UpdatedDate = DateTime.UtcNow;
                    await _unitOfWork.CommitAsync();
                }
            }

            var executionDto = _mapper.Map<WorkflowExecutionDto>(execution);

            return new BaseResult<CreateWorkflowExecutionDto, WorkflowExecutionDto>
            {
                IsSuccess = true,
                Message = "Workflow execution created and started successfully",
                StatusCode = (int)HttpStatusCode.Created,
                Request = dto,
                Response = executionDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating workflow execution");
            return new BaseResult<CreateWorkflowExecutionDto, WorkflowExecutionDto>
            {
                IsSuccess = false,
                Message = $"Error: {ex.Message}",
                StatusCode = (int)HttpStatusCode.InternalServerError,
                Request = dto,
                Response = null
            };
        }
    }

    public async Task<BaseResult<string, WorkflowExecutionDto>> GetExecutionByRunIdAsync(string runId)
    {
        try
        {
            var execution = await _unitOfWork.GetRepository<WorkflowExecution>()
                .SingleOrDefaultAsync(
                    predicate: x => x.RunId == runId,
                    include: x => x.Include(e => e.Workflow)
                        .Include(e => e.Order)
                        .Include(e => e.Kiosk)
                );

            if (execution == null)
            {
                return new BaseResult<string, WorkflowExecutionDto>
                {
                    IsSuccess = false,
                    Message = MessageUtil.NotFound<WorkflowExecution>(),
                    StatusCode = (int)HttpStatusCode.NotFound,
                    Request = runId,
                    Response = null
                };
            }

            var executionDto = _mapper.Map<WorkflowExecutionDto>(execution);

            return new BaseResult<string, WorkflowExecutionDto>
            {
                IsSuccess = true,
                Message = MessageUtil.ReadSuccess<WorkflowExecution>(),
                StatusCode = (int)HttpStatusCode.OK,
                Request = runId,
                Response = executionDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting workflow execution by runId: {RunId}", runId);
            return new BaseResult<string, WorkflowExecutionDto>
            {
                IsSuccess = false,
                Message = $"Error: {ex.Message}",
                StatusCode = (int)HttpStatusCode.InternalServerError,
                Request = runId,
                Response = null
            };
        }
    }

    public async Task<BaseResult<WorkflowExecutionQueryDto, Paginate<WorkflowExecutionDto>>> GetExecutionsAsync(
        WorkflowExecutionQueryDto queryDto)
    {
        try
        {
            Expression<Func<WorkflowExecution, bool>> predicate = x => true;

            if (!string.IsNullOrEmpty(queryDto.OrderId))
            {
                Expression<Func<WorkflowExecution, bool>> orderFilter = x => x.OrderId == queryDto.OrderId;
                predicate = ExpressionHelper.CombineExpressions(predicate, orderFilter);
            }

            if (!string.IsNullOrEmpty(queryDto.KioskId))
            {
                Expression<Func<WorkflowExecution, bool>> kioskFilter = x => x.KioskId == queryDto.KioskId;
                predicate = ExpressionHelper.CombineExpressions(predicate, kioskFilter);
            }

            if (!string.IsNullOrEmpty(queryDto.WorkflowId))
            {
                Expression<Func<WorkflowExecution, bool>> workflowFilter = x => x.WorkflowId == queryDto.WorkflowId;
                predicate = ExpressionHelper.CombineExpressions(predicate, workflowFilter);
            }

            if (!string.IsNullOrEmpty(queryDto.Status))
            {
                Expression<Func<WorkflowExecution, bool>> statusFilter = x => x.Status == queryDto.Status;
                predicate = ExpressionHelper.CombineExpressions(predicate, statusFilter);
            }

            if (!string.IsNullOrEmpty(queryDto.RunId))
            {
                Expression<Func<WorkflowExecution, bool>> runIdFilter = x => x.RunId == queryDto.RunId;
                predicate = ExpressionHelper.CombineExpressions(predicate, runIdFilter);
            }

            var dateRangePredicate = _unitOfWork.GetRepository<WorkflowExecution>().BuildDateRangePredicate(
                queryDto.StartDate,
                queryDto.EndDate
            );
            predicate = ExpressionHelper.CombineExpressions(predicate, dateRangePredicate);

            var orderBy = _unitOfWork.GetRepository<WorkflowExecution>()
                .BuildSortingQuery(queryDto.SortBy, queryDto.IsAsc);

            var executions = await _unitOfWork.GetRepository<WorkflowExecution>().GetPagingListAsync(
                predicate: predicate,
                orderBy: orderBy,
                page: queryDto.Page,
                size: queryDto.Size,
                include: x => x.Include(e => e.Workflow)
                    .Include(e => e.Order)
                    .Include(e => e.Kiosk)
            );

            var executionDtos = _mapper.Map<List<WorkflowExecutionDto>>(executions.Items);

            var paginatedResult = new Paginate<WorkflowExecutionDto>
            {
                Items = executionDtos,
                Page = executions.Page,
                Size = executions.Size,
                Total = executions.Total,
                TotalPages = executions.TotalPages
            };

            return new BaseResult<WorkflowExecutionQueryDto, Paginate<WorkflowExecutionDto>>
            {
                IsSuccess = true,
                Message = MessageUtil.ReadSuccess<WorkflowExecution>(),
                StatusCode = (int)HttpStatusCode.OK,
                Request = queryDto,
                Response = paginatedResult
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting workflow executions");
            return new BaseResult<WorkflowExecutionQueryDto, Paginate<WorkflowExecutionDto>>
            {
                IsSuccess = false,
                Message = $"Error: {ex.Message}",
                StatusCode = (int)HttpStatusCode.InternalServerError,
                Request = queryDto,
                Response = null
            };
        }
    }

    public async Task<BaseResult<string, WorkflowExecutionDto>> UpdateExecutionStatusAsync(
        string executionId,
        string status,
        object? results = null,
        string? errorMessage = null)
    {
        try
        {
            var execution = await _unitOfWork.GetRepository<WorkflowExecution>()
                .SingleOrDefaultAsync(predicate: x => x.ExecutionId == executionId);

            if (execution == null)
            {
                return new BaseResult<string, WorkflowExecutionDto>
                {
                    IsSuccess = false,
                    Message = MessageUtil.NotFound<WorkflowExecution>(),
                    StatusCode = (int)HttpStatusCode.NotFound,
                    Request = executionId,
                    Response = null
                };
            }

            execution.Status = status;
            execution.UpdatedDate = DateTime.UtcNow;

            if (results != null)
            {
                execution.ResultsJson = JsonSerializer.Serialize(results);
            }

            if (status == "completed")
            {
                execution.CompletedDate = DateTime.UtcNow;
                execution.ErrorMessage = null;
            }
            else if (status == "failed")
            {
                execution.FailedDate = DateTime.UtcNow;
                execution.ErrorMessage = errorMessage;
            }

            await _unitOfWork.CommitAsync();

            var executionDto = _mapper.Map<WorkflowExecutionDto>(execution);

            return new BaseResult<string, WorkflowExecutionDto>
            {
                IsSuccess = true,
                Message = "Workflow execution status updated successfully",
                StatusCode = (int)HttpStatusCode.OK,
                Request = executionId,
                Response = executionDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating workflow execution status: {ExecutionId}", executionId);
            return new BaseResult<string, WorkflowExecutionDto>
            {
                IsSuccess = false,
                Message = $"Error: {ex.Message}",
                StatusCode = (int)HttpStatusCode.InternalServerError,
                Request = executionId,
                Response = null
            };
        }
    }

    public async Task<BaseResult<string, WorkflowExecutionDto>> GetExecutionAsync(string executionId)
    {
        try
        {
            var execution = await _unitOfWork.GetRepository<WorkflowExecution>()
                .SingleOrDefaultAsync(
                    predicate: x => x.ExecutionId == executionId,
                    include: x => x.Include(e => e.Workflow)
                        .Include(e => e.Order)
                        .Include(e => e.Kiosk)
                );

            if (execution == null)
            {
                return new BaseResult<string, WorkflowExecutionDto>
                {
                    IsSuccess = false,
                    Message = MessageUtil.NotFound<WorkflowExecution>(),
                    StatusCode = (int)HttpStatusCode.NotFound,
                    Request = executionId,
                    Response = null
                };
            }

            var executionDto = _mapper.Map<WorkflowExecutionDto>(execution);

            return new BaseResult<string, WorkflowExecutionDto>
            {
                IsSuccess = true,
                Message = MessageUtil.ReadSuccess<WorkflowExecution>(),
                StatusCode = (int)HttpStatusCode.OK,
                Request = executionId,
                Response = executionDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting workflow execution: {ExecutionId}", executionId);
            return new BaseResult<string, WorkflowExecutionDto>
            {
                IsSuccess = false,
                Message = $"Error: {ex.Message}",
                StatusCode = (int)HttpStatusCode.InternalServerError,
                Request = executionId,
                Response = null
            };
        }
    }
}

