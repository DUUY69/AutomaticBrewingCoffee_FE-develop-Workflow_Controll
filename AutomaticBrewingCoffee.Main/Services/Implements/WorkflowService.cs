using System.Linq.Expressions;
using System.Text.Json;
using System.IO;
using AutomaticBrewingCoffee.Repository.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Services.Interfaces;
using Microsoft.Extensions.Logging;
using Services.Base;
using Services.Dtos.Step;
using Services.Dtos.Workflow;
using AutoMapper;
using AutomaticBrewingCoffee.Domain.Enums;
using AutomaticBrewingCoffee.Domain.Models;
using AutomaticBrewingCoffee.Repository.Pagination;
using Microsoft.EntityFrameworkCore;
using Services.Dtos.DeviceModel;
using Services.Dtos.Product;
using Services.Utils;

namespace Services.Implements
{
    public class WorkflowService : BaseService<WorkflowService>, IWorkflowService
    {
        private readonly IWorkflowHttpClient? _workflowHttpClient;

        public WorkflowService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ILoggerFactory loggerFactory,
            IHttpContextAccessor httpContextAccessor,
            IServiceProvider serviceProvider
        ) : base(
            unitOfWork,
            mapper,
            loggerFactory,
            httpContextAccessor
        )
        {
            // Lấy IWorkflowHttpClient từ service provider (optional)
            try
            {
                _workflowHttpClient = serviceProvider.GetService<IWorkflowHttpClient>();
            }
            catch
            {
                _workflowHttpClient = null;
            }
        }


        public async Task<BaseResult<WorkflowQueryDto, Paginate<WorkflowDto>>> GetWorkflows(
            WorkflowQueryDto workflowQueryDto)
        {
            LogMessage(LogLevel.Information, "In GetWorkflows");

            var predicate = _unitOfWork.GetRepository<Workflow>()
                .BuildSearchPredicate(workflowQueryDto.FilterQuery, workflowQueryDto.FilterBy);

            if (workflowQueryDto.StartDate is not null && workflowQueryDto.EndDate is not null)
            {
                var dateRangePredicate = _unitOfWork.GetRepository<Workflow>().BuildDateRangePredicate(
                    workflowQueryDto.StartDate,
                    workflowQueryDto.EndDate
                );
                predicate = ExpressionHelper.CombineExpressions(predicate, dateRangePredicate);
            }

            if (workflowQueryDto.WorkflowType is not null)
            {
                Expression<Func<Workflow, bool>> statusFilter = x =>
                    x.Type == workflowQueryDto.WorkflowType;
                predicate = ExpressionHelper.CombineExpressions<Workflow>(predicate, statusFilter);
            }

            if (workflowQueryDto.ProductId is not null)
            {
                Expression<Func<Workflow, bool>> statusFilter = x =>
                    x.ProductId == workflowQueryDto.ProductId;
                predicate = ExpressionHelper.CombineExpressions<Workflow>(predicate, statusFilter);
            }

            var orderBy = _unitOfWork.GetRepository<Workflow>()
                .BuildSortingQuery(workflowQueryDto.SortBy, workflowQueryDto.IsAsc);

            var workflows = await _unitOfWork.GetRepository<Workflow>().GetPagingListAsync(
                predicate: predicate,
                orderBy: orderBy,
                page: workflowQueryDto.Page,
                size: workflowQueryDto.Size,
                include: x => x.Include(x => x.Steps)
            );

            var workflowsDto = _mapper.Map<Paginate<WorkflowDto>>(workflows);

            LogMessage(LogLevel.Information, "Out GetWorkflows");

            return new BaseResult<WorkflowQueryDto, Paginate<WorkflowDto>>()
            {
                IsSuccess = true,
                Message = MessageUtil.ReadSuccess<Workflow>(),
                Request = workflowQueryDto,
                Response = workflowsDto,
                StatusCode = StatusCodes.Status200OK
            };
        }

        public async Task<BaseResult<string, WorkflowDto>> GetWorkflow(string workflowId)
        {
            LogMessage(LogLevel.Information, "In GetWorkflow", workflowId);

            var workflow = await _unitOfWork.GetRepository<Workflow>()
                .SingleOrDefaultAsync(
                    predicate: w => w.WorkflowId == workflowId,
                    include: x => x.Include(x => x.Steps)
                );


            if (workflow == null)
            {
                return new BaseResult<string, WorkflowDto>
                {
                    IsSuccess = false,
                    Message = MessageUtil.NotFound<Workflow>(),
                    StatusCode = StatusCodes.Status404NotFound,
                    Request = workflowId,
                    Response = null
                };
            }

            if (workflow.Steps is not null)
            {
                workflow.Steps = workflow.Steps.OrderBy(s => s.Sequence).ToList();
            }

            var workflowDto = _mapper.Map<WorkflowDto>(workflow);

            if (workflowDto.ProductId is not null)
            {
                var product = await _unitOfWork.GetRepository<Product>().SingleOrDefaultAsync(
                    predicate: x => x.ProductId == workflowDto.ProductId);
                workflowDto.Product = _mapper.Map<ProductDto>(product);
            }

            if (workflowDto.Steps.Count > 0)
            {
                foreach (var step in workflowDto.Steps)
                {
                    var deviceModel = await _unitOfWork.GetRepository<DeviceModel>().SingleOrDefaultAsync(
                        predicate: x => x.DeviceModelId == step.DeviceModelId,
                        include: x => x.Include(x => x.DeviceType)
                            .Include(x => x.DeviceFunctions).ThenInclude(x => x.FunctionParameters)
                    );
                    var deviceModelDto = _mapper.Map<DeviceModelDto>(deviceModel);
                    step.DeviceModel = deviceModelDto;
                }
            }

            LogMessage(LogLevel.Information, "Out GetWorkflow");

            return new BaseResult<string, WorkflowDto>
            {
                IsSuccess = true,
                Message = MessageUtil.ReadSuccess<Workflow>(),
                Request = workflowId,
                Response = workflowDto,
                StatusCode = StatusCodes.Status200OK
            };
        }

        public async Task<BaseResult<string, WorkflowDto>> UpdateWorkflow(string workflowId,
            UpdateWorkflowDto updateWorkflowDto)
        {
            LogMessage(LogLevel.Information, "In UpdateWorkflow", updateWorkflowDto);

            var workflow = await _unitOfWork.GetRepository<Workflow>()
                .SingleOrDefaultAsync(
                    predicate: x => x.WorkflowId == workflowId,
                    include: x => x.Include(x => x.Steps)
                );

            if (workflow is null)
            {
                return new BaseResult<string, WorkflowDto>
                {
                    IsSuccess = false,
                    Message = MessageUtil.NotFound<Workflow>(),
                    StatusCode = StatusCodes.Status404NotFound,
                    Request = workflowId,
                    Response = null
                };
            }

            if (workflow.Steps is not null)
            {
                _unitOfWork.GetRepository<Step>().DeleteRange(workflow.Steps);
                // workflow.Steps = null;
            }

            workflow = _mapper.Map(updateWorkflowDto, workflow);

            // Generate WorkflowName nếu chưa có
            if (string.IsNullOrEmpty(workflow.WorkflowName))
            {
                workflow.WorkflowName = WorkflowConverter.GenerateWorkflowName(workflow);
            }

            _unitOfWork.GetRepository<Workflow>().Update(workflow);
            await _unitOfWork.CommitAsync();

            // Reload workflow với steps để regenerate WorkflowJson
            workflow = await _unitOfWork.GetRepository<Workflow>()
                .SingleOrDefaultAsync(
                    predicate: w => w.WorkflowId == workflowId,
                    include: x => x.Include(w => w.Steps)
                );

            if (workflow != null)
            {
                // Regenerate và lưu WorkflowJson
                workflow.WorkflowJson = WorkflowConverter.SerializeWorkflow(workflow);
                await _unitOfWork.CommitAsync();

                // Đồng bộ đến Workflow_Controll
                await SyncWorkflowToControllerAsync(workflow);
            }

            var workflowDto = _mapper.Map<WorkflowDto>(workflow);

            LogMessage(LogLevel.Information, "Out UpdateWorkflow");

            return new BaseResult<string, WorkflowDto>
            {
                IsSuccess = true,
                Message = MessageUtil.UpdateSuccess<Workflow>(),
                StatusCode = StatusCodes.Status202Accepted,
                Response = workflowDto,
                Request = workflowId
            };
        }
        
        /// <summary>
        /// Đồng bộ workflow đến Workflow_Controll
        /// </summary>
        private async Task SyncWorkflowToControllerAsync(Workflow workflow)
        {
            if (_workflowHttpClient == null)
            {
                LogMessage(LogLevel.Warning, "WorkflowHttpClient is not available, skipping sync");
                return;
            }

            try
            {
                // Dùng ConvertToWorkflowJson trực tiếp thay vì deserialize từ WorkflowJson string
                // để tránh JsonElement bị serialize thành {"ValueKind": ...}
                var workflowJson = WorkflowConverter.ConvertToWorkflowJson(workflow);

                if (workflowJson == null || workflowJson.Count == 0)
                {
                    LogMessage(LogLevel.Warning, "Failed to convert workflow to JSON format");
                    return;
                }

                // Đồng bộ các Lua scripts được sử dụng trong workflow
                await SyncLuaScriptsFromWorkflowAsync(workflow);

                var workflowName = workflow.WorkflowName ?? WorkflowConverter.GenerateWorkflowName(workflow);
                var response = await _workflowHttpClient.SyncWorkflowAsync(workflowName, workflowJson);

                if (response.Ok)
                {
                    LogMessage(LogLevel.Information, 
                        "Workflow {WorkflowId} synced successfully to Workflow_Controll as {WorkflowName}",
                        workflow.WorkflowId, workflowName);
                }
                else
                {
                    LogMessage(LogLevel.Warning,
                        "Failed to sync workflow {WorkflowId} to Workflow_Controll: {Message}",
                        workflow.WorkflowId, response.Message);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error syncing workflow {WorkflowId} to Workflow_Controll",
                    workflow.WorkflowId);
            }
        }

        /// <summary>
        /// Đồng bộ các Lua scripts được sử dụng trong workflow xuống thư mục lua_scripts
        /// </summary>
        private async Task SyncLuaScriptsFromWorkflowAsync(Workflow workflow)
        {
            try
            {
                if (workflow.Steps == null || workflow.Steps.Count == 0)
                {
                    return;
                }

                // Extract các lua file names từ workflow steps
                var luaFileNames = new HashSet<string>();
                foreach (var step in workflow.Steps)
                {
                    if (string.IsNullOrWhiteSpace(step.RequestJson))
                        continue;

                    try
                    {
                        var request = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(step.RequestJson);
                        if (request != null && request.ContainsKey("type") && request["type"]?.ToString() == "run_lua")
                        {
                            if (request.ContainsKey("file") && request["file"] != null)
                            {
                                var fileName = request["file"].ToString();
                                if (!string.IsNullOrWhiteSpace(fileName))
                                {
                                    // Đảm bảo có extension .lua
                                    if (!fileName.EndsWith(".lua", StringComparison.OrdinalIgnoreCase))
                                    {
                                        fileName += ".lua";
                                    }
                                    luaFileNames.Add(fileName);
                                }
                            }
                        }
                    }
                    catch
                    {
                        // Skip nếu không parse được
                        continue;
                    }
                }

                if (luaFileNames.Count == 0)
                {
                    return; // Không có lua scripts nào
                }

                // Tìm thư mục lua_scripts trên kiosk (Workflow_Controll)
                var beCwd = Directory.GetCurrentDirectory();
                var beRoot = Directory.GetParent(beCwd)?.FullName;
                var repoRoot = Directory.GetParent(beRoot ?? beCwd)?.FullName;
                var targetLuaDir = Path.Combine(repoRoot ?? beCwd, "Workflow_Controll", "New_code", "ArmController", "lua_scripts");

                if (!Directory.Exists(targetLuaDir))
                {
                    Directory.CreateDirectory(targetLuaDir);
                    LogMessage(LogLevel.Information, "Created lua_scripts directory: {Directory}", targetLuaDir);
                }

                // Tìm thư mục lua_scripts nguồn (có thể là cùng thư mục hoặc từ database)
                var sourceLuaDir = targetLuaDir; // Mặc định dùng cùng thư mục

                // Copy các lua files
                int copied = 0;
                foreach (var fileName in luaFileNames)
                {
                    try
                    {
                        var sourcePath = Path.Combine(sourceLuaDir, fileName);
                        var targetPath = Path.Combine(targetLuaDir, fileName);

                        // Nếu file đã tồn tại trong target, bỏ qua (hoặc có thể overwrite)
                        if (System.IO.File.Exists(sourcePath))
                        {
                            if (!System.IO.File.Exists(targetPath) || 
                                System.IO.File.GetLastWriteTime(sourcePath) > System.IO.File.GetLastWriteTime(targetPath))
                            {
                                System.IO.File.Copy(sourcePath, targetPath, overwrite: true);
                                copied++;
                                LogMessage(LogLevel.Information, "Copied Lua script: {FileName}", fileName);
                            }
                        }
                        else
                        {
                            // Nếu không tìm thấy trong filesystem, thử lấy từ database
                            var luaScript = await _unitOfWork.GetRepository<LuaScript>()
                                .SingleOrDefaultAsync(predicate: x => x.FileName == fileName);

                            if (luaScript != null)
                            {
                                // Ưu tiên lấy từ FileContent trong database
                                if (!string.IsNullOrWhiteSpace(luaScript.FileContent))
                                {
                                    // Ghi file content từ database xuống filesystem
                                    await System.IO.File.WriteAllTextAsync(targetPath, luaScript.FileContent);
                                    copied++;
                                    LogMessage(LogLevel.Information, "Restored Lua script from DB FileContent: {FileName}", fileName);
                                }
                                // Fallback: thử lấy từ RelativePath nếu có
                                else if (!string.IsNullOrWhiteSpace(luaScript.RelativePath))
                                {
                                    var dbSourcePath = Path.IsPathRooted(luaScript.RelativePath) 
                                        ? luaScript.RelativePath 
                                        : Path.Combine(sourceLuaDir, luaScript.RelativePath);

                                    if (System.IO.File.Exists(dbSourcePath))
                                    {
                                        System.IO.File.Copy(dbSourcePath, targetPath, overwrite: true);
                                        copied++;
                                        LogMessage(LogLevel.Information, "Copied Lua script from DB path: {FileName}", fileName);
                                    }
                                    else
                                    {
                                        LogMessage(LogLevel.Warning, "Lua script path not found: {FileName} at {Path}", fileName, dbSourcePath);
                                    }
                                }
                                else
                                {
                                    LogMessage(LogLevel.Warning, "Lua script in DB but no FileContent or RelativePath: {FileName}", fileName);
                                }
                            }
                            else
                            {
                                LogMessage(LogLevel.Warning, "Lua script not found in filesystem or database: {FileName}", fileName);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        LogMessage(LogLevel.Warning, "Failed to copy Lua script {FileName}: {Error}", fileName, ex.Message);
                    }
                }

                if (copied > 0)
                {
                    LogMessage(LogLevel.Information, 
                        "Synced {Count} Lua scripts to {Directory} for workflow {WorkflowId}",
                        copied, targetLuaDir, workflow.WorkflowId);
                }
            }
            catch (Exception ex)
            {
                LogMessage(LogLevel.Warning, 
                    "Error syncing Lua scripts for workflow {WorkflowId}: {Error}",
                    workflow.WorkflowId, ex.Message);
            }
        }

        public async Task<BaseResult<string, WorkflowDto>> RemoveWorkflow(string workflowId)
        {
            LogMessage(LogLevel.Information, "In RemoveWorkflow", workflowId);

            var workflow = await _unitOfWork.GetRepository<Workflow>()
                .SingleOrDefaultAsync(predicate: x => x.WorkflowId == workflowId);

            if (workflow == null)
            {
                return new BaseResult<string, WorkflowDto>
                {
                    IsSuccess = false,
                    Message = MessageUtil.NotFound<Workflow>(),
                    StatusCode = StatusCodes.Status404NotFound
                };
            }

            var kiosk = await _unitOfWork.GetRepository<Kiosk>().SingleOrDefaultAsync(
                predicate: x => x.KioskVersionId == workflow.KioskVersionId
            );

            if (kiosk?.MenuId != null)
            {
                var product = await _unitOfWork.GetRepository<Product>().SingleOrDefaultAsync(
                    predicate: x => x.ProductId == workflow.ProductId
                );

                if (product is not null)
                {
                    var menuProduct = await _unitOfWork.GetRepository<MenuProductMapping>().SingleOrDefaultAsync(
                        predicate: x => x.MenuId == kiosk.MenuId && x.ProductId == product.ParentId
                    );

                    if (menuProduct is not null)
                    {
                        return new BaseResult<string, WorkflowDto>()
                        {
                            IsSuccess = false,
                            Message = MessageUtil.AlreadyUsing<Workflow, Product, Menu, Kiosk>(),
                            Request = workflowId,
                            Response = null,
                            StatusCode = StatusCodes.Status400BadRequest
                        };
                    }
                }
            }

            var steps = await _unitOfWork.GetRepository<Step>()
                .GetListAsync(predicate: x => x.WorkflowId == workflow.WorkflowId);
            _unitOfWork.GetRepository<Step>().DeleteRange(steps);
            _unitOfWork.GetRepository<Workflow>().Delete(workflow);
            await _unitOfWork.CommitAsync();

            LogMessage(LogLevel.Information, "Out RemoveWorkflow");

            return new BaseResult<string, WorkflowDto>
            {
                IsSuccess = true,
                Message = MessageUtil.DeleteSuccess<Workflow>(),
                StatusCode = StatusCodes.Status202Accepted
            };
        }

        public async Task<BaseResult<CreateStepDto, StepDto>> CreateStep(CreateStepDto createStepDto)
        {
            var workflow = await _unitOfWork.GetRepository<Workflow>().SingleOrDefaultAsync(
                predicate: x => x.WorkflowId == createStepDto.WorkflowId
            );

            if (workflow is null)
            {
                return new BaseResult<CreateStepDto, StepDto>()
                {
                    IsSuccess = false,
                    Message = MessageUtil.NotFound<Workflow>(),
                    StatusCode = StatusCodes.Status404NotFound,
                    Request = createStepDto,
                    Response = null
                };
            }

            var callBackWorkflow = await _unitOfWork.GetRepository<Workflow>().SingleOrDefaultAsync(
                predicate: x => x.WorkflowId == createStepDto.CallbackWorkflowId
            );


            if (callBackWorkflow is null)
            {
                return new BaseResult<CreateStepDto, StepDto>()
                {
                    IsSuccess = false,
                    Message = MessageUtil.NotFound<Workflow>(),
                    StatusCode = StatusCodes.Status404NotFound,
                    Request = createStepDto,
                    Response = null
                };
            }

            if (callBackWorkflow.Type != EWorkflowType.Callback.ToString())
            {
                return new BaseResult<CreateStepDto, StepDto>()
                {
                    IsSuccess = false,
                    Message = MessageUtil.Invalid<Workflow>(),
                    StatusCode = StatusCodes.Status404NotFound,
                    Request = createStepDto,
                    Response = null
                };
            }

            var steps = await _unitOfWork.GetRepository<Step>().GetListAsync(
                predicate: x => x.WorkflowId == createStepDto.WorkflowId
            );


            var step = _mapper.Map<Step>(createStepDto);

            await _unitOfWork.GetRepository<Step>().InsertAsync(step);
            await _unitOfWork.CommitAsync();

            var stepDto = _mapper.Map<StepDto>(
                step,
                opts => { opts.Items["Sequence"] = steps.Count; }
            );

            return new BaseResult<CreateStepDto, StepDto>()
            {
                IsSuccess = true,
                Message = MessageUtil.CreateSuccess<Workflow>(),
                StatusCode = StatusCodes.Status201Created,
                Request = createStepDto,
                Response = stepDto
            };
        }

        public async Task<BaseResult<UpdateStepDto, StepDto>> UpdateStep(string stepId, UpdateStepDto updateStepDto)
        {
            var step = await _unitOfWork.GetRepository<Step>()
                .SingleOrDefaultAsync(predicate: x => x.StepId == stepId);

            if (step is null)
            {
                return new BaseResult<UpdateStepDto, StepDto>()
                {
                    IsSuccess = false,
                    Message = MessageUtil.NotFound<Step>(),
                    Request = updateStepDto,
                    Response = null,
                    StatusCode = StatusCodes.Status404NotFound
                };
            }

            step = _mapper.Map(updateStepDto, step);

            _unitOfWork.GetRepository<Step>().Update(step);
            await _unitOfWork.CommitAsync();

            var deviceDto = _mapper.Map<StepDto>(step);

            return new BaseResult<UpdateStepDto, StepDto>()
            {
                IsSuccess = true,
                Message = MessageUtil.UpdateSuccess<Step>(),
                Request = updateStepDto,
                Response = deviceDto,
                StatusCode = StatusCodes.Status202Accepted
            };
        }

        public async Task<BaseResult<string, StepDto>> RemoveStep(string stepId)
        {
            var step = await _unitOfWork.GetRepository<Step>()
                .SingleOrDefaultAsync(predicate: x => x.StepId == stepId);

            if (step is null)
            {
                return new BaseResult<string, StepDto>()
                {
                    IsSuccess = false,
                    Message = MessageUtil.NotFound<Step>(),
                    Request = stepId,
                    Response = null,
                    StatusCode = StatusCodes.Status404NotFound
                };
            }

            _unitOfWork.GetRepository<Step>().Delete(step);

            return new BaseResult<string, StepDto>()
            {
                IsSuccess = true,
                Message = MessageUtil.DeleteSuccess<Step>(),
                Request = stepId,
                Response = null,
                StatusCode = StatusCodes.Status202Accepted
            };
        }

        public async Task<BaseResult<CreateWorkflowDto, WorkflowDto>> CreateWorkflow(
            CreateWorkflowDto createWorkflowDto)
        {
            LogMessage(LogLevel.Information, "In CreateWorkflow", createWorkflowDto);
            if (!string.IsNullOrEmpty(createWorkflowDto.ProductId))
            {
                var productExist = await _unitOfWork.GetRepository<Product>()
                    .SingleOrDefaultAsync(
                        predicate: x => x.ProductId == createWorkflowDto.ProductId,
                        include: x => x.Include(x => x.Workflows)
                    );
                if (productExist == null)
                {
                    return new BaseResult<CreateWorkflowDto, WorkflowDto>
                    {
                        IsSuccess = false,
                        Message = MessageUtil.NotFound<Product>(),
                        StatusCode = StatusCodes.Status409Conflict,
                        Request = createWorkflowDto,
                    };
                }

                if (productExist.Workflows is not null && productExist.Workflows.Count != 0)
                {
                    return new BaseResult<CreateWorkflowDto, WorkflowDto>
                    {
                        IsSuccess = false,
                        Message = MessageUtil.AlreadyExists<Workflow>(),
                        StatusCode = StatusCodes.Status400BadRequest,
                        Request = createWorkflowDto,
                    };
                }
            }

            foreach (var stepDto in createWorkflowDto.Steps)
            {
                if (!string.IsNullOrEmpty(stepDto.CallbackWorkflowId))
                {
                    var isCallbackWorkflowIdExist = await _unitOfWork.GetRepository<Workflow>()
                        .SingleOrDefaultAsync(predicate: x => x.WorkflowId == stepDto.CallbackWorkflowId);
                    if (isCallbackWorkflowIdExist == null)
                    {
                        return new BaseResult<CreateWorkflowDto, WorkflowDto>
                        {
                            IsSuccess = false,
                            Message = MessageUtil.NotFound<Workflow>(),
                            StatusCode = StatusCodes.Status404NotFound,
                            Request = createWorkflowDto,
                        };
                    }

                    if (isCallbackWorkflowIdExist.Type != EWorkflowType.Callback.ToString())
                    {
                        return new BaseResult<CreateWorkflowDto, WorkflowDto>
                        {
                            IsSuccess = false,
                            Message = MessageUtil.Invalid<Workflow>(),
                            StatusCode = StatusCodes.Status400BadRequest,
                            Request = createWorkflowDto,
                        };
                    }
                }
            }


            var workflow = _mapper.Map<Workflow>(createWorkflowDto);

            var steps = workflow.Steps;
            workflow.Steps = null;

            // Generate WorkflowName nếu chưa có
            workflow.WorkflowName = WorkflowConverter.GenerateWorkflowName(workflow);

            await _unitOfWork.GetRepository<Workflow>().InsertAsync(workflow);
            await _unitOfWork.CommitAsync();

            if (steps!.Count > 0)
            {
                // Set WorkflowId cho các steps
                foreach (var step in steps)
                {
                    step.WorkflowId = workflow.WorkflowId;
                }
                
                await _unitOfWork.GetRepository<Step>().InsertRangeAsync(steps);
                await _unitOfWork.CommitAsync();
            }

            // Reload workflow với steps để generate WorkflowJson
            workflow = await _unitOfWork.GetRepository<Workflow>()
                .SingleOrDefaultAsync(
                    predicate: w => w.WorkflowId == workflow.WorkflowId,
                    include: x => x.Include(w => w.Steps)
                );

            if (workflow != null)
            {
                // Generate và lưu WorkflowJson
                workflow.WorkflowJson = WorkflowConverter.SerializeWorkflow(workflow);
                await _unitOfWork.CommitAsync();

                // Đồng bộ đến Workflow_Controll
                await SyncWorkflowToControllerAsync(workflow);
            }

            var workflowDto = _mapper.Map<WorkflowDto>(workflow);
            var stepInWorkflowDto = _mapper.Map<List<StepInsideDto>>(steps);
            workflowDto.Steps = stepInWorkflowDto;

            return new BaseResult<CreateWorkflowDto, WorkflowDto>
            {
                IsSuccess = true,
                Message = MessageUtil.CreateSuccess<Workflow>(),
                StatusCode = StatusCodes.Status200OK,
                Request = createWorkflowDto,
                Response = workflowDto
            };
        }

        public async Task<BaseResult<ReorderStepDto, List<StepDto>>> ReorderStep(
            string workflowId,
            ReorderStepDto reorderStepDto
        )
        {
            var steps = await _unitOfWork.GetRepository<Step>().GetListAsync(
                predicate: x => x.WorkflowId == workflowId,
                orderBy: q => q.OrderBy(x => x.Sequence)
            );

            var list = steps.ToList();

            var dragItem = list.FirstOrDefault(x => x.StepId == reorderStepDto.DragStepId);
            var targetItem = list.FirstOrDefault(x => x.StepId == reorderStepDto.TargetStepId);

            if (dragItem is null)
            {
                return new BaseResult<ReorderStepDto, List<StepDto>>
                {
                    IsSuccess = false,
                    Message = "Drag or target item not found",
                    Request = reorderStepDto,
                    Response = null,
                    StatusCode = StatusCodes.Status404NotFound
                };
            }

            if (targetItem is null)
            {
                return new BaseResult<ReorderStepDto, List<StepDto>>
                {
                    IsSuccess = false,
                    Message = "Drag or target item not found",
                    Request = reorderStepDto,
                    Response = null,
                    StatusCode = StatusCodes.Status404NotFound
                };
            }

            // Remove drag item temporarily
            list.Remove(dragItem);

            // Find index of target item
            var targetIndex = list.IndexOf(targetItem);
            var insertIndex = reorderStepDto.InsertAfter ? targetIndex + 1 : targetIndex;

            // Insert drag item to new position
            list.Insert(insertIndex, dragItem);

            // Reassign DisplayOrder
            for (int i = 0; i < list.Count; i++)
            {
                list[i].Sequence = i + 1;
                _unitOfWork.GetRepository<Step>().Update(list[i]);
            }

            await _unitOfWork.CommitAsync();

            var stepDtos = _mapper.Map<List<StepDto>>(steps);

            return new BaseResult<ReorderStepDto, List<StepDto>>
            {
                IsSuccess = true,
                Message = MessageUtil.UpdateSuccess<Product>(),
                Request = reorderStepDto,
                Response = stepDtos,
                StatusCode = StatusCodes.Status200OK
            };
        }
    }
}