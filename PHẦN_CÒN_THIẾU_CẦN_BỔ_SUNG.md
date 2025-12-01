# Phần Còn Thiếu - Bổ Sung Cho Checklist

## ❗ Các Phần Quan Trọng Chưa Được Liệt Kê Đầy Đủ

---

## 📝 1. DTOs CẦN TẠO MỚI

### 1.1. **WorkflowExecution DTOs**
Tạo folder: `Services/Dtos/WorkflowExecution/`

#### **CreateWorkflowExecutionDto.cs**
```csharp
public class CreateWorkflowExecutionDto
{
    public string WorkflowId { get; set; }
    public string OrderId { get; set; }
    public string? ProductId { get; set; }
    public string WorkflowName { get; set; }
    public string? CallbackUrl { get; set; }
    public Dictionary<string, object>? Parameters { get; set; }
}
```

#### **WorkflowExecutionDto.cs**
```csharp
public class WorkflowExecutionDto
{
    public string ExecutionId { get; set; }
    public string RunId { get; set; }
    public string WorkflowId { get; set; }
    public string? OrderId { get; set; }
    public string WorkflowName { get; set; }
    public string Status { get; set; }
    public DateTime? QueuedDate { get; set; }
    public DateTime? StartedDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public DateTime? FailedDate { get; set; }
    public string? ErrorMessage { get; set; }
    public object? ResultsJson { get; set; }
    public int EstimatedTimeSeconds { get; set; }
}
```

#### **WorkflowExecutionQueryDto.cs**
```csharp
public class WorkflowExecutionQueryDto : PaginationDto
{
    public string? OrderId { get; set; }
    public string? WorkflowId { get; set; }
    public string? Status { get; set; }
    public string? RunId { get; set; }
}
```

### 1.2. **WorkflowCallback DTOs**
Tạo folder: `Services/Dtos/WorkflowCallback/`

#### **WorkflowCallbackDto.cs** (nhận từ Workflow_Controll)
```csharp
public class WorkflowCallbackDto
{
    public string RunId { get; set; }
    public string OrderId { get; set; }
    public string WorkflowName { get; set; }
    public string Status { get; set; } // "completed" | "failed"
    public string? CompletedAt { get; set; } // ISO 8601 string
    public string? FailedAt { get; set; } // ISO 8601 string
    public string? Error { get; set; }
    public List<WorkflowStepResultDto>? Results { get; set; }
}

public class WorkflowStepResultDto
{
    public string Step { get; set; }
    public object Response { get; set; }
}
```

### 1.3. **WorkflowHttpClient DTOs**
Tạo folder: `Services/Dtos/WorkflowHttpClient/`

#### **WorkflowRunRequestDto.cs**
```csharp
public class WorkflowRunRequestDto
{
    public string WorkflowName { get; set; }
    public string OrderId { get; set; }
    public string? CallbackUrl { get; set; }
    public Dictionary<string, object>? Params { get; set; }
}
```

#### **WorkflowRunResponseDto.cs**
```csharp
public class WorkflowRunResponseDto
{
    public bool Ok { get; set; }
    public string? RunId { get; set; }
    public string? WorkflowName { get; set; }
    public string? Status { get; set; }
    public int? EstimatedTime { get; set; }
    public string? Message { get; set; }
}
```

#### **WorkflowStatusResponseDto.cs**
```csharp
public class WorkflowStatusResponseDto
{
    public bool Ok { get; set; }
    public string? RunId { get; set; }
    public string? Status { get; set; }
    public List<WorkflowStepResultDto>? Results { get; set; }
    public string? Message { get; set; }
}
```

---

## ⚙️ 2. CONFIGURATION - Cần Thêm Vào appsettings.json

### 2.1. **Thêm WorkflowController Config**
```json
{
  "WorkflowController": {
    "BaseUrl": "http://localhost:8003",
    "TimeoutSeconds": 30,
    "RetryCount": 3
  },
  "BaseUrl": "http://localhost:7554"  // Cho callback URL
}
```

---

## 🔧 3. HTTP CLIENT SERVICES - Cần Tạo

### 3.1. **IWorkflowHttpClient.cs** - Interface
```csharp
// Services/Interfaces/IWorkflowHttpClient.cs
public interface IWorkflowHttpClient
{
    Task<WorkflowRunResponseDto> RunWorkflowByNameAsync(
        string workflowName, 
        string orderId, 
        string? callbackUrl = null, 
        Dictionary<string, object>? parameters = null);
    
    Task<WorkflowStatusResponseDto> GetWorkflowStatusAsync(string runId);
}
```

### 3.2. **WorkflowHttpClient.cs** - Implementation
```csharp
// Services/HttpClients/WorkflowHttpClient.cs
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
        
        var baseUrl = _configuration["WorkflowController:BaseUrl"];
        _httpClient.BaseAddress = new Uri(baseUrl);
        _httpClient.Timeout = TimeSpan.FromSeconds(
            _configuration.GetValue<int>("WorkflowController:TimeoutSeconds", 30)
        );
    }
    
    // Implement methods...
}
```

### 3.3. **Register trong ServicesDependency.cs**
```csharp
// Thêm vào AddServices() hoặc tạo method riêng:
public static void AddWorkflowHttpClient(this IServiceCollection services, IConfiguration configuration)
{
    services.AddHttpClient<IWorkflowHttpClient, WorkflowHttpClient>(client =>
    {
        var baseUrl = configuration["WorkflowController:BaseUrl"];
        client.BaseAddress = new Uri(baseUrl);
        client.Timeout = TimeSpan.FromSeconds(
            configuration.GetValue<int>("WorkflowController:TimeoutSeconds", 30)
        );
    });
}
```

---

## 🗄️ 4. MIGRATION FILES - Cần Tạo

### 4.1. **Migration cho Workflow Table**
```bash
dotnet ef migrations add AddWorkflowFieldsForWorkflowController \
    --project AutomaticBrewingCoffee.Main/Domains \
    --startup-project AutomaticBrewingCoffee.Main/APIs
```

Cần thêm:
- WorkflowName
- WorkflowJson
- IsActive
- Version

### 4.2. **Migration cho Step Table**
```bash
dotnet ef migrations add AddStepFieldsForWorkflowController
```

Cần thêm:
- System
- Timeout
- RequestJson

### 4.3. **Migration cho Order Table**
```bash
dotnet ef migrations add AddWorkflowExecutionFieldsToOrder
```

Cần thêm:
- WorkflowExecutionId
- WorkflowRunId

### 4.4. **Migration tạo WorkflowExecution Table**
```bash
dotnet ef migrations add CreateWorkflowExecutionTable
```

---

## 🗑️ 5. SUBSCRIBERS - Cần Xóa (Chi Tiết)

### 5.1. **Services/CapRabbitMQ/Subscribers/** - XÓA TOÀN BỘ
- ✅ `EmailCapSubscriber.cs`
- ✅ `NotificationCapSubscriber.cs`
- ✅ `OrderCapSubscriber.cs`
- ✅ `PaymentCapSubscriber.cs`

### 5.2. **Xóa Registration trong ServicesDependency.cs**
Tìm và xóa các dòng register subscribers:
```csharp
// XÓA các dòng như:
services.AddScoped<EmailCapSubscriber>();
services.AddScoped<NotificationCapSubscriber>();
// ...
```

---

## 📢 6. NOTIFICATION - Cần Xử Lý Trực Tiếp

### 6.1. **NotificationService - Kiểm Tra**
Kiểm tra `Services/Implements/NotificationService.cs`:
- ✅ Có method để gửi notification trực tiếp không?
- ✅ Có dùng SignalR không?
- ✅ Nếu chưa có, cần tạo method `SendNotificationDirectly()`

### 6.2. **Thay Thế RabbitMQ Publisher bằng Direct Call**
Trong các service (OrderService, AuthService, etc.):
```csharp
// THAY VÌ:
await _capPublisher.PublishAsync(NotificationCapTopic.NotificationOrder, ...);

// THÀNH:
await _notificationService.SendNotificationAsync(new NotificationDto { ... });
// hoặc
await _notificationHub.Clients.All.SendAsync("OrderCompleted", orderDto);
```

---

## 🔄 7. BACKGROUND JOBS - Cần Kiểm Tra

### 7.1. **Hangfire Jobs**
Kiểm tra `Services/BackgroundJobs/`:
- ✅ `PaymentExpiredJob.cs` - Có dùng CAP/RabbitMQ không?
- ✅ `SyncTaskSyncedJob.cs` - Có dùng CAP/RabbitMQ không?
- ✅ `SyncEventSyncedJob.cs` - Có dùng CAP/RabbitMQ không?

Nếu có, cần sửa để xử lý trực tiếp.

---

## 📊 8. MAPPERS - Cần Tạo

### 8.1. **WorkflowExecutionMapper.cs**
Tạo: `APIs/Mappers/WorkflowExecutionMapper.cs`
```csharp
public class WorkflowExecutionMapper : Profile
{
    public WorkflowExecutionMapper()
    {
        CreateMap<WorkflowExecution, WorkflowExecutionDto>();
        CreateMap<CreateWorkflowExecutionDto, WorkflowExecution>();
    }
}
```

---

## 🎯 9. INTERFACES - Cần Tạo

### 9.1. **IWorkflowExecutionService.cs**
Đã có trong document chính, nhưng cần đầy đủ:
```csharp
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
```

---

## 📍 10. CONTROLLER ENDPOINTS - Chi Tiết

### 10.1. **WorkflowCallbackController.cs** - Đầy Đủ
```csharp
[Route($"{ApiEndpointsConstant.API_ENDPOINT}/workflow-callback")]
[ApiController]
public class WorkflowCallbackController : ControllerBase
{
    private readonly IWorkflowExecutionService _workflowExecutionService;
    private readonly IOrderService _orderService;
    private readonly INotificationService _notificationService;
    
    [HttpPost]
    public async Task<ActionResult> HandleCallback([FromBody] WorkflowCallbackDto dto)
    {
        // 1. Update WorkflowExecution
        // 2. Update Order status
        // 3. Send notification
        // 4. Return success
    }
    
    [HttpGet("{runId}/status")]
    public async Task<ActionResult> GetStatus(string runId)
    {
        // Get execution status
    }
}
```

### 10.2. **WorkflowExecutionController.cs** - MỚI (Optional)
Nếu muốn có API để query executions:
```csharp
[Route($"{ApiEndpointsConstant.API_ENDPOINT}/workflow-executions")]
[ApiController]
public class WorkflowExecutionController : ControllerBase
{
    private readonly IWorkflowExecutionService _workflowExecutionService;
    
    [HttpGet]
    public async Task<ActionResult> GetExecutions([FromQuery] WorkflowExecutionQueryDto query)
    {
        // Get list of executions
    }
    
    [HttpGet("{executionId}")]
    public async Task<ActionResult> GetExecution(string executionId)
    {
        // Get single execution
    }
}
```

---

## 🔗 11. REGISTRATION - ServicesDependency.cs

### 11.1. **Thêm vào AddServices()**
```csharp
services.AddScoped<IWorkflowExecutionService, WorkflowExecutionService>();
services.AddWorkflowHttpClient(configuration);  // Nếu tạo extension method
```

### 11.2. **Thêm vào Program.cs**
```csharp
builder.Services.AddWorkflowHttpClient(configuration);  // Sau AddServices()
```

---

## 📦 12. PACKAGES - Kiểm Tra Cần Thiết

### 12.1. **HTTP Client đã có sẵn trong .NET Core**
- ✅ `System.Net.Http.Json` - Đã có sẵn
- ✅ `Microsoft.Extensions.Http` - Đã có sẵn

### 12.2. **Không cần thêm package mới cho HTTP Client**

---

## ✅ 13. CHECKLIST BỔ SUNG (Updated)

### Priority 1 (Bắt buộc):
- [x] **Tạo DTOs cho WorkflowExecution** (Create, Dto, Query) ✅
- [x] **Tạo DTOs cho WorkflowCallback** (CallbackDto, StepResultDto) ✅
- [x] **Tạo DTOs cho WorkflowHttpClient** (Request, Response, Status) ✅
- [x] **Thêm config WorkflowController vào appsettings.json** ✅
- [x] **Thêm config BaseUrl vào appsettings.json** ✅
- [x] **Tạo IWorkflowHttpClient interface** ✅
- [x] **Tạo WorkflowHttpClient implementation** ✅
- [x] **Register WorkflowHttpClient trong ServicesDependency** ✅
- [x] **Tạo WorkflowExecutionMapper** ✅
- [x] **Tạo Migration files** (1 migration tổng hợp thay vì 4 migrations riêng) ✅
- [x] **Tạo WorkflowCallbackController** ✅
- [x] **Xóa Subscribers** (đã xóa folder CapRabbitMQ) ✅

### Priority 2 (Quan trọng):
- [ ] **Kiểm tra và sửa NotificationService** (thêm method direct send nếu chưa có) ⚠️ Cần kiểm tra
- [ ] **Kiểm tra và sửa BackgroundJobs** (remove CAP/RabbitMQ nếu có) ⚠️ Cần kiểm tra
- [ ] **Tạo WorkflowExecutionController** (optional, nếu cần API query) ⚠️ Optional
- [ ] **Test HTTP client connection đến Workflow_Controll** ⚠️ Cần test

### Priority 3 (Cleanup):
- [ ] **Update Swagger documentation** ⚠️ Optional
- [ ] **Update API documentation** ⚠️ Optional

---

*Tài liệu bổ sung này liệt kê các phần còn thiếu chưa được đề cập trong document chính*

