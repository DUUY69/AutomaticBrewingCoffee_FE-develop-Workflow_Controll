# Danh Sách Chi Tiết Các Phần Cần Sửa

## 🔴 Loại Bỏ Redis, RabbitMQ, Azure IoT Hub

## 📌 LƯU Ý QUAN TRỌNG

**CHỈ SỬ DỤNG SQL SERVER** - Không dùng các database khác như CosmosDB, MongoDB, hay bất kỳ NoSQL database nào. Tất cả dữ liệu lưu trong SQL Server.

**CHẠY LOCAL** - Hệ thống chỉ chạy local, không cần động gì đến Cloudflare.

**Supabase hiện tại:** Đang dùng cho file storage (upload images). Có thể:
- **Option 1**: Giữ lại Supabase chỉ cho file storage (không ảnh hưởng đến database)
- **Option 2**: Thay thế Supabase bằng SQL Server FileStream hoặc Azure Blob Storage hoặc local storage

**Cloudflare:** KHÔNG CẦN THAY ĐỔI - Giữ nguyên như cũ, chỉ dùng khi deploy lên production.

---

## 📦 1. DEPENDENCIES & PACKAGES - Cần Xóa

### 1.1. **Services.csproj**
```xml
<!-- Xóa các package sau: -->
<PackageReference Include="StackExchange.Redis" Version="2.8.31" />
<PackageReference Include="DotNetCore.CAP" Version="8.3.5" />
<PackageReference Include="DotNetCore.CAP.Dashboard" Version="8.3.5" />
<PackageReference Include="DotNetCore.CAP.RabbitMQ" Version="8.3.5" />
<PackageReference Include="DotNetCore.CAP.SqlServer" Version="8.3.5" />
<PackageReference Include="Microsoft.Azure.Devices" Version="1.40.0" />
```

### 1.2. **Domains.csproj**
```xml
<!-- Xóa: -->
<PackageReference Include="EFCoreSecondLevelCacheInterceptor.StackExchange.Redis" Version="5.2.4" />
```

### 1.3. **Services.Tests.csproj**
```xml
<!-- Xóa: -->
<PackageReference Include="Testcontainers.Redis" Version="4.4.0" />
```

### 1.4. **docker-compose.yml**
```yaml
# Xóa toàn bộ service redis:
redis:
  image: redis
  container_name: redis
  # ... và các references đến redis
```

---

## 🗂️ 2. FOLDERS & FILES - Cần Xóa Hoặc Thay Thế

### 2.1. **Services/Redis/** - XÓA TOÀN BỘ
- ✅ `Services/Redis/IRedisService.cs`
- ✅ `Services/Redis/RedisService.cs`

### 2.2. **Services/CapRabbitMQ/** - XÓA TOÀN BỘ
- ✅ `Services/CapRabbitMQ/Messages/` (toàn bộ thư mục)
- ✅ `Services/CapRabbitMQ/Subscribers/` (toàn bộ thư mục)
- ✅ `Services/CapRabbitMQ/Topics/` (toàn bộ thư mục)

### 2.3. **Services/AzureIotHub/** - XÓA TOÀN BỘ
- ✅ `Services/AzureIotHub/HostSender.cs`
- ✅ `Services/AzureIotHub/DeviceManager.cs`

---

## 🔧 3. CONFIGURATION FILES - Cần Sửa

### 3.1. **Program.cs**
```csharp
// XÓA các dòng:
builder.Services.AddRabbitMQCap(configuration);  // Dòng 26
builder.Services.AddRedis(configuration);        // Dòng 31
builder.Services.AddAzureHub(configuration);     // Dòng 41
```

### 3.2. **appsettings.json**
```json
{
  // XÓA các section sau:
  "Redis": { ... },
  "RabbitMQ": { ... },
  "CAP": { ... },
  "AzureIotHub": { ... }
}
```

### 3.3. **appsettings.Development.json**
```json
{
  // XÓA các section về Redis, RabbitMQ, Azure IoT
}
```

---

## 💻 4. EXTENSIONS/SERVICES DEPENDENCY - Cần Sửa

### 4.1. **APIs/Extensions/ServicesDependency.cs**

#### 4.1.1. **AddDatabase() - Sửa phần Redis Cache**
```csharp
// TÌM:
services.AddEFSecondLevelCache(options =>
{
    if (redisAvailable)
    {
        options.UseStackExchangeRedisCacheProvider(redisConfig, TimeSpan.FromMinutes(5));
    }
    else
    {
        options.UseMemoryCacheProvider();
    }
    // ...
});

// THAY THÀNH (chỉ dùng Memory Cache):
services.AddEFSecondLevelCache(options =>
{
    options.UseMemoryCacheProvider();
    options.ConfigureLogging(true)
        .CacheAllQueries(CacheExpirationMode.Absolute, TimeSpan.FromMinutes(30));
});

// XÓA toàn bộ code liên quan đến Redis connection:
// - var endpoint = configuration["Redis:DatabaseCache"]!;
// - var redisConfig = new ConfigurationOptions()...
// - var redisAvailable = false;
// - try/catch block để check Redis
```

#### 4.1.2. **AddServices() - Xóa Redis Service**
```csharp
// XÓA:
services.AddSingleton<IRedisService, RedisService>();
```

#### 4.1.3. **Xóa toàn bộ các methods sau:**
- ✅ `AddRedis()` method (dòng ~334-339)
- ✅ `AddRabbitMQCap()` method (tìm trong file)
- ✅ `AddAzureHub()` method (dòng ~520-...)

---

## 🛠️ 5. SERVICES - Cần Sửa Lớn

### 5.1. **OrderService.cs** - SỬA ĐỔI LỚN

#### 5.1.1. **Constructor - Xóa Dependencies**
```csharp
// XÓA:
private readonly ICapPublisher _capPublisher;
private readonly IRedisService _redisService;

// XÓA khỏi constructor parameters:
ICapPublisher capPublisher,
IRedisService redisService,

// XÓA khỏi assignment:
_capPublisher = capPublisher;
_redisService = redisService;
```

#### 5.1.2. **CreateOrder() - Thay Đổi Logic**

**5.1.2.1. Xóa Redis cho OrderCode**
```csharp
// TÌM:
var orderCode = await OrderCodeHelper.GenerateOrderCodeAsync(
    _redisService,
    orgCode,
    storeId,
    kioskId
);

// THAY THÀNH (dùng database sequence hoặc GUID):
// Option 1: Dùng database sequence
var orderCode = await GenerateOrderCodeFromDatabaseAsync(orgCode, storeId, kioskId);

// Option 2: Dùng GUID-based
var orderCode = $"{orgCode}-{storeId}-{kioskId}-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString().Substring(0, 8)}";
```

**5.1.2.2. Xóa RabbitMQ/CAP Publisher Calls**
```csharp
// XÓA tất cả các dòng:
await _capPublisher.PublishAsync(NotificationCapTopic.NotificationKiosk, ...);
await _capPublisher.PublishDelayAsync(PaymentCapTopic.PaymentVNPAYCallback, ...);
await _capPublisher.PublishDelayAsync(PaymentCapTopic.PaymentMPOSCallback, ...);
await _capPublisher.PublishAsync(PaymentCapTopic.PaymentMPOSCallback, ...);
await _capPublisher.PublishAsync(PaymentCapTopic.PaymentVNPAYCallback, ...);
await _capPublisher.PublishAsync(OrderCapTopic.OrderKioskFailCallback, ...);
await _capPublisher.PublishAsync(NotificationCapTopic.NotificationOrder, ...);
await _capPublisher.PublishAsync(OrderCapTopic.OrderKioskCompleteCallback, ...);
```

**5.1.2.3. Thay Thế Workflow Execution Logic**
```csharp
// THAY VÌ gửi message qua RabbitMQ, gọi trực tiếp HTTP API:

// SAU KHI tạo Order thành công và Payment success:
// 1. Tạo WorkflowExecution record trong DB
// 2. Gọi Workflow_Controll API: POST /api/run-by-name
// 3. Lưu run_id vào WorkflowExecution và Order

// Ví dụ:
var workflowExecution = new WorkflowExecution
{
    ExecutionId = Guid.NewGuid().ToString(),
    RunId = $"wf_{order.OrderId}_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}",
    WorkflowId = workflow.WorkflowId,
    OrderId = order.OrderId,
    WorkflowName = workflow.WorkflowName,
    Status = "queued",
    CallbackUrl = $"{_configuration["BaseUrl"]}/api/v1/workflow-callback"
};

await _unitOfWork.GetRepository<WorkflowExecution>().InsertAsync(workflowExecution);
await _unitOfWork.SaveChangesAsync();

// Gọi Workflow_Controll
var workflowControllerUrl = _configuration["WorkflowController:BaseUrl"];
var response = await _httpClient.PostAsJsonAsync(
    $"{workflowControllerUrl}/api/run-by-name",
    new
    {
        workflow_name = workflow.WorkflowName,
        order_id = order.OrderId,
        callback_url = workflowExecution.CallbackUrl,
        params = new { /* parameters if any */ }
    }
);
```

#### 5.1.3. **HandleOrderCompleteCallback() - Sửa Logic**
```csharp
// THAY VÌ publish qua RabbitMQ:
// await _capPublisher.PublishAsync(...);

// THỰC HIỆN trực tiếp:
public async Task<BaseResult<object, object>> HandleOrderCompleteCallback(
    OrderKioskCompleteCallbackDto orderCompleteCallbackDto)
{
    // 1. Update WorkflowExecution status = "completed"
    // 2. Update Order status = "Completed"
    // 3. Update Order.CompletedDate
    // 4. Send Notification trực tiếp (nếu cần) thay vì qua RabbitMQ
    
    var execution = await _unitOfWork.GetRepository<WorkflowExecution>()
        .SingleOrDefaultAsync(x => x.OrderId == orderCompleteCallbackDto.OrderId);
    
    if (execution != null)
    {
        execution.Status = "completed";
        execution.CompletedDate = DateTime.UtcNow;
    }
    
    var order = await _unitOfWork.GetRepository<Order>()
        .SingleOrDefaultAsync(x => x.OrderId == orderCompleteCallbackDto.OrderId);
    
    if (order != null)
    {
        order.Completed(orderCompleteCallbackDto.OrderId);
    }
    
    await _unitOfWork.SaveChangesAsync();
    
    // Gửi notification trực tiếp (không qua RabbitMQ)
    await SendNotificationDirectly(new NotificationOrderMessage { ... });
    
    return new BaseResult<object, object>() { IsSuccess = true, ... };
}
```

#### 5.1.4. **HandleOrderFailCallback() - Tương Tự**
```csharp
// THAY VÌ publish qua RabbitMQ, xử lý trực tiếp như HandleOrderCompleteCallback
```

#### 5.1.5. **HandleMPOSPaymentCallback() - Sửa Logic**
```csharp
// XÓA:
await _capPublisher.PublishAsync(PaymentCapTopic.PaymentMPOSCallback, ...);

// THAY THÀNH xử lý trực tiếp:
public async Task<MPOSCallbackResponse> HandleMPOSPaymentCallback(MPOSCallbackRequest request)
{
    var transaction = _mPosClient.ParsePaymentCallbackRequest(request);
    
    // Xử lý payment trực tiếp, không qua RabbitMQ
    await ProcessPaymentCallbackDirectly(transaction);
    
    return new MPOSCallbackResponse() { Message = "Success", ResCode = 200 };
}
```

#### 5.1.6. **HandleVNPAYPaymentCallback() - Tương Tự**
```csharp
// XÓA CAP publisher, xử lý trực tiếp
```

#### 5.1.7. **Xóa Using Statements**
```csharp
// XÓA:
using DotNetCore.CAP;
using Services.CapRabbitMQ.Messages.Notification;
using Services.CapRabbitMQ.Messages.Order;
using Services.CapRabbitMQ.Messages.Payment;
using Services.CapRabbitMQ.Topics;
using Services.Redis;
```

#### 5.1.8. **Thêm HTTP Client cho Workflow_Controll**
```csharp
// THÊM:
using System.Net.Http.Json;

private readonly HttpClient _httpClient;
private readonly IConfiguration _configuration;

// Trong constructor:
_httpClient = httpClientFactory.CreateClient();
_configuration = configuration;
```

---

### 5.2. **AuthService.cs** - Cần Sửa

#### 5.2.1. **Xóa Redis cho Refresh Token**
```csharp
// TÌM tất cả:
_redisService.SetDataAsync(...)
_redisService.GetDataAsync<string>(...)
_redisService.RemoveDataAsync(...)

// THAY THÀNH lưu vào Database hoặc JWT:
// Option 1: Lưu refresh token vào Account table (đã có RefreshToken column)
// Option 2: Sử dụng JWT với long expiry
```

#### 5.2.2. **Xóa CAP Publisher**
```csharp
// XÓA:
await _capPublisher.PublishAsync(NotificationCapTopic.NotificationForceLogout, ...);

// THAY THÀNH gửi notification trực tiếp hoặc qua SignalR
```

#### 5.2.3. **Xóa Dependencies**
```csharp
// XÓA khỏi constructor:
IRedisService redisService,
ICapPublisher capPublisher,

// XÓA:
private readonly IRedisService _redisService;
private readonly ICapPublisher _capPublisher;
```

---

### 5.3. **OrganizationService.cs** - Cần Sửa

#### 5.3.1. **Xóa Email CAP Publisher**
```csharp
// TÌM:
await _capPublisher.PublishAsync(EmailCapTopic.EmailInvitation, ...);

// THAY THÀNH gửi email trực tiếp:
await _emailService.SendInvitationEmailAsync(...);
```

---

### 5.4. **DeviceService.cs** - Cần Sửa

#### 5.4.1. **Xóa Azure IoT Hub**
```csharp
// XÓA:
using Services.AzureIotHub;

// XÓA toàn bộ code liên quan đến Azure IoT Hub:
// - DeviceManager
// - HostSender
// - Các methods gửi message đến Azure IoT Hub
```

#### 5.4.2. **Thay Thế Bằng HTTP Call**
```csharp
// Nếu cần gửi command đến device, thay bằng HTTP call trực tiếp đến device
// hoặc qua Workflow_Controll API
```

---

### 5.5. **KioskService.cs** - Cần Sửa

#### 5.5.1. **Xóa Azure IoT Hub Configuration**
```csharp
// TÌM và XÓA:
var azureServiceConn = _configuration["AzureIotHub:Service"];
// ... và tất cả code liên quan
```

---

### 5.6. **OrderCodeHelper.cs** - Cần Sửa Hoặc Thay Thế

#### 5.6.1. **Thay Redis bằng Database Sequence**
```csharp
// File: Services/Utils/OrderCodeHelper.cs

// XÓA method:
public static async Task<string> NextSequenceAsync(IRedisService redis, ...)

// THAY THÀNH dùng Database:
public static async Task<string> NextSequenceAsync(IUnitOfWork unitOfWork, ...)
{
    // Dùng SQL Server sequence hoặc table counter
    // Hoặc dùng GUID-based approach
}
```

---

## 📝 6. MODELS - Cần Sửa (Theo Document Trước)

### 6.1. **Workflow.cs** - Đã có trong document trước
- ✅ Thêm `WorkflowName`
- ✅ Thêm `WorkflowJson`
- ✅ Thêm `IsActive`
- ✅ Thêm `Version`

### 6.2. **Step.cs** - Đã có trong document trước
- ✅ Thêm `System` (arm/iot)
- ✅ Thêm `Timeout`
- ✅ Thêm `RequestJson`

### 6.3. **Order.cs** - Đã có trong document trước
- ✅ Thêm `WorkflowExecutionId`
- ✅ Thêm `WorkflowRunId`

### 6.4. **WorkflowExecution.cs** - Bảng mới (đã có trong document trước)

---

## 🎯 7. NEW FEATURES - Cần Tạo Mới

### 7.1. **WorkflowCallbackController.cs** - MỚI
```csharp
[Route($"{ApiEndpointsConstant.API_ENDPOINT}/workflow-callback")]
[ApiController]
public class WorkflowCallbackController : ControllerBase
{
    private readonly IOrderService _orderService;
    
    [HttpPost]
    public async Task<ActionResult> HandleCallback([FromBody] WorkflowCallbackDto dto)
    {
        // Nhận callback từ Workflow_Controll
        // Update WorkflowExecution
        // Update Order status
        // Gửi notification (nếu cần)
    }
}
```

### 7.2. **WorkflowExecutionService.cs** - MỚI
```csharp
public interface IWorkflowExecutionService
{
    Task<WorkflowExecutionDto> CreateExecutionAsync(CreateWorkflowExecutionDto dto);
    Task<WorkflowExecutionDto> GetExecutionByRunIdAsync(string runId);
    Task UpdateExecutionStatusAsync(string executionId, string status, object results);
}

public class WorkflowExecutionService : BaseService<WorkflowExecutionService>, IWorkflowExecutionService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    
    // Implement methods để:
    // 1. Tạo WorkflowExecution
    // 2. Gọi Workflow_Controll API
    // 3. Update status
}
```

### 7.3. **WorkflowHttpClient.cs** - MỚI (Optional)
```csharp
// Service wrapper để gọi Workflow_Controll API
public interface IWorkflowHttpClient
{
    Task<WorkflowRunResponse> RunWorkflowByNameAsync(string workflowName, string orderId, string callbackUrl, object? parameters = null);
    Task<WorkflowStatusResponse> GetWorkflowStatusAsync(string runId);
}
```

---

## 🧪 8. TESTS - Cần Sửa

### 8.1. **Services.Tests/TestBase/StartUpTestBase.cs**
```csharp
// XÓA:
using Services.Redis;
using StackExchange.Redis;
using Testcontainers.Redis;

// XÓA:
private readonly RedisContainer _redisContainer;

// XÓA setup Redis container:
_redisContainer = new RedisBuilder()...
await _redisContainer.StartAsync()...
services.AddSingleton<IConnectionMultiplexer>(...);
services.AddScoped<IRedisService, RedisService>();
```

---

## 📋 9. INTERFACES - Cần Xóa

### 9.1. **Services/Interfaces/**
- ❌ Có thể cần xóa các interface liên quan đến Redis (nếu có)

---

## 🔄 10. WORKFLOW EXECUTION FLOW - Thay Đổi Hoàn Toàn

### 10.1. **Flow Cũ (Có RabbitMQ/CAP):**
```
Order Created 
  → Publish OrderCreated event (RabbitMQ)
  → Subscriber nhận event
  → Execute workflow
  → Publish OrderCompleted event
  → Update Order
```

### 10.2. **Flow Mới (HTTP Direct Call):**
```
Order Created + Payment Success
  → Create WorkflowExecution record
  → HTTP POST to Workflow_Controll: /api/run-by-name
  → Workflow_Controll chạy workflow
  → Workflow_Controll callback về BE: /api/v1/workflow-callback
  → Update WorkflowExecution status
  → Update Order status
  → Send Notification (direct, không qua RabbitMQ)
```

---

## ✅ 11. CHECKLIST TỔNG QUAN

### Priority 1 (Bắt buộc):
- [ ] Xóa Redis dependencies và code
- [ ] Xóa RabbitMQ/CAP dependencies và code
- [ ] Xóa Azure IoT Hub dependencies và code
- [ ] Sửa OrderService - Remove Redis cho OrderCode
- [ ] Sửa OrderService - Remove CAP Publisher
- [ ] Sửa AuthService - Remove Redis cho RefreshToken
- [ ] Sửa OrderCodeHelper - Thay Redis bằng Database
- [ ] Tạo WorkflowCallbackController
- [ ] Tạo WorkflowExecutionService
- [ ] Update Models (Workflow, Step, Order, WorkflowExecution)

### Priority 2 (Quan trọng):
- [ ] Sửa Payment callback handlers (MPOS, VNPay)
- [ ] Sửa Order callback handlers (Complete, Fail)
- [ ] Sửa OrganizationService email
- [ ] Sửa DeviceService (remove Azure IoT)
- [ ] Sửa KioskService (remove Azure IoT)
- [ ] Update Program.cs
- [ ] Update ServicesDependency.cs

### Priority 3 (Cleanup):
- [ ] Xóa folders Redis, CapRabbitMQ, AzureIotHub
- [ ] Xóa docker-compose redis service
- [ ] Update appsettings.json
- [ ] Update tests
- [ ] Update documentation

---

## 📋 12. CLOUDFLARE - KHÔNG CẦN THAY ĐỔI

### 12.1. **Lưu Ý Quan Trọng**

**Vì chỉ chạy LOCAL, Cloudflare KHÔNG CẦN THAY ĐỔI gì cả.**

Cloudflare được dùng trong `KioskService` để:
- Tạo Cloudflare Tunnel cho kiosk
- Quản lý DNS records
- Chỉ cần khi deploy lên production và cần expose kiosk ra internet

### 12.2. **Khi Chạy Local**

- ✅ **Giữ nguyên** `AddCloudflareConfig()` trong Program.cs
- ✅ **Giữ nguyên** CloudflareApi service
- ✅ **Giữ nguyên** config trong appsettings.json
- ✅ **Không cần** xóa hay comment code
- ✅ **Không ảnh hưởng** đến chức năng local

### 12.3. **Files Liên Quan (KHÔNG CẦN SỬA)**

- ✅ `Services/Cludflare/` - Giữ nguyên
- ✅ `Program.cs`: `builder.Services.AddCloudflareConfig(configuration);` - Giữ nguyên
- ✅ `ServicesDependency.cs`: `AddCloudflareConfig()` method - Giữ nguyên
- ✅ `KioskService.cs` - Có thể sử dụng CloudflareApi (sẽ không gọi khi local)
- ✅ `appsettings.json`: Section `Cloudflare` - Giữ nguyên

### 12.4. **Khi Nào Cần Cloudflare?**

Chỉ khi:
- Deploy lên production
- Cần expose kiosk ra internet qua Cloudflare Tunnel
- Cần quản lý DNS records tự động

**Khi chạy local, các API calls đến Cloudflare sẽ fail nhưng không ảnh hưởng đến hệ thống chính.**

---

## 📋 13. SUPABASE - XÁC NHẬN MỤC ĐÍCH SỬ DỤNG

### 12.1. **Supabase Hiện Tại**

Supabase đang được sử dụng **CHỈ CHO FILE STORAGE** (upload/download images), **KHÔNG phải database**:
- `Services/Supabase/` - File storage service
- Upload images cho Organization, Product, ProductCategory
- Lưu trữ trong Supabase Storage Buckets

### 12.2. **Quyết Định**

Vì bạn chỉ dùng SQL Server cho database, Supabase chỉ được dùng cho storage:

#### **Option A: Giữ Supabase cho File Storage** (Khuyến nghị nếu đã có setup)
- ✅ Giữ lại `AddSupabase()` trong Program.cs
- ✅ Giữ lại `SupabaseStorageService`
- ✅ Chỉ dùng để upload/download images
- ✅ Database chính vẫn là SQL Server

#### **Option B: Thay Thế Supabase** (Nếu muốn loại bỏ hoàn toàn)

**B.1. Thay bằng Azure Blob Storage:**
```csharp
// Thay ISupabaseStorageService bằng IBlobStorageService
// Sử dụng Azure.Storage.Blobs package
```

**B.2. Thay bằng Local File Storage:**
```csharp
// Lưu files trực tiếp vào server
// Hoặc dùng IIS static files
```

**B.3. Thay bằng SQL Server FileStream (nếu cần):**
```csharp
// Sử dụng SQL Server FileStream feature
// Tuy nhiên không khuyến nghị cho production
```

### 12.3. **Files Liên Quan Supabase**

Nếu **Option A** (Giữ lại):
- ✅ Giữ nguyên `Services/Supabase/`
- ✅ Giữ nguyên `AddSupabase()` trong ServicesDependency.cs
- ✅ Giữ nguyên `Program.cs`: `builder.Services.AddSupabase(configuration);`

Nếu **Option B** (Thay thế):
- ❌ Xóa `Services/Supabase/` folder
- ❌ Xóa `AddSupabase()` method
- ❌ Xóa `builder.Services.AddSupabase(configuration);` trong Program.cs
- ❌ Xóa package `Supabase` từ Services.csproj
- ✅ Tạo service mới cho file storage (BlobStorageService hoặc LocalStorageService)
- ✅ Update `OrganizationService`, `ProductService`, `ProductCategoryService` để dùng service mới

### 12.4. **Services Sử Dụng Supabase**

Cần sửa nếu chọn **Option B**:
- `OrganizationService.cs` - Upload logo
- `ProductService.cs` - Upload product images
- `ProductCategoryService.cs` - Upload category images

---

## ✅ 14. CHECKLIST TỔNG QUAN (Updated)

### Priority 1 (Bắt buộc):
- [ ] Xóa Redis dependencies và code
- [ ] Xóa RabbitMQ/CAP dependencies và code
- [ ] Xóa Azure IoT Hub dependencies và code
- [ ] **Quyết định về Supabase** (Option A hoặc Option B)
- [ ] Sửa OrderService - Remove Redis cho OrderCode
- [ ] Sửa OrderService - Remove CAP Publisher
- [ ] Sửa AuthService - Remove Redis cho RefreshToken
- [ ] Sửa OrderCodeHelper - Thay Redis bằng Database
- [ ] Tạo WorkflowCallbackController
- [ ] Tạo WorkflowExecutionService
- [ ] Update Models (Workflow, Step, Order, WorkflowExecution)

### Priority 2 (Quan trọng):
- [ ] Sửa Payment callback handlers (MPOS, VNPay)
- [ ] Sửa Order callback handlers (Complete, Fail)
- [ ] Sửa OrganizationService email
- [ ] Sửa DeviceService (remove Azure IoT)
- [ ] Sửa KioskService (remove Azure IoT)
- [ ] **Nếu Option B: Thay Supabase bằng storage mới**
- [ ] Update Program.cs
- [ ] Update ServicesDependency.cs
- [ ] **Cloudflare: KHÔNG CẦN SỬA** (chỉ dùng khi deploy production)

### Priority 3 (Cleanup):
- [ ] Xóa folders Redis, CapRabbitMQ, AzureIotHub
- [ ] Xóa docker-compose redis service
- [ ] Update appsettings.json
- [ ] Update tests
- [ ] Update documentation

---

*Tài liệu này liệt kê tất cả các phần cần sửa khi chuyển từ RabbitMQ/Redis/Azure IoT sang HTTP direct calls với Workflow_Controll. **CHỈ DÙNG SQL SERVER cho database.***

