# ⚠️ Sự Khác Biệt Quy Trình Workflow: Web vs Workflow_Controll

## 📋 Vấn Đề

Cấu trúc quy trình workflow được tạo trên **Web (Backend/Frontend)** **KHÁC** với cấu trúc workflow trong **Workflow_Controll**, dẫn đến không tương thích.

---

## 🔍 So Sánh Cấu Trúc

### 1. **Workflow Trên Web (Backend/Frontend)**

#### **Database Structure:**

**Bảng `Workflow`:**
```sql
WorkflowId (PK)
Name
WorkflowName          -- Tên file workflow (ví dụ: "coffee_basic")
WorkflowJson          -- JSON string (optional)
WorkflowTemplatePath  -- Đường dẫn template
IsActive
Version
```

**Bảng `Step`:**
```sql
StepId (PK)
WorkflowId (FK)       -- Liên kết với Workflow
Name
Type                  -- Loại step (ví dụ: "arm_move", "iot_command")
System                -- "arm" hoặc "iot"
Timeout
RequestJson           -- JSON string chứa request
DeviceModelId         -- Liên kết với DeviceModel
Sequence              -- Thứ tự thực hiện
MaxRetries
StepCode
CallbackStepCode
Parameters
```

#### **Cấu Trúc Dữ Liệu:**

```json
{
  "WorkflowId": "WF001",
  "Name": "Coffee Basic Workflow",
  "WorkflowName": "coffee_basic",
  "WorkflowJson": null,  // Có thể có hoặc không
  "Steps": [
    {
      "StepId": "STEP001",
      "Name": "Move to Ice",
      "Type": "arm_move",
      "System": "arm",
      "Timeout": 20,
      "RequestJson": "{\"type\":\"run_lua\",\"file\":\"MoveToMotor.lua\"}",
      "Sequence": 1,
      "DeviceModelId": "FR5"
    },
    {
      "StepId": "STEP002",
      "Name": "Drop Ice",
      "Type": "iot_command",
      "System": "iot",
      "Timeout": 10,
      "RequestJson": "{\"command\":\"send_hex\",\"device\":\"IceMake\",\"hex\":\"04 07 AA 02 05 BC FF\"}",
      "Sequence": 2,
      "DeviceModelId": "ICEMAKER"
    }
  ]
}
```

### 2. **Workflow Trong Workflow_Controll**

#### **File JSON Structure:**

**File:** `workflows/coffee_basic.json`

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

---

## ⚠️ Sự Khác Biệt

### 1. **Cấu Trúc Dữ Liệu**

| **Web (Database)** | **Workflow_Controll (File)** |
|-------------------|------------------------------|
| Workflow (bảng) + Steps (bảng riêng) | Một file JSON duy nhất |
| `RequestJson` là string JSON | `request` là object JSON |
| `Sequence` field riêng | Thứ tự trong array `steps` |
| `StepCode`, `CallbackStepCode` | Không có |
| `DeviceModelId` | Không có (dùng `device` trong request) |
| `Type` field | Không có (suy luận từ `system` và `request`) |

### 2. **Cách Load Workflow**

**Web:**
- Load từ database: `Workflow` + `Steps` (JOIN)
- Có thể có `WorkflowJson` nhưng không bắt buộc

**Workflow_Controll:**
- Load từ file: `workflows/{workflowName}.json`
- Đọc trực tiếp file JSON

### 3. **Cách Gọi Workflow**

**Backend gọi:**
```csharp
await _workflowHttpClient.RunWorkflowByNameAsync(
    "coffee_basic",  // WorkflowName từ database
    orderId,
    callbackUrl
);
```

**Workflow_Controll nhận:**
```python
# Tìm file: workflows/coffee_basic.json
wf_file = os.path.join(_WF_TEMPLATES_DIR, f"{workflow_name}.json")
wf = read_json(wf_file)
```

---

## 🔧 Giải Pháp

### **Option 1: Tự Động Tạo File JSON Từ Database (Khuyến nghị)**

Khi tạo/cập nhật workflow trên web, tự động tạo file JSON trong Workflow_Controll:

**Trong Backend (WorkflowService):**

```csharp
public async Task SyncWorkflowToFileAsync(string workflowId)
{
    var workflow = await GetWorkflowWithStepsAsync(workflowId);
    
    // Chuyển đổi từ Database format sang File format
    var workflowJson = new
    {
        id = workflow.WorkflowId,
        name = workflow.Name,
        steps = workflow.Steps
            .OrderBy(s => s.Sequence)
            .Select(s => new
            {
                id = s.StepCode ?? s.StepId,
                system = s.System,
                timeout = s.Timeout,
                request = JsonSerializer.Deserialize<object>(s.RequestJson)
            })
            .ToList()
    };
    
    // Gửi file đến Workflow_Controll
    // Hoặc lưu vào shared folder
    await SaveWorkflowFileAsync(workflow.WorkflowName, workflowJson);
}
```

### **Option 2: Sử Dụng WorkflowJson Field**

Lưu workflow JSON vào field `WorkflowJson` trong database, sau đó:

1. **Khi tạo workflow trên web:**
   - Tự động generate `WorkflowJson` từ `Steps`
   - Lưu vào database

2. **Khi gọi workflow:**
   - Backend gửi `WorkflowJson` trong request body
   - Workflow_Controll nhận và sử dụng trực tiếp (không cần file)

**Cập nhật WorkflowHttpClient:**

```csharp
public async Task<WorkflowRunResponseDto> RunWorkflowByJsonAsync(
    string workflowJson,  // JSON string từ database
    string orderId,
    string? callbackUrl = null)
{
    var request = new
    {
        workflow_json = workflowJson,  // Gửi JSON trực tiếp
        order_id = orderId,
        callback_url = callbackUrl
    };
    
    var response = await _httpClient.PostAsJsonAsync("/api/run-by-json", request);
    // ...
}
```

**Cập nhật Workflow_Controll:**

```python
@app.post('/api/run-by-json')
def api_run_by_json(body: Dict[str, Any]):
    workflow_json = body.get('workflow_json')
    if not workflow_json:
        raise HTTPException(400, "workflow_json required")
    
    # Parse JSON string
    if isinstance(workflow_json, str):
        wf = json.loads(workflow_json)
    else:
        wf = workflow_json
    
    # Chạy workflow trực tiếp
    resp = run_workflow(_WF_ENV, wf)
    # ...
```

### **Option 3: API Đồng Bộ Workflow**

Tạo API endpoint trong Workflow_Controll để nhận workflow từ Backend:

**Workflow_Controll API:**

```python
@app.post('/api/workflows/sync')
def api_sync_workflow(body: Dict[str, Any]):
    workflow_name = body.get('workflow_name')
    workflow_json = body.get('workflow_json')
    
    # Lưu vào file
    wf_file = os.path.join(_WF_TEMPLATES_DIR, f"{workflow_name}.json")
    write_json(wf_file, workflow_json)
    
    return { 'ok': True, 'message': 'Workflow synced' }
```

**Backend gọi khi tạo/cập nhật workflow:**

```csharp
public async Task SyncWorkflowToControllerAsync(Workflow workflow)
{
    var workflowJson = ConvertToWorkflowJson(workflow);
    
    await _workflowHttpClient.SyncWorkflowAsync(
        workflow.WorkflowName,
        workflowJson
    );
}
```

---

## 📝 Cấu Trúc Chuyển Đổi

### **Database → File JSON**

```csharp
public class WorkflowConverter
{
    public static object ConvertToWorkflowJson(Workflow workflow)
    {
        return new
        {
            id = workflow.WorkflowId,
            name = workflow.Name,
            steps = workflow.Steps
                .OrderBy(s => s.Sequence)
                .Select(ConvertStep)
                .ToList()
        };
    }
    
    private static object ConvertStep(Step step)
    {
        var request = JsonSerializer.Deserialize<Dictionary<string, object>>(
            step.RequestJson ?? "{}"
        );
        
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

---

## ✅ Khuyến Nghị

### **Giải Pháp Tốt Nhất: Option 2 + Option 3**

1. **Khi tạo/cập nhật workflow trên web:**
   - Tự động generate `WorkflowJson` từ `Steps`
   - Lưu vào database
   - Đồng bộ đến Workflow_Controll qua API `/api/workflows/sync`

2. **Khi gọi workflow:**
   - Backend có thể gửi `WorkflowJson` trực tiếp (Option 2)
   - Hoặc Workflow_Controll load từ file đã đồng bộ (Option 1)

3. **Lợi ích:**
   - ✅ Đồng bộ tự động
   - ✅ Hỗ trợ cả file và JSON trực tiếp
   - ✅ Linh hoạt
   - ✅ Dễ debug (có file để xem)

---

## 🔄 Quy Trình Đề Xuất

```
1. Admin tạo workflow trên Web
   └─→ Backend lưu vào database (Workflow + Steps)

2. Backend tự động:
   ├─→ Generate WorkflowJson từ Steps
   ├─→ Lưu WorkflowJson vào database
   └─→ Gọi API Workflow_Controll: POST /api/workflows/sync
       └─→ Workflow_Controll lưu file: workflows/{workflowName}.json

3. Khi gọi workflow:
   ├─→ Option A: Gửi WorkflowJson trực tiếp (POST /api/run-by-json)
   └─→ Option B: Gửi WorkflowName, load từ file (POST /api/run-by-name)
```

---

## 📋 Checklist Implementation

- [ ] ✅ Tạo `WorkflowConverter` class để chuyển đổi
- [ ] ✅ Cập nhật `WorkflowService` để generate `WorkflowJson`
- [ ] ✅ Tạo API `/api/workflows/sync` trong Workflow_Controll
- [ ] ✅ Cập nhật `WorkflowHttpClient` để gọi sync API
- [ ] ✅ Tạo API `/api/run-by-json` trong Workflow_Controll (optional)
- [ ] ✅ Test chuyển đổi workflow từ database sang file
- [ ] ✅ Test đồng bộ workflow từ web đến Workflow_Controll
- [ ] ✅ Test chạy workflow từ file đã đồng bộ

---

**Vấn đề này cần được giải quyết để đảm bảo workflow tạo trên web có thể chạy được trong Workflow_Controll!** ⚠️

