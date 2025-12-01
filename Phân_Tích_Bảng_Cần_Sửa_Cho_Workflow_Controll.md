# Phân Tích Các Bảng Cần Sửa Để Phù Hợp Với Workflow_Controll

## 🔍 Tổng Quan Hệ Thống Mới

### Cấu Trúc Workflow_Controll:
- **Workflow**: Định nghĩa bằng JSON file, lưu trong thư mục `workflows/`
- **Step**: Mỗi step có `system` (arm/iot), `timeout`, `request` (JSON object)
- **API**: `/api/run-by-name` để chạy workflow với parameters và callback URL
- **Callback**: Tự động gửi callback về BE khi workflow hoàn thành/thất bại

---

## 📊 Bảng Cần Sửa

### 1. ✅ **Workflow** - CẦN SỬA ĐỔI LỚN

#### Cấu trúc hiện tại:
```csharp
- WorkflowId (PK)
- ProductId (FK)
- Name
- Description
- KioskVersionId (FK)
- Type
- Steps (ICollection<Step>)
```

#### Vấn đề:
1. ❌ Không có trường lưu toàn bộ workflow JSON
2. ❌ Không có trường để map với workflow name trong Workflow_Controll
3. ❌ Không có trường để lưu template workflow

#### Cần thêm các trường:
```csharp
- WorkflowName: string (50) - Tên workflow file (vd: "coffee_basic.json")
- WorkflowJson: string (MAX) - Toàn bộ định nghĩa workflow dạng JSON
- WorkflowTemplatePath: string (450) - Đường dẫn file template (optional)
- IsActive: bool - Workflow có đang active không
- Version: string (20) - Version của workflow
```

#### Migration SQL:
```sql
ALTER TABLE Workflows 
ADD WorkflowName NVARCHAR(50) NULL,
    WorkflowJson NVARCHAR(MAX) NULL,
    WorkflowTemplatePath NVARCHAR(450) NULL,
    IsActive BIT DEFAULT 1,
    Version NVARCHAR(20) NULL;

-- Index cho WorkflowName để tìm nhanh
CREATE INDEX IX_Workflows_WorkflowName ON Workflows(WorkflowName);
```

---

### 2. ✅ **Step** - CẦN SỬA ĐỔI LỚN

#### Cấu trúc hiện tại:
```csharp
- StepId (PK)
- WorkflowId (FK)
- Name
- Type
- DeviceModelId (FK)
- Conditions
- Sequence
- MaxRetries
- StepCode
- CallbackStepCode
- CallbackWorkflowId
- Parameters
```

#### Vấn đề:
1. ❌ Không có trường `System` (arm/iot)
2. ❌ Không có trường `Timeout`
3. ❌ `Parameters` hiện tại chỉ là string 500 ký tự, cần lưu JSON object lớn hơn
4. ❌ Không có trường lưu `Request` object (JSON)

#### Cần thêm/sửa các trường:
```csharp
// Thêm mới
- System: string (10) - "arm" hoặc "iot" (Required)
- Timeout: int - Thời gian timeout tính bằng giây (Default: 20)
- RequestJson: string (MAX) - Request object dạng JSON (thay cho Parameters)

// Giữ lại nhưng có thể deprecated
- DeviceModelId - Có thể giữ để backward compatibility nhưng không bắt buộc
- Type - Có thể giữ nhưng thông tin đã có trong System
```

#### Migration SQL:
```sql
ALTER TABLE Steps 
ADD System NVARCHAR(10) NOT NULL DEFAULT 'arm',
    Timeout INT DEFAULT 20,
    RequestJson NVARCHAR(MAX) NULL;

-- Thêm index
CREATE INDEX IX_Steps_System ON Steps(System);

-- Lưu ý: Có thể giữ Parameters cũ để migration dữ liệu sau
```

---

### 3. 🆕 **WorkflowExecution** - BẢNG MỚI CẦN TẠO

#### Lý do:
- Cần theo dõi việc thực thi workflow
- Lưu run_id để tra cứu từ Workflow_Controll
- Lưu trạng thái và kết quả từng step
- Lưu callback đã gửi chưa

#### Cấu trúc bảng:
```csharp
public class WorkflowExecution : BaseModel
{
    [Key] [StringLength(50)] 
    public string ExecutionId { get; set; } = null!;
    
    [StringLength(50)] 
    public string RunId { get; set; } = null!; // run_id từ Workflow_Controll
    
    [StringLength(50)] 
    public string WorkflowId { get; set; } = null!; // FK đến Workflow
    
    [StringLength(50)] 
    public string? OrderId { get; set; } // FK đến Order (optional)
    
    [StringLength(50)] 
    public string? ProductId { get; set; } // FK đến Product (optional)
    
    [StringLength(100)] 
    public string WorkflowName { get; set; } = null!; // Tên workflow file
    
    [StringLength(20)] 
    public string Status { get; set; } = null!; // queued/running/completed/failed
    
    public DateTime? QueuedDate { get; set; }
    public DateTime? StartedDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public DateTime? FailedDate { get; set; }
    
    [StringLength(450)] 
    public string? ErrorMessage { get; set; }
    
    [StringLength(MAX)] 
    public string? ResultsJson { get; set; } // Kết quả từng step dạng JSON
    
    [StringLength(450)] 
    public string? CallbackUrl { get; set; }
    
    public DateTime? CallbackSentDate { get; set; }
    public bool CallbackSent { get; set; } = false;
    
    public int EstimatedTimeSeconds { get; set; } // Thời gian ước tính
    
    [ForeignKey(nameof(WorkflowId))] 
    public virtual Workflow? Workflow { get; set; }
    
    [ForeignKey(nameof(OrderId))] 
    public virtual Order? Order { get; set; }
}
```

#### Migration SQL:
```sql
CREATE TABLE WorkflowExecutions (
    ExecutionId NVARCHAR(50) PRIMARY KEY,
    RunId NVARCHAR(50) NOT NULL,
    WorkflowId NVARCHAR(50) NULL,
    OrderId NVARCHAR(50) NULL,
    ProductId NVARCHAR(50) NULL,
    WorkflowName NVARCHAR(100) NOT NULL,
    Status NVARCHAR(20) NOT NULL,
    QueuedDate DATETIME2 NULL,
    StartedDate DATETIME2 NULL,
    CompletedDate DATETIME2 NULL,
    FailedDate DATETIME2 NULL,
    ErrorMessage NVARCHAR(450) NULL,
    ResultsJson NVARCHAR(MAX) NULL,
    CallbackUrl NVARCHAR(450) NULL,
    CallbackSentDate DATETIME2 NULL,
    CallbackSent BIT DEFAULT 0,
    EstimatedTimeSeconds INT DEFAULT 0,
    CreatedDate DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedDate DATETIME2 NULL,
    DeletedDate DATETIME2 NULL,
    IsDeleted BIT DEFAULT 0
);

-- Indexes
CREATE INDEX IX_WorkflowExecutions_RunId ON WorkflowExecutions(RunId);
CREATE INDEX IX_WorkflowExecutions_OrderId ON WorkflowExecutions(OrderId);
CREATE INDEX IX_WorkflowExecutions_WorkflowId ON WorkflowExecutions(WorkflowId);
CREATE INDEX IX_WorkflowExecutions_Status ON WorkflowExecutions(Status);
```

---

### 4. 🆕 **WorkflowStepExecution** - BẢNG MỚI (Optional)

#### Lý do:
- Chi tiết từng step đã thực thi
- Debug dễ hơn
- Phân tích performance từng step

#### Cấu trúc bảng:
```csharp
public class WorkflowStepExecution : BaseModel
{
    [Key] [StringLength(50)] 
    public string StepExecutionId { get; set; } = null!;
    
    [StringLength(50)] 
    public string ExecutionId { get; set; } = null!; // FK đến WorkflowExecution
    
    [StringLength(50)] 
    public string? StepId { get; set; } // ID của step trong workflow
    
    [StringLength(100)] 
    public string? StepName { get; set; }
    
    [StringLength(10)] 
    public string System { get; set; } = null!; // "arm" hoặc "iot"
    
    public int Sequence { get; set; }
    
    [StringLength(20)] 
    public string Status { get; set; } = null!; // pending/running/completed/failed
    
    [StringLength(MAX)] 
    public string? RequestJson { get; set; } // Request đã gửi
    
    [StringLength(MAX)] 
    public string? ResponseJson { get; set; } // Response nhận được
    
    public DateTime? StartedDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public DateTime? FailedDate { get; set; }
    
    public int DurationMs { get; set; } // Thời gian thực thi (ms)
    
    [StringLength(450)] 
    public string? ErrorMessage { get; set; }
    
    public int RetryCount { get; set; } = 0;
    
    [ForeignKey(nameof(ExecutionId))] 
    public virtual WorkflowExecution? Execution { get; set; }
}
```

#### Migration SQL:
```sql
CREATE TABLE WorkflowStepExecutions (
    StepExecutionId NVARCHAR(50) PRIMARY KEY,
    ExecutionId NVARCHAR(50) NOT NULL,
    StepId NVARCHAR(50) NULL,
    StepName NVARCHAR(100) NULL,
    System NVARCHAR(10) NOT NULL,
    Sequence INT NOT NULL,
    Status NVARCHAR(20) NOT NULL,
    RequestJson NVARCHAR(MAX) NULL,
    ResponseJson NVARCHAR(MAX) NULL,
    StartedDate DATETIME2 NULL,
    CompletedDate DATETIME2 NULL,
    FailedDate DATETIME2 NULL,
    DurationMs INT DEFAULT 0,
    ErrorMessage NVARCHAR(450) NULL,
    RetryCount INT DEFAULT 0,
    CreatedDate DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedDate DATETIME2 NULL,
    DeletedDate DATETIME2 NULL,
    IsDeleted BIT DEFAULT 0
);

-- Indexes
CREATE INDEX IX_WorkflowStepExecutions_ExecutionId ON WorkflowStepExecutions(ExecutionId);
CREATE INDEX IX_WorkflowStepExecutions_Status ON WorkflowStepExecutions(Status);
```

---

### 5. ⚠️ **Order** - CẦN THÊM TRƯỜNG

#### Cần thêm:
```csharp
- WorkflowExecutionId: string (50) - FK đến WorkflowExecution (nullable)
- WorkflowRunId: string (50) - Run ID từ Workflow_Controll (để tra cứu nhanh)
```

#### Migration SQL:
```sql
ALTER TABLE Orders 
ADD WorkflowExecutionId NVARCHAR(50) NULL,
    WorkflowRunId NVARCHAR(50) NULL;

CREATE INDEX IX_Orders_WorkflowRunId ON Orders(WorkflowRunId);
```

---

## 🔄 Thay Đổi Quy Trình Nghiệp Vụ

### Quy trình cũ:
```
Order → Workflow → Steps → DeviceModel
```

### Quy trình mới:
```
Order 
  ↓
WorkflowExecution (tạo record với run_id)
  ↓
Gọi Workflow_Controll API: /api/run-by-name
  ↓
Workflow_Controll thực thi workflow
  ↓
Callback về BE: /api/v1/workflow-callback
  ↓
Cập nhật WorkflowExecution
  ↓
Cập nhật Order status
```

---

## 📝 Chi Tiết Các Thay Đổi

### 1. Workflow Table

| Trường | Hiện tại | Mới | Ghi chú |
|--------|----------|-----|---------|
| WorkflowName | ❌ | ✅ | Tên file workflow trong Workflow_Controll |
| WorkflowJson | ❌ | ✅ | Lưu toàn bộ JSON để sync |
| IsActive | ❌ | ✅ | Workflow có active không |
| Version | ❌ | ✅ | Version workflow |

### 2. Step Table

| Trường | Hiện tại | Mới | Ghi chú |
|--------|----------|-----|---------|
| System | ❌ | ✅ | "arm" hoặc "iot" (Required) |
| Timeout | ❌ | ✅ | Timeout tính bằng giây |
| RequestJson | ❌ | ✅ | Request object dạng JSON (thay Parameters) |
| DeviceModelId | ✅ | ⚠️ | Có thể giữ để backward compatibility |

### 3. Bảng mới

- **WorkflowExecution**: Theo dõi việc thực thi workflow
- **WorkflowStepExecution**: (Optional) Theo dõi từng step

### 4. Order Table

| Trường | Hiện tại | Mới | Ghi chú |
|--------|----------|-----|---------|
| WorkflowExecutionId | ❌ | ✅ | FK đến WorkflowExecution |
| WorkflowRunId | ❌ | ✅ | Run ID để tra cứu nhanh |

---

## 🎯 Ưu Tiên Thực Hiện

### Priority 1 (Bắt buộc):
1. ✅ Thêm các trường mới vào **Workflow**
2. ✅ Thêm các trường mới vào **Step** (System, Timeout, RequestJson)
3. ✅ Tạo bảng **WorkflowExecution**

### Priority 2 (Quan trọng):
4. ✅ Thêm trường vào **Order** (WorkflowExecutionId, WorkflowRunId)
5. ✅ Tạo Controller mới: `WorkflowCallbackController` để nhận callback

### Priority 3 (Tùy chọn):
6. ⚠️ Tạo bảng **WorkflowStepExecution** (nếu cần chi tiết từng step)
7. ⚠️ Migration dữ liệu từ `Parameters` cũ sang `RequestJson` mới

---

## 🔧 Code Changes Cần Thiết

### 1. Update Workflow Model
```csharp
public class Workflow : BaseModel
{
    // ... existing fields ...
    
    [StringLength(50)] 
    public string? WorkflowName { get; set; } // Tên file workflow
    
    [Column(TypeName = "NVARCHAR(MAX)")] 
    public string? WorkflowJson { get; set; } // JSON definition
    
    [StringLength(450)] 
    public string? WorkflowTemplatePath { get; set; }
    
    public bool IsActive { get; set; } = true;
    
    [StringLength(20)] 
    public string? Version { get; set; }
}
```

### 2. Update Step Model
```csharp
public class Step : BaseModel
{
    // ... existing fields ...
    
    [Required] [StringLength(10)] 
    public string System { get; set; } = "arm"; // "arm" hoặc "iot"
    
    public int Timeout { get; set; } = 20; // seconds
    
    [Column(TypeName = "NVARCHAR(MAX)")] 
    public string? RequestJson { get; set; } // Request object JSON
    
    // DeviceModelId có thể giữ lại nhưng không bắt buộc nữa
}
```

### 3. Create WorkflowExecution Model
```csharp
// Xem phần trên đã có đầy đủ
```

### 4. Update Order Model
```csharp
public class Order : BaseModel
{
    // ... existing fields ...
    
    [StringLength(50)] 
    public string? WorkflowExecutionId { get; set; }
    
    [StringLength(50)] 
    public string? WorkflowRunId { get; set; }
    
    [ForeignKey(nameof(WorkflowExecutionId))] 
    public virtual WorkflowExecution? WorkflowExecution { get; set; }
}
```

---

## 📋 Checklist Migration

- [ ] Backup database
- [ ] Tạo migration cho Workflow table
- [ ] Tạo migration cho Step table
- [ ] Tạo bảng WorkflowExecution
- [ ] Tạo bảng WorkflowStepExecution (optional)
- [ ] Tạo migration cho Order table
- [ ] Update Models trong code
- [ ] Update DbContext
- [ ] Test migration trên dev environment
- [ ] Deploy lên production

---

*Tài liệu này mô tả các thay đổi cần thiết để tích hợp hệ thống Workflow_Controll mới vào AutomaticBrewingCoffee_BE*

