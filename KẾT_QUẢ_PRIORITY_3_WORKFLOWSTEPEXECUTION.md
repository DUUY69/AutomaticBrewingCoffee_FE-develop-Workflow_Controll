# ✅ Kết Quả Priority 3: WorkflowStepExecution Table

## 📋 Đã Hoàn Thành

### 1. ✅ **Tạo WorkflowStepExecution Model**
- **File**: `Domains/Models/WorkflowStepExecution.cs`
- Model để theo dõi chi tiết từng step execution trong workflow
- Hữu ích cho:
  - Debug workflow
  - Phân tích performance từng step
  - Theo dõi retry count và errors

### 2. ✅ **Thêm Vào DbContext**
- **File**: `Domains/Context/AutoBrewingBeContext.cs`
- Thêm `DbSet<WorkflowStepExecution> WorkflowStepExecutions`
- Thêm `HasQueryFilter` cho soft delete

### 3. ✅ **Tạo Migration**
- **File**: `Domains/Migrations/20251103054300_AddWorkflowStepExecutionTable.cs`
- Migration sẽ tự động apply khi chạy ứng dụng

---

## 📊 Cấu Trúc Bảng WorkflowStepExecution

### Columns:
- `StepExecutionId` (PK, nvarchar(50)) - ID duy nhất của step execution
- `ExecutionId` (FK, nvarchar(50), NOT NULL) - FK đến WorkflowExecution
- `StepId` (nvarchar(50), nullable) - ID của step trong workflow (optional)
- `StepName` (nvarchar(100), nullable) - Tên của step
- `System` (nvarchar(10), NOT NULL, default: "arm") - "arm" hoặc "iot"
- `Sequence` (int, NOT NULL) - Thứ tự step trong workflow
- `Status` (nvarchar(20), NOT NULL) - pending/running/completed/failed
- `RequestJson` (NVARCHAR(MAX), nullable) - Request đã gửi
- `ResponseJson` (NVARCHAR(MAX), nullable) - Response nhận được
- `StartedDate` (datetime2, nullable) - Thời gian bắt đầu
- `CompletedDate` (datetime2, nullable) - Thời gian hoàn thành
- `FailedDate` (datetime2, nullable) - Thời gian thất bại
- `DurationMs` (int, default: 0) - Thời gian thực thi (milliseconds)
- `ErrorMessage` (nvarchar(450), nullable) - Thông báo lỗi nếu có
- `RetryCount` (int, default: 0) - Số lần retry
- `CreatedDate` (datetime2, NOT NULL)
- `UpdatedDate` (datetime2, nullable)
- `DeletedDate` (datetime2, nullable)
- `IsDeleted` (bit, default: false)

### Foreign Keys:
- `FK_WorkflowStepExecutions_WorkflowExecutions_ExecutionId` → `WorkflowExecutions.ExecutionId`

### Indexes:
- `IX_WorkflowStepExecutions_ExecutionId` - Để query nhanh theo ExecutionId
- `IX_WorkflowStepExecutions_Status` - Để query nhanh theo Status

---

## 🎯 Use Cases

### 1. **Debug Workflow**
```csharp
// Lấy tất cả steps của một execution để debug
var steps = await _unitOfWork.GetRepository<WorkflowStepExecution>()
    .GetAsync(x => x.ExecutionId == executionId && !x.IsDeleted,
        orderBy: x => x.OrderBy(s => s.Sequence));
```

### 2. **Phân Tích Performance**
```csharp
// Tìm steps chậm nhất
var slowSteps = await _unitOfWork.GetRepository<WorkflowStepExecution>()
    .GetAsync(x => x.ExecutionId == executionId && x.CompletedDate != null,
        orderBy: x => x.OrderByDescending(s => s.DurationMs));
```

### 3. **Theo Dõi Retry**
```csharp
// Tìm steps đã retry
var retriedSteps = await _unitOfWork.GetRepository<WorkflowStepExecution>()
    .GetAsync(x => x.ExecutionId == executionId && x.RetryCount > 0);
```

### 4. **Error Tracking**
```csharp
// Tìm tất cả errors trong execution
var failedSteps = await _unitOfWork.GetRepository<WorkflowStepExecution>()
    .GetAsync(x => x.ExecutionId == executionId && x.Status == "failed");
```

---

## ⚠️ Lưu Ý

1. **Optional Table**: 
   - Bảng này là **optional** (Priority 3)
   - Có thể không cần nếu không cần chi tiết từng step
   - `WorkflowExecution.ResultsJson` đã có thể lưu kết quả tổng quan

2. **Khi Nào Cần**:
   - Cần debug chi tiết từng step
   - Cần phân tích performance từng step
   - Cần track retry count
   - Cần lưu request/response chi tiết

3. **Khi Nào Không Cần**:
   - Chỉ cần biết workflow đã hoàn thành hay chưa
   - Không cần chi tiết từng step
   - Muốn giảm độ phức tạp database

---

## 📝 Optional: Tạo Service và DTOs

Nếu cần sử dụng bảng này, có thể tạo:
- `IWorkflowStepExecutionService` và `WorkflowStepExecutionService`
- DTOs: `WorkflowStepExecutionDto`, `CreateWorkflowStepExecutionDto`, etc.
- Controller để query step executions

Tuy nhiên, hiện tại chưa cần thiết vì:
- Có thể query trực tiếp từ `IUnitOfWork`
- Có thể lưu thông tin trong `WorkflowExecution.ResultsJson`

---

## ✅ Hoàn Thành Priority 3

✅ **WorkflowStepExecution Model** - Đã tạo  
✅ **DbContext Update** - Đã thêm DbSet và HasQueryFilter  
✅ **Migration** - Đã tạo và sẵn sàng apply  

**Migration sẽ tự động apply khi chạy ứng dụng!**

---

*Bảng này là optional, nhưng rất hữu ích cho debug và phân tích performance của workflow executions.*

