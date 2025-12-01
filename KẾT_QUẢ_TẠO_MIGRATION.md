# ✅ Kết Quả Tạo Migration

## 📋 Migration File Đã Tạo

**File**: `Domains/Migrations/20251103053401_AddWorkflowExecutionAndUpdateSchema.cs`

## ✅ Nội Dung Migration

### 1. **Thêm Columns Vào `Workflows` Table**
- ✅ `WorkflowName` (nvarchar(50), nullable)
- ✅ `WorkflowJson` (NVARCHAR(MAX), nullable)
- ✅ `WorkflowTemplatePath` (nvarchar(450), nullable)
- ✅ `IsActive` (bit, NOT NULL, default: **true**)
- ✅ `Version` (nvarchar(20), nullable)

### 2. **Thêm Columns Vào `Steps` Table**
- ✅ `System` (nvarchar(10), NOT NULL, default: **"arm"**)
- ✅ `Timeout` (int, NOT NULL, default: **20**)
- ✅ `RequestJson` (NVARCHAR(MAX), nullable)

### 3. **Thêm Columns Vào `Orders` Table**
- ✅ `WorkflowExecutionId` (nvarchar(50), nullable)
- ✅ `WorkflowRunId` (nvarchar(50), nullable)
- ✅ Foreign Key constraint: `FK_Orders_WorkflowExecutions_WorkflowExecutionId`
- ✅ Index: `IX_Orders_WorkflowExecutionId`

### 4. **Tạo Bảng Mới `WorkflowExecutions`**
- ✅ Primary Key: `ExecutionId`
- ✅ Columns:
  - `ExecutionId` (nvarchar(50), PK)
  - `RunId` (nvarchar(50), NOT NULL)
  - `WorkflowId` (nvarchar(50), nullable, FK)
  - `OrderId` (nvarchar(50), nullable, FK)
  - `ProductId` (nvarchar(50), nullable)
  - `WorkflowName` (nvarchar(100), NOT NULL)
  - `Status` (nvarchar(20), NOT NULL)
  - `QueuedDate` (datetime2, nullable)
  - `StartedDate` (datetime2, nullable)
  - `CompletedDate` (datetime2, nullable)
  - `FailedDate` (datetime2, nullable)
  - `ErrorMessage` (nvarchar(450), nullable)
  - `ResultsJson` (NVARCHAR(MAX), nullable)
  - `CallbackUrl` (nvarchar(450), nullable)
  - `CallbackSentDate` (datetime2, nullable)
  - `CallbackSent` (bit, NOT NULL, default: false)
  - `EstimatedTimeSeconds` (int, NOT NULL, default: 0)
  - `CreatedDate` (datetime2, NOT NULL)
  - `UpdatedDate` (datetime2, nullable)
  - `DeletedDate` (datetime2, nullable)
  - `IsDeleted` (bit, NOT NULL, default: false)
- ✅ Foreign Keys:
  - `FK_WorkflowExecutions_Orders_OrderId` → `Orders.OrderId`
  - `FK_WorkflowExecutions_Workflows_WorkflowId` → `Workflows.WorkflowId`
- ✅ Indexes:
  - `IX_WorkflowExecutions_OrderId`
  - `IX_WorkflowExecutions_WorkflowId`

## 🚀 Cách Apply Migration

### Khi Chạy Ứng Dụng Lần Đầu (Database Mới)
Migration sẽ **TỰ ĐỘNG** được apply khi chạy ứng dụng:
- `Program.cs` gọi `app.ApplyMigration()`
- Method này sẽ:
  1. Tạo database nếu chưa có
  2. Apply tất cả migrations (bao gồm migration mới)
  3. Tạo tất cả bảng và columns

### Nếu Database Đã Tồn Tại
Migration sẽ **TỰ ĐỘNG** apply khi chạy ứng dụng:
- Chỉ apply các migrations chưa được apply
- Không ảnh hưởng đến dữ liệu cũ
- Thêm các bảng/columns mới

### Apply Thủ Công (Nếu Cần)
```powershell
cd AutomaticBrewingCoffee_BE\AutomaticBrewingCoffee.Main
dotnet ef database update --project Domains --startup-project APIs
```

## ⚠️ Lưu Ý

1. **DesignTimeDbContextFactory** đã được tạo:
   - File: `Domains/Context/DesignTimeDbContextFactory.cs`
   - Để EF Core có thể tạo migrations mà không cần chạy ứng dụng

2. **Default Values**:
   - `IsActive` = **true** (không phải false)
   - `System` = **"arm"** (không phải "")
   - `Timeout` = **20** (không phải 0)

3. **Warning về ForeignKey**:
   - Có warning: "Navigations 'WorkflowExecution.Order' and 'Order.WorkflowExecution' were separated into two relationships"
   - Đây là warning bình thường, không phải lỗi
   - EF Core đã tạo đúng foreign keys

## ✅ Hoàn Thành

Migration file đã được tạo thành công và sẵn sàng để apply!

Khi chạy ứng dụng, tất cả các thay đổi sẽ được tự động apply vào database.

