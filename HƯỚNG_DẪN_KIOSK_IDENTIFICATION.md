# 🔍 Hướng Dẫn Xác Nhận Kiosk trong Workflow Execution

## ❓ Vấn Đề

Hệ thống quản lý **nhiều kiosk**, cần **phân biệt kiosk** để đồng bộ workflow execution.

## ✅ Giải Pháp

Đã thêm **`KioskId`** vào `WorkflowExecution` để:
1. ✅ **Lưu trữ** KioskId trong database
2. ✅ **Gửi** KioskId đến Workflow_Controll API
3. ✅ **Query** workflow executions theo kiosk
4. ✅ **Phân biệt** kiosk khi nhận callbacks

---

## 📊 Thay Đổi Đã Thực Hiện

### 1. ✅ **WorkflowExecution Model**
- **File**: `Domains/Models/WorkflowExecution.cs`
- Thêm `KioskId` property
- Thêm ForeignKey đến `Kiosk`

### 2. ✅ **DTOs**
- **CreateWorkflowExecutionDto**: Thêm `KioskId`
- **WorkflowExecutionDto**: Thêm `KioskId`
- **WorkflowExecutionQueryDto**: Thêm `KioskId` để query theo kiosk
- **WorkflowRunRequestDto**: Thêm `KioskId` để gửi cho Workflow_Controll

### 3. ✅ **Services**
- **WorkflowExecutionService**: 
  - Lưu `KioskId` khi tạo execution
  - Gửi `KioskId` đến Workflow_Controll API
  - Filter theo `KioskId` trong query
- **OrderService**: Pass `KioskId` từ Order khi tạo workflow execution
- **WorkflowHttpClient**: Gửi `KioskId` trong request body

### 4. ✅ **Migration**
- **File**: `Domains/Migrations/20251103054800_AddKioskIdToWorkflowExecution.cs`
- Thêm column `KioskId` vào `WorkflowExecutions` table
- Thêm ForeignKey và Index

---

## 🔄 Luồng Hoạt Động

### **1. Tạo Order & Payment Success**

```
Order (có KioskId)
  ↓
Payment Success
  ↓
ProcessPaymentSuccessDirectly()
  ↓
Create WorkflowExecution với KioskId
  ↓
Gọi Workflow_Controll API với KioskId
```

### **2. Workflow_Controll Nhận Request**

```json
{
  "workflowName": "coffee_basic",
  "orderId": "order_123",
  "kioskId": "kiosk_456",  // ← KioskId được gửi
  "callbackUrl": "http://localhost:7554/api/v1/workflow-callback",
  "params": {
    "orderId": "order_123",
    "kioskId": "kiosk_456",  // ← Cũng có trong params
    "productIds": [...]
  }
}
```

### **3. Workflow_Controll Thực Thi**

Workflow_Controll biết được:
- ✅ Kiosk nào cần thực thi workflow
- ✅ Có thể route workflow đến đúng kiosk
- ✅ Có thể log theo kiosk

### **4. Callback Về BE**

```
Workflow_Controll gửi callback
  ↓
WorkflowCallbackController nhận callback
  ↓
Update WorkflowExecution (có KioskId trong DB)
  ↓
Query theo KioskId để đồng bộ
```

---

## 🎯 Cách Sử Dụng

### **1. Query Workflow Executions Theo Kiosk**

```csharp
var queryDto = new WorkflowExecutionQueryDto
{
    KioskId = "kiosk_456",  // Query theo kiosk
    Status = "running",
    Page = 1,
    Size = 10
};

var executions = await _workflowExecutionService.GetExecutionsAsync(queryDto);
```

### **2. Query Tất Cả Executions Của Một Kiosk**

```csharp
var queryDto = new WorkflowExecutionQueryDto
{
    KioskId = "kiosk_456",
    Page = 1,
    Size = 100
};

var allExecutions = await _workflowExecutionService.GetExecutionsAsync(queryDto);
```

### **3. Query Executions Đang Chạy Của Kiosk**

```csharp
var queryDto = new WorkflowExecutionQueryDto
{
    KioskId = "kiosk_456",
    Status = "running",  // Chỉ lấy đang chạy
    Page = 1,
    Size = 50
};

var runningExecutions = await _workflowExecutionService.GetExecutionsAsync(queryDto);
```

---

## 📋 Database Schema

### **WorkflowExecutions Table**

```sql
ALTER TABLE WorkflowExecutions
ADD KioskId NVARCHAR(50) NULL;

-- Foreign Key
ALTER TABLE WorkflowExecutions
ADD FOREIGN KEY (KioskId) REFERENCES Kiosks(KioskId);

-- Index để query nhanh
CREATE INDEX IX_WorkflowExecutions_KioskId ON WorkflowExecutions(KioskId);
```

---

## ✅ Lợi Ích

1. ✅ **Phân Biệt Kiosk**: Biết workflow execution thuộc kiosk nào
2. ✅ **Đồng Bộ**: Query tất cả executions của một kiosk để đồng bộ
3. ✅ **Routing**: Workflow_Controll biết route đến đúng kiosk
4. ✅ **Logging**: Log theo kiosk để debug dễ hơn
5. ✅ **Monitoring**: Theo dõi performance từng kiosk

---

## 🔄 Cách Đồng Bộ

### **Option 1: Query Theo KioskId**

```csharp
// Lấy tất cả executions đang chạy của kiosk
var queryDto = new WorkflowExecutionQueryDto
{
    KioskId = kioskId,
    Status = "running"
};
var executions = await _workflowExecutionService.GetExecutionsAsync(queryDto);

// Đồng bộ với Workflow_Controll
foreach (var execution in executions.Response.Items)
{
    var status = await _workflowHttpClient.GetWorkflowStatusAsync(execution.RunId);
    // Update execution status nếu cần
}
```

### **Option 2: Sử Dụng Callback**

Workflow_Controll sẽ gửi callback về với `RunId` và `OrderId`:
- BE query `WorkflowExecution` theo `RunId`
- `WorkflowExecution` đã có `KioskId` → Biết kiosk nào

---

## 📝 Migration

Migration đã được tạo: `20251103054800_AddKioskIdToWorkflowExecution.cs`

**Sẽ tự động apply** khi chạy ứng dụng.

---

## ✅ Hoàn Thành

- ✅ WorkflowExecution có KioskId
- ✅ DTOs có KioskId
- ✅ Services gửi KioskId đến Workflow_Controll
- ✅ Query theo KioskId để đồng bộ
- ✅ Migration đã tạo

**Hệ thống đã có thể phân biệt và đồng bộ theo từng kiosk!** 🎉

