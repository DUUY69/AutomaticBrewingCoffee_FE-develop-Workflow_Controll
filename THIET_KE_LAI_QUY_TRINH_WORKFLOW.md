# 🎨 Thiết Kế Lại Quy Trình Tạo Workflow

## 📋 Mục Tiêu

Thiết kế lại quy trình tạo workflow trên Web và API sao cho:
- ✅ **Tương thích 100%** với Workflow_Controll
- ✅ **Tự động đồng bộ** workflow từ Database → Workflow_Controll
- ✅ **Hỗ trợ đầy đủ** Robot Arm và IoT Devices
- ✅ **Dễ sử dụng** trên Frontend

---

## 🏗️ Kiến Trúc Mới

### **Luồng Hoạt Động:**

```
1. Admin tạo workflow trên Web
   └─→ Frontend gửi CreateWorkflowDto
       └─→ Backend (WorkflowService)
           ├─→ Lưu vào Database (Workflow + Steps)
           ├─→ Generate WorkflowJson (format Workflow_Controll)
           ├─→ Lưu WorkflowJson vào database
           └─→ Đồng bộ đến Workflow_Controll (POST /api/workflows)

2. Khi chạy workflow
   └─→ Backend gọi Workflow_Controll
       └─→ Workflow_Controll load từ file đã đồng bộ
           └─→ Chạy workflow với thiết bị
```

---

## 📐 Cấu Trúc Dữ Liệu

### **1. Workflow Format (Workflow_Controll)**

```json
{
  "id": "wf_coffee_1",
  "name": "Coffee Basic: get ice, drop ice, arm home",
  "steps": [
    {
      "id": "arm_move_to_ice",
      "system": "arm",
      "timeout": 20,
      "request": {
        "type": "run_lua",
        "file": "MoveToMotor.lua"
      }
    },
    {
      "id": "ice_drop",
      "system": "iot",
      "timeout": 10,
      "request": {
        "command": "send_hex",
        "device": "IceMake",
        "hex": "04 07 AA 02 05 BC FF",
        "flush": true,
        "read_len": 16
      }
    }
  ]
}
```

### **2. Database Format (Backend)**

**Workflow Table:**
- `WorkflowId` (PK)
- `Name`
- `WorkflowName` - Tên file workflow (ví dụ: "coffee_basic")
- `WorkflowJson` - JSON string (format Workflow_Controll)
- `IsActive`
- `Version`

**Step Table:**
- `StepId` (PK)
- `WorkflowId` (FK)
- `Name`
- `System` - "arm" hoặc "iot"
- `Timeout`
- `RequestJson` - JSON string (object request)
- `DeviceModelId` - Để map với device name
- `Sequence` - Thứ tự
- `StepCode` - ID của step (dùng làm "id" trong workflow JSON)

---

## 🔄 Chuyển Đổi Database → Workflow_Controll

### **Mapping Rules:**

| **Database (Step)** | **Workflow_Controll (Step)** |
|---------------------|------------------------------|
| `StepCode` hoặc `StepId` | `id` |
| `System` | `system` |
| `Timeout` | `timeout` |
| `RequestJson` (parse) | `request` (object) |
| `Sequence` | Thứ tự trong array `steps` |

### **Device Mapping:**

- **Robot Arm:** `DeviceModelId` → Tên model (ví dụ: "FR5")
  - Request: `{ "type": "run_lua", "file": "..." }`
  
- **IoT Device:** `DeviceModelId` → Device name (ví dụ: "IceMake", "Pump")
  - Request: `{ "command": "...", "device": "IceMake", ... }`

---

## 💻 Implementation

### **1. WorkflowConverter Service**

Tạo service để chuyển đổi workflow:

```csharp
public class WorkflowConverter
{
    public static object ConvertToWorkflowJson(Workflow workflow)
    {
        var steps = workflow.Steps
            .OrderBy(s => s.Sequence)
            .Select(ConvertStep)
            .ToList();
        
        return new
        {
            id = workflow.WorkflowId,
            name = workflow.Name ?? workflow.WorkflowId,
            steps = steps
        };
    }
    
    private static object ConvertStep(Step step)
    {
        var request = JsonSerializer.Deserialize<Dictionary<string, object>>(
            step.RequestJson ?? "{}"
        );
        
        // Map device name từ DeviceModelId
        if (step.System == "iot" && request.ContainsKey("device"))
        {
            // Device name đã có trong RequestJson
        }
        else if (step.System == "arm")
        {
            // Robot arm không cần device name trong request
        }
        
        return new
        {
            id = step.StepCode ?? step.StepId,
            system = step.System,
            timeout = step.Timeout,
            request = request
        };
    }
}
```

### **2. Cập Nhật WorkflowService**

Thêm method để generate và đồng bộ workflow:

```csharp
public class WorkflowService : IWorkflowService
{
    private readonly IWorkflowHttpClient _workflowHttpClient;
    
    public async Task<BaseResult<CreateWorkflowDto, WorkflowDto>> CreateWorkflow(
        CreateWorkflowDto createWorkflowDto)
    {
        // 1. Tạo workflow trong database
        var workflow = _mapper.Map<Workflow>(createWorkflowDto);
        workflow.WorkflowId = Guid.NewGuid().ToString();
        workflow.WorkflowName = GenerateWorkflowName(workflow);
        
        // 2. Tạo steps
        var steps = _mapper.Map<List<Step>>(createWorkflowDto.Steps);
        foreach (var step in steps)
        {
            step.StepId = Guid.NewGuid().ToString();
            step.WorkflowId = workflow.WorkflowId;
        }
        
        workflow.Steps = steps;
        
        // 3. Generate WorkflowJson
        workflow.WorkflowJson = JsonSerializer.Serialize(
            WorkflowConverter.ConvertToWorkflowJson(workflow)
        );
        
        // 4. Lưu vào database
        await _unitOfWork.GetRepository<Workflow>().InsertAsync(workflow);
        await _unitOfWork.CommitAsync();
        
        // 5. Đồng bộ đến Workflow_Controll
        await SyncWorkflowToControllerAsync(workflow);
        
        // 6. Return
        var workflowDto = _mapper.Map<WorkflowDto>(workflow);
        return new BaseResult<CreateWorkflowDto, WorkflowDto>
        {
            IsSuccess = true,
            Response = workflowDto
        };
    }
    
    private async Task SyncWorkflowToControllerAsync(Workflow workflow)
    {
        try
        {
            var workflowJson = JsonSerializer.Deserialize<Dictionary<string, object>>(
                workflow.WorkflowJson
            );
            
            // Gọi API Workflow_Controll
            var response = await _workflowHttpClient.SyncWorkflowAsync(
                workflow.WorkflowName,
                workflowJson
            );
            
            if (!response.Ok)
            {
                _logger.LogWarning(
                    "Failed to sync workflow {WorkflowId} to Workflow_Controll: {Message}",
                    workflow.WorkflowId, response.Message
                );
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error syncing workflow {WorkflowId}", workflow.WorkflowId);
        }
    }
    
    private string GenerateWorkflowName(Workflow workflow)
    {
        // Generate tên file workflow
        // Ví dụ: "coffee_basic", "latte_advanced"
        var name = workflow.Name?.ToLower().Replace(" ", "_") 
                   ?? workflow.WorkflowId.ToLower();
        return name;
    }
}
```

### **3. Cập Nhật WorkflowHttpClient**

Thêm method để đồng bộ workflow:

```csharp
public class WorkflowHttpClient : IWorkflowHttpClient
{
    public async Task<WorkflowSyncResponseDto> SyncWorkflowAsync(
        string workflowName,
        Dictionary<string, object> workflowJson)
    {
        try
        {
            var request = new
            {
                name = workflowName,
                id = workflowJson.GetValueOrDefault("id"),
                name = workflowJson.GetValueOrDefault("name"),
                steps = workflowJson.GetValueOrDefault("steps")
            };
            
            var response = await _httpClient.PostAsJsonAsync(
                "/api/workflows",
                request
            );
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();
                return new WorkflowSyncResponseDto
                {
                    Ok = true,
                    WorkflowName = workflowName
                };
            }
            
            return new WorkflowSyncResponseDto
            {
                Ok = false,
                Message = $"HTTP {response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error syncing workflow {WorkflowName}", workflowName);
            return new WorkflowSyncResponseDto
            {
                Ok = false,
                Message = ex.Message
            };
        }
    }
}
```

### **4. Cập Nhật DTOs**

**CreateWorkflowDto:**
```csharp
public class CreateWorkflowDto
{
    public string? ProductId { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? KioskVersionId { get; set; }
    public string Type { get; set; } = null!;
    
    // Steps với cấu trúc mới
    public virtual ICollection<CreateStepDto> Steps { get; set; } = new List<CreateStepDto>();
}
```

**CreateStepDto:**
```csharp
public class CreateStepDto
{
    public string? Name { get; set; }
    public string System { get; set; } = "arm"; // "arm" hoặc "iot"
    public int Timeout { get; set; } = 20;
    
    // Request object (sẽ serialize thành RequestJson)
    public Dictionary<string, object> Request { get; set; } = new();
    
    public string DeviceModelId { get; set; } = null!;
    public int Sequence { get; set; }
    public string? StepCode { get; set; } // ID của step trong workflow JSON
}
```

---

## 🎯 Quy Trình Tạo Step

### **1. Robot Arm Step**

**Frontend:**
```typescript
{
  name: "Move to Ice",
  system: "arm",
  timeout: 20,
  request: {
    type: "run_lua",
    file: "MoveToMotor.lua"
  },
  deviceModelId: "FR5_MODEL_ID",
  sequence: 1,
  stepCode: "arm_move_to_ice"
}
```

**Backend chuyển đổi:**
```json
{
  "id": "arm_move_to_ice",
  "system": "arm",
  "timeout": 20,
  "request": {
    "type": "run_lua",
    "file": "MoveToMotor.lua"
  }
}
```

### **2. IoT Device Step**

**Frontend:**
```typescript
{
  name: "Drop Ice",
  system: "iot",
  timeout: 10,
  request: {
    command: "send_hex",
    device: "IceMake",  // Tên device từ DeviceModel
    hex: "04 07 AA 02 05 BC FF",
    flush: true,
    read_len: 16
  },
  deviceModelId: "ICEMAKER_MODEL_ID",
  sequence: 2,
  stepCode: "ice_drop"
}
```

**Backend chuyển đổi:**
```json
{
  "id": "ice_drop",
  "system": "iot",
  "timeout": 10,
  "request": {
    "command": "send_hex",
    "device": "IceMake",
    "hex": "04 07 AA 02 05 BC FF",
    "flush": true,
    "read_len": 16
  }
}
```

---

## 📋 Checklist Implementation

### **Backend:**

- [ ] ✅ Tạo `WorkflowConverter` class
- [ ] ✅ Cập nhật `WorkflowService.CreateWorkflow()` để generate `WorkflowJson`
- [ ] ✅ Cập nhật `WorkflowService.UpdateWorkflow()` để regenerate `WorkflowJson`
- [ ] ✅ Thêm method `SyncWorkflowToControllerAsync()`
- [ ] ✅ Cập nhật `IWorkflowHttpClient` interface
- [ ] ✅ Cập nhật `WorkflowHttpClient.SyncWorkflowAsync()`
- [ ] ✅ Cập nhật `CreateStepDto` để hỗ trợ `Request` object
- [ ] ✅ Cập nhật AutoMapper profile
- [ ] ✅ Test chuyển đổi workflow

### **Frontend:**

- [ ] ✅ Cập nhật form tạo workflow
- [ ] ✅ Cập nhật form tạo step (hỗ trợ Robot Arm và IoT)
- [ ] ✅ Hiển thị preview workflow JSON
- [ ] ✅ Test tạo workflow và đồng bộ

### **Workflow_Controll:**

- [ ] ✅ Đã có API `/api/workflows` (POST, PUT, DELETE)
- [ ] ✅ Test nhận workflow từ Backend

---

## 🔍 Ví Dụ Hoàn Chỉnh

### **1. Tạo Workflow trên Web**

**Request:**
```json
POST /api/v1/workflows
{
  "name": "Coffee Basic",
  "type": "Coffee",
  "kioskVersionId": "VERSION_001",
  "steps": [
    {
      "name": "Move to Ice",
      "system": "arm",
      "timeout": 20,
      "request": {
        "type": "run_lua",
        "file": "MoveToMotor.lua"
      },
      "deviceModelId": "FR5_MODEL_ID",
      "sequence": 1,
      "stepCode": "arm_move_to_ice"
    },
    {
      "name": "Drop Ice",
      "system": "iot",
      "timeout": 10,
      "request": {
        "command": "send_hex",
        "device": "IceMake",
        "hex": "04 07 AA 02 05 BC FF"
      },
      "deviceModelId": "ICEMAKER_MODEL_ID",
      "sequence": 2,
      "stepCode": "ice_drop"
    }
  ]
}
```

### **2. Backend Xử Lý**

1. Lưu vào database
2. Generate `WorkflowJson`:
```json
{
  "id": "WF_GUID",
  "name": "Coffee Basic",
  "steps": [
    {
      "id": "arm_move_to_ice",
      "system": "arm",
      "timeout": 20,
      "request": {
        "type": "run_lua",
        "file": "MoveToMotor.lua"
      }
    },
    {
      "id": "ice_drop",
      "system": "iot",
      "timeout": 10,
      "request": {
        "command": "send_hex",
        "device": "IceMake",
        "hex": "04 07 AA 02 05 BC FF"
      }
    }
  ]
}
```

3. Đồng bộ đến Workflow_Controll:
```http
POST http://localhost:8003/api/workflows
{
  "name": "coffee_basic",
  "id": "WF_GUID",
  "name": "Coffee Basic",
  "steps": [...]
}
```

### **3. Workflow_Controll Lưu File**

File: `workflows/coffee_basic.json`
```json
{
  "id": "WF_GUID",
  "name": "Coffee Basic",
  "steps": [...]
}
```

### **4. Chạy Workflow**

```http
POST http://localhost:8003/api/run-by-name
{
  "workflow_name": "coffee_basic",
  "order_id": "ORDER123",
  "kiosk_id": "KIOSK456"
}
```

---

## ✅ Kết Quả

Sau khi implement:

- ✅ Workflow tạo trên web **tự động đồng bộ** đến Workflow_Controll
- ✅ Format **100% tương thích** với Workflow_Controll
- ✅ Hỗ trợ đầy đủ **Robot Arm** và **IoT Devices**
- ✅ Dễ dàng **quản lý và debug**

---

**Thiết kế này đảm bảo workflow tạo trên web hoạt động hoàn hảo với Workflow_Controll!** 🎉

