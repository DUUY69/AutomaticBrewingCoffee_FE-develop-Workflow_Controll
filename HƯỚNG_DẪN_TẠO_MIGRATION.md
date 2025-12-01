# Hướng Dẫn Tạo Migration Cho Database Changes

## ❓ Câu Hỏi

**"Nếu tôi chạy trong trường hợp tên DB không có, tôi thấy có tự tạo vậy nó có thêm các trường hay bảng mới sửa không?"**

## ✅ Trả Lời

**CÓ**, nhưng **CHỈ KHI CÓ MIGRATION FILE**.

### Cách Hoạt Động

1. **Khi chạy ứng dụng**, `Program.cs` gọi `app.ApplyMigration()`:
   ```csharp
   app.ApplyMigration(); // Dòng 84
   ```

2. **Method `ApplyMigration()`** sẽ:
   - Kiểm tra xem có **pending migrations** nào chưa được apply không
   - Nếu có, tự động chạy `context.Database.Migrate()` để apply tất cả migrations
   - Nếu database chưa tồn tại, nó sẽ **tự động tạo database** và **apply tất cả migrations**

3. **Điều quan trọng**: 
   - EF Core **CHỈ** apply các migrations đã tồn tại trong folder `Domains/Migrations/`
   - Nó **KHÔNG** tự động tạo schema từ models nếu chưa có migration file

### Vấn Đề Hiện Tại

✅ **Đã hoàn thành**:
- Models đã được update: `WorkflowExecution`, `Workflow`, `Step`, `Order`
- DbContext đã được update: Thêm `DbSet<WorkflowExecution>`

❌ **Chưa có**:
- Migration file cho các thay đổi mới:
  - Bảng `WorkflowExecution` mới
  - Columns mới trong `Workflow` (WorkflowName, WorkflowJson, WorkflowTemplatePath, IsActive, Version)
  - Columns mới trong `Step` (System, Timeout, RequestJson)
  - Columns mới trong `Order` (WorkflowExecutionId, WorkflowRunId, ForeignKey)

---

## 🚀 Cách Tạo Migration

### Bước 1: Đảm bảo build thành công
```powershell
cd AutomaticBrewingCoffee_BE\AutomaticBrewingCoffee.Main
dotnet build
```

### Bước 2: Tạo migration mới
```powershell
dotnet ef migrations add AddWorkflowExecutionAndUpdateSchema `
    --project Domains `
    --startup-project APIs
```

### Bước 3: Kiểm tra migration file
Migration file sẽ được tạo trong: `Domains/Migrations/`

File sẽ có tên: `{Timestamp}_AddWorkflowExecutionAndUpdateSchema.cs`

### Bước 4: Khi chạy ứng dụng
Khi chạy ứng dụng lần đầu hoặc với database mới:
- `ApplyMigration()` sẽ tự động:
  1. Tạo database nếu chưa có
  2. Apply tất cả migrations (bao gồm migration mới)
  3. Tạo tất cả bảng và columns

---

## 📋 Các Thay Đổi Cần Migration

### 1. Bảng Mới: `WorkflowExecution`
```sql
CREATE TABLE [WorkflowExecutions] (
    [ExecutionId] NVARCHAR(50) NOT NULL PRIMARY KEY,
    [RunId] NVARCHAR(50) NOT NULL,
    [WorkflowId] NVARCHAR(50) NULL,
    [OrderId] NVARCHAR(50) NULL,
    [ProductId] NVARCHAR(50) NULL,
    [WorkflowName] NVARCHAR(100) NOT NULL,
    [Status] NVARCHAR(20) NOT NULL,
    [QueuedDate] DATETIME2 NULL,
    [StartedDate] DATETIME2 NULL,
    [CompletedDate] DATETIME2 NULL,
    [FailedDate] DATETIME2 NULL,
    [ErrorMessage] NVARCHAR(450) NULL,
    [ResultsJson] NVARCHAR(MAX) NULL,
    [CallbackUrl] NVARCHAR(450) NULL,
    [CallbackSentDate] DATETIME2 NULL,
    [CallbackSent] BIT NOT NULL DEFAULT 0,
    [EstimatedTimeSeconds] INT NOT NULL DEFAULT 0,
    [CreatedDate] DATETIME2 NOT NULL,
    [UpdatedDate] DATETIME2 NULL,
    [DeletedDate] DATETIME2 NULL,
    [IsDeleted] BIT NOT NULL DEFAULT 0,
    -- Foreign Keys
    FOREIGN KEY ([WorkflowId]) REFERENCES [Workflows]([WorkflowId]),
    FOREIGN KEY ([OrderId]) REFERENCES [Orders]([OrderId])
);
```

### 2. Thêm Columns Vào `Workflow` Table
```sql
ALTER TABLE [Workflows] 
    ADD [WorkflowName] NVARCHAR(50) NULL,
        [WorkflowJson] NVARCHAR(MAX) NULL,
        [WorkflowTemplatePath] NVARCHAR(450) NULL,
        [IsActive] BIT NOT NULL DEFAULT 1,
        [Version] NVARCHAR(20) NULL;
```

### 3. Thêm Columns Vào `Step` Table
```sql
ALTER TABLE [Steps]
    ADD [System] NVARCHAR(10) NOT NULL DEFAULT 'arm',
        [Timeout] INT NOT NULL DEFAULT 20,
        [RequestJson] NVARCHAR(MAX) NULL;
```

### 4. Thêm Columns Vào `Order` Table
```sql
ALTER TABLE [Orders]
    ADD [WorkflowExecutionId] NVARCHAR(50) NULL,
        [WorkflowRunId] NVARCHAR(50) NULL;

-- Foreign Key
ALTER TABLE [Orders]
    ADD FOREIGN KEY ([WorkflowExecutionId]) REFERENCES [WorkflowExecutions]([ExecutionId]);
```

---

## ⚠️ Lưu Ý Quan Trọng

1. **Migration chỉ chạy tự động** khi:
   - Database chưa tồn tại → Tạo mới và apply tất cả migrations
   - Database đã tồn tại → Chỉ apply các migrations chưa được apply

2. **Nếu database đã tồn tại** và có dữ liệu:
   - Migration sẽ thêm columns/bảng mới
   - Không ảnh hưởng đến dữ liệu cũ
   - Columns mới có thể là NULL nếu không set NOT NULL

3. **Sau khi tạo migration**, cần:
   - Review migration file để đảm bảo đúng
   - Test trên database development trước
   - Backup database production trước khi apply

---

## 📝 Tóm Tắt

✅ **CÓ** tự động tạo database và apply migrations khi chạy ứng dụng  
✅ **CÓ** tự động thêm bảng/columns mới từ migrations  
❌ **CHƯA CÓ** migration file cho các thay đổi mới  
🔧 **CẦN** tạo migration file mới để có thể apply các thay đổi

---

*Sau khi tạo migration, khi chạy ứng dụng với database mới hoặc database chưa có migrations, tất cả các thay đổi sẽ được tự động apply.*

