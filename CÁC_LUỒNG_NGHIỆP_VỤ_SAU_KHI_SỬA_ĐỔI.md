# Các Luồng Nghiệp Vụ Sau Khi Sửa Đổi

## 📋 Tổng Quan

Sau khi loại bỏ Redis, RabbitMQ, Azure IoT và tích hợp Workflow_Controll, các luồng nghiệp vụ được thay đổi như sau:

---

## 🔄 1. LUỒNG TẠO ĐƠN HÀNG VÀ THỰC THI WORKFLOW

### 1.1. **Sequence Diagram**

```
Client (Kiosk)           BE API              SQL Server        Workflow_Controll
     |                      |                     |                    |
     |---POST /orders------>|                     |                    |
     |                      |                     |                    |
     |                      |---Health Check----->|                    |
     |                      |<-----OK-------------|                    |
     |                      |                     |                    |
     |                      |---Validate Kiosk--->|                    |
     |                      |<-----OK-------------|                    |
     |                      |                     |                    |
     |                      |---Check Ingredients->|                    |
     |                      |<-----OK-------------|                    |
     |                      |                     |                    |
     |                      |---Generate OrderCode|                    |
     |                      |  (from DB sequence) |                    |
     |                      |<-----ORDER001-------|                    |
     |                      |                     |                    |
     |                      |---Create Order----->|                    |
     |                      |---Create OrderDetail|                    |
     |                      |<-----Saved----------|                    |
     |                      |                     |                    |
     |                      |---Create Payment--->|                    |
     |                      |<-----Saved----------|                    |
     |                      |                     |                    |
     |<---Order Created-----|                     |                    |
     |  + Payment URL       |                     |                    |
     |                      |                     |                    |
     |  [User thanh toán]   |                     |                    |
     |                      |                     |                    |
     |---Payment Callback-->|                     |                    |
     |                      |---Update Payment--->|                    |
     |                      |---Update Order----->|                    |
     |                      |<-----Updated--------|                    |
     |                      |                     |                    |
     |                      |---Find Workflow---->|                    |
     |                      |<-----Workflow-------|                    |
     |                      |                     |                    |
     |                      |---Create Execution->|                    |
     |                      |<-----ExecutionId----|                    |
     |                      |                     |                    |
     |                      |---POST /api/run-by-name--->|            |
     |                      |                      |     |            |
     |                      |<----{ok:true,-------|     |            |
     |                      |      run_id:xxx}----|     |            |
     |                      |                     |     |            |
     |                      |                     |     |--[Chạy workflow]
     |                      |                     |     |             |
     |                      |                     |     |--[Execute steps]
     |                      |                     |     |             |
     |                      |<---Callback HTTP----|     |            |
     |                      |  (workflow done)    |     |            |
     |                      |                     |     |            |
     |                      |---Update Execution->|                    |
     |                      |---Update Order----->|                    |
     |                      |<-----Updated--------|                    |
     |                      |                     |                    |
     |                      |---Send Notification|                    |
     |                      |  (via SignalR)      |                    |
     |                      |                     |                    |
```

### 1.2. **Chi Tiết Các Bước**

#### **Bước 1: Client (Kiosk) Gửi Request Tạo Đơn Hàng**
```
POST /api/v1/orders
Headers: X-API-KEY: {kiosk_api_key}
Body: {
  "KioskId": "KIOSK001",
  "ClientId": "CLIENT123",
  "OrderDetails": [...],
  "PaymentGateway": "VNPay",
  "OrderType": "Immediate"
}
```

#### **Bước 2: BE Validate và Tạo Đơn Hàng**
1. ✅ Validate Kiosk (check status, health check)
2. ✅ Check ingredients available
3. ✅ Generate OrderCode từ **Database** (không dùng Redis nữa)
   ```sql
   -- Dùng SQL Server sequence hoặc counter table
   SELECT NEXT VALUE FOR OrderSequence;
   -- Hoặc GUID-based: {orgCode}-{storeId}-{kioskId}-{timestamp}-{guid}
   ```
4. ✅ Create Order record
5. ✅ Create OrderDetails records
6. ✅ Calculate total amount
7. ✅ Create Payment record (status: Pending)

#### **Bước 3: Tạo Payment URL và Return**
```
Response: {
  "OrderId": "ORDER001",
  "OrderCode": "ORG-STORE-KIOSK-20250101-ABC123",
  "PaymentUrl": "https://vnpay...",
  "Status": "Pending"
}
```

#### **Bước 4: User Thanh Toán**
- User redirect đến VNPay/MPOS
- Thanh toán thành công
- Payment gateway callback về BE

#### **Bước 5: Payment Callback Handler**
```csharp
// HandleMPOSPaymentCallback() hoặc HandleVNPAYPaymentCallback()
// Xử lý TRỰC TIẾP (không qua RabbitMQ):

1. Parse payment callback request
2. Update Payment status = "Success"
3. Update Order status = "Preparing"
4. Save to database
5. Continue to workflow execution
```

#### **Bước 6: Tìm Workflow và Tạo Execution**
```csharp
1. Lấy Product từ OrderDetails
2. Tìm Workflow theo ProductId (hoặc WorkflowName)
3. Tạo WorkflowExecution record:
   - ExecutionId = Guid.NewGuid()
   - RunId = $"wf_{orderId}_{timestamp}"
   - Status = "queued"
   - WorkflowName = workflow.WorkflowName
   - CallbackUrl = "http://be/api/v1/workflow-callback"
4. Save to database
5. Update Order.WorkflowExecutionId và Order.WorkflowRunId
```

#### **Bước 7: Gọi Workflow_Controll API**
```csharp
// POST http://workflow-controller:8003/api/run-by-name
Request: {
  "workflow_name": "coffee_basic",
  "order_id": "ORDER001",
  "callback_url": "http://be/api/v1/workflow-callback",
  "params": {
    "device": "IceMake",
    // ... other parameters
  }
}

Response: {
  "ok": true,
  "run_id": "wf_ORDER001_1704067200",
  "workflow_name": "coffee_basic.json",
  "status": "queued",
  "estimated_time": 50
}
```

#### **Bước 8: Workflow_Controll Thực Thi**
```
Workflow_Controll:
  1. Load workflow từ workflows/coffee_basic.json
  2. Tạo run_id
  3. Queue vào inbox/
  4. Worker loop xử lý:
     - Đọc từ inbox/
     - Chạy từng step tuần tự:
       * Step 1: arm_move_to_ice (system: arm)
       * Step 2: ice_drop (system: iot)
       * Step 3: arm_go_home (system: arm)
     - Ghi kết quả vào outbox/
     - Nếu có callback_url → Gửi callback về BE
```

#### **Bước 9: Workflow_Controll Callback về BE**
```
POST http://be/api/v1/workflow-callback
Body: {
  "run_id": "wf_ORDER001_1704067200",
  "order_id": "ORDER001",
  "workflow_name": "coffee_basic.json",
  "status": "completed",  // hoặc "failed"
  "completed_at": "2025-01-01T12:01:30Z",
  "results": [
    {
      "step": "arm_move_to_ice",
      "response": { "ok": true }
    },
    {
      "step": "ice_drop",
      "response": { "ok": true }
    }
  ]
}
```

#### **Bước 10: BE Xử Lý Callback**
```csharp
// WorkflowCallbackController.HandleCallback()
1. Tìm WorkflowExecution theo RunId
2. Update WorkflowExecution:
   - Status = "completed" hoặc "failed"
   - CompletedDate = DateTime.UtcNow (nếu completed)
   - FailedDate = DateTime.UtcNow (nếu failed)
   - ResultsJson = serialize(results)
   - ErrorMessage = error (nếu failed)
3. Update Order:
   - Status = "Completed" (nếu workflow completed)
   - Status = "Failed" (nếu workflow failed)
   - CompletedDate = DateTime.UtcNow
4. Save to database
5. Gửi Notification TRỰC TIẾP (không qua RabbitMQ):
   - SignalR: NotificationHub.Clients.All.SendAsync("OrderCompleted", orderDto)
   - Hoặc NotificationService.SendNotificationAsync(...)
```

---

## 💳 2. LUỒNG THANH TOÁN

### 2.1. **VNPay Payment Flow**

```
Client              BE API           VNPay           SQL Server
  |                   |                |                 |
  |---Create Order--->|                |                 |
  |<---Payment URL----|                |                 |
  |                   |                |                 |
  |---Redirect------->VNPay            |                 |
  |                   |                |                 |
  |  [User thanh toán trên VNPay]      |                 |
  |                   |                |                 |
  |                   |<---Callback----|                 |
  |                   |   (success)    |                 |
  |                   |                |                 |
  |                   |---Update Payment------------->|
  |                   |---Update Order-------------->|
  |                   |<-----Updated-----------------|
  |                   |                |                 |
  |                   |---Start Workflow             |                 |
  |<---Redirect-------|  (HTTP call)   |                 |
  |  (success page)   |                |                 |
```

**Chi Tiết:**
1. User redirect đến VNPay
2. User thanh toán trên VNPay
3. VNPay callback: `GET /api/v1/orders/vnpay-system/payment-callback?{params}`
4. **Xử lý trực tiếp** (không qua RabbitMQ):
   ```csharp
   // HandleVNPAYPaymentCallback()
   - Parse callback params
   - Verify signature
   - Update Payment status = "Success"
   - Update Order status = "Preparing"
   - Save to DB
   - Gọi Workflow_Controll API (như bước 7 ở trên)
   ```
5. Return success page cho user

### 2.2. **MPOS Payment Flow**

Tương tự VNPay, nhưng:
- Callback: `POST /api/v1/orders/mpos-system/payment-callback`
- Format khác nhưng logic tương tự

---

## 🔔 3. LUỒNG NOTIFICATION (Không Còn RabbitMQ)

### 3.1. **Cũ (Có RabbitMQ):**
```
Service → Publish Message (RabbitMQ) → Subscriber → NotificationService → SignalR/Email
```

### 3.2. **Mới (Direct Call):**
```
Service → NotificationService.SendAsync() → SignalR/Email trực tiếp
```

**Ví dụ:**
```csharp
// Trong OrderService.HandleOrderCompleteCallback()
// THAY VÌ:
// await _capPublisher.PublishAsync(NotificationCapTopic.NotificationOrder, ...);

// THÀNH:
await _notificationService.SendOrderNotificationAsync(new NotificationDto
{
    OrderId = order.OrderId,
    Type = ENotificationType.OrderCompleted,
    Message = "Đơn hàng đã hoàn thành"
});

// Hoặc trực tiếp qua SignalR:
await _notificationHub.Clients
    .Group($"order_{orderId}")
    .SendAsync("OrderCompleted", orderDto);
```

---

## 🔐 4. LUỒNG AUTHENTICATION & REFRESH TOKEN (Không Còn Redis)

### 4.1. **Login Flow**

```
Client           BE API         SQL Server
  |                |                |
  |---Login------->|                |
  |                |---Validate---->|
  |                |<----Account----|
  |                |                |
  |                |---Generate JWT-|  (access token + refresh token)
  |                |                |
  |                |---Save Refresh |  (vào Account.RefreshToken column)
  |                |   Token-------->|
  |                |<-----Saved-----|
  |                |                |
  |<---JWT + RT----|                |
```

**Chi Tiết:**
```csharp
// AuthService.Login()
1. Validate credentials
2. Generate JWT Access Token (short expiry: 1 hour)
3. Generate Refresh Token (long expiry: 30 days)
4. **Lưu Refresh Token vào Account.RefreshToken** (không dùng Redis)
   ```sql
   UPDATE Accounts 
   SET RefreshToken = '{refreshToken}'
   WHERE AccountId = '{accountId}'
   ```
5. Return JWT + RefreshToken
```

### 4.2. **Refresh Token Flow**

```
Client           BE API         SQL Server
  |                |                |
  |---Refresh----->|                |
  |   (old RT)     |                |
  |                |---Get Account->|
  |                |   (by RT)      |
  |                |<----Account----|
  |                |                |
  |                |---Validate RT--|  (check trong DB)
  |                |                |
  |                |---Generate New |  (access + refresh)
  |                |   Tokens-------|  |
  |                |                |
  |                |---Update RT---->|  (save new RT)
  |                |<-----Updated----|
  |                |                |
  |<---New JWT + RT|                |
```

**Chi Tiết:**
```csharp
// AuthService.RefreshToken()
1. Lấy refreshToken từ request
2. **Tìm Account trong DB** theo RefreshToken (không query Redis)
   ```csharp
   var account = await _unitOfWork.GetRepository<Account>()
       .SingleOrDefaultAsync(x => x.RefreshToken == refreshToken);
   ```
3. Validate refreshToken (check expiry, check account exists)
4. Generate new Access Token + new Refresh Token
5. **Update Account.RefreshToken** trong DB
6. Return new tokens
```

### 4.3. **Logout Flow**

```
Client           BE API         SQL Server
  |                |                |
  |---Logout------>|                |
  |                |---Clear RT----->|  (set RefreshToken = null)
  |                |<-----Updated----|
  |                |                |
  |<-----OK--------|                |
```

**Chi Tiết:**
```csharp
// AuthService.Logout()
1. Lấy AccountId từ JWT
2. **Clear RefreshToken trong DB** (không xóa trong Redis)
   ```sql
   UPDATE Accounts 
   SET RefreshToken = NULL
   WHERE AccountId = '{accountId}'
   ```
3. Return success
```

---

## 📧 5. LUỒNG GỬI EMAIL (Không Còn RabbitMQ)

### 5.1. **Cũ (Có RabbitMQ):**
```
OrganizationService → Publish Email Message → EmailCapSubscriber → EmailService → Send Email
```

### 5.2. **Mới (Direct Call):**
```
OrganizationService → EmailService.SendInvitationEmailAsync() → Send Email trực tiếp
```

**Ví dụ:**
```csharp
// Trong OrganizationService.InviteUser()
// THAY VÌ:
// await _capPublisher.PublishAsync(EmailCapTopic.EmailInvitation, ...);

// THÀNH:
await _emailService.SendInvitationEmailAsync(new EmailInvitationDto
{
    Email = userEmail,
    OrganizationName = org.Name,
    InvitationLink = inviteLink
});
```

---

## ⚙️ 6. LUỒNG QUẢN LÝ WORKFLOW EXECUTION

### 6.1. **Query Workflow Execution Status**

```
Client              BE API              SQL Server
  |                   |                     |
  |---GET /executions->|                     |
  |   ?orderId=xxx    |                     |
  |                   |---Query Execution-->|
  |                   |<-----List-----------|
  |<---Executions-----|                     |
```

**Chi Tiết:**
```csharp
// WorkflowExecutionController.GetExecutions()
GET /api/v1/workflow-executions?orderId=ORDER001&status=completed

1. Query WorkflowExecution từ DB
2. Filter theo OrderId, Status, etc.
3. Paginate results
4. Return list
```

### 6.2. **Get Execution by Run ID**

```
Client              BE API              SQL Server        Workflow_Controll
  |                   |                     |                    |
  |---GET /executions->|                     |                    |
  |   /run/{runId}    |                     |                    |
  |                   |---Query Execution-->|                    |
  |                   |<-----Execution------|                    |
  |                   |                     |                    |
  |                   |---GET /run-status-->|  (nếu cần realtime)
  |                   |   /{runId}          |                    |
  |                   |<----Status----------|                    |
  |                   |                     |                    |
  |<---Execution +----|                     |                    |
  |    Status         |                     |                    |
```

---

## 🔄 7. LUỒNG XỬ LÝ LỖI VÀ RETRY

### 7.1. **Workflow Execution Failed**

```
Workflow_Controll → Callback (failed) → BE API → Update DB → Send Notification
```

**Chi Tiết:**
```csharp
// WorkflowCallbackController.HandleCallback()
// Nếu status = "failed":

1. Update WorkflowExecution:
   - Status = "failed"
   - FailedDate = DateTime.UtcNow
   - ErrorMessage = callback.Error
   - ResultsJson = callback.Results
2. Update Order:
   - Status = "Failed"
   - FailedDate = DateTime.UtcNow
3. Save to DB
4. Send notification (OrderFailed)
5. Có thể trigger retry logic (nếu cần)
```

### 7.2. **HTTP Call Timeout/Error**

```
BE API → Workflow_Controll API
  ↓ (timeout/error)
BE API → Log error → Update Execution status = "failed" → Notify admin
```

**Chi Tiết:**
```csharp
// WorkflowHttpClient.RunWorkflowByNameAsync()
try
{
    var response = await _httpClient.PostAsJsonAsync(...);
    // Handle success
}
catch (HttpRequestException ex)
{
    // Log error
    _logger.LogError(ex, "Failed to call Workflow_Controll");
    
    // Update execution status = "failed"
    // Notify admin
}
```

---

## 📊 8. LUỒNG ORDER CODE GENERATION (Không Còn Redis)

### 8.1. **Cũ (Dùng Redis):**
```
OrderService → Redis.INCR("order:seq:{date}") → Get sequence number
```

### 8.2. **Mới (Dùng Database):**

#### **Option 1: SQL Server SEQUENCE**
```sql
-- Tạo sequence
CREATE SEQUENCE OrderSequence
    START WITH 1
    INCREMENT BY 1;

-- Sử dụng
SELECT NEXT VALUE FOR OrderSequence;
```

#### **Option 2: Counter Table**
```sql
-- Tạo table
CREATE TABLE OrderCounters (
    CounterKey NVARCHAR(50) PRIMARY KEY,
    CounterValue BIGINT DEFAULT 0,
    UpdatedDate DATETIME2
);

-- Update counter
UPDATE OrderCounters 
SET CounterValue = CounterValue + 1,
    UpdatedDate = GETUTCDATE()
WHERE CounterKey = 'ORDER:2025-01-01'
OUTPUT INSERTED.CounterValue;
```

#### **Option 3: GUID-Based (Không cần sequence)**
```csharp
var orderCode = $"{orgCode}-{storeId}-{kioskId}-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString().Substring(0, 8)}";
// Result: "ORG-STORE-KIOSK-20250101120000-A1B2C3D4"
```

---

## 🔍 9. LUỒNG QUERY & TRACKING

### 9.1. **Query Orders với Workflow Status**

```
Client → GET /api/v1/orders?workflowStatus=completed → BE → Query DB (join WorkflowExecution) → Return
```

### 9.2. **Real-time Status via SignalR**

```
BE → SignalR Hub → Client (browser/app)
  - Order status changed
  - Workflow execution status changed
  - Notification sent
```

---

## 📝 10. TÓM TẮT CÁC THAY ĐỔI CHÍNH

### ✅ **Thay Đổi:**
1. ❌ **Không còn RabbitMQ**: Tất cả message queue → HTTP direct calls
2. ❌ **Không còn Redis**: 
   - OrderCode → Database sequence/table
   - RefreshToken → Account.RefreshToken column
3. ✅ **Workflow Execution**: Gọi trực tiếp Workflow_Controll HTTP API
4. ✅ **Notifications**: Direct call → SignalR/Email service
5. ✅ **Payment Callbacks**: Xử lý trực tiếp, không publish message

### ✅ **Luồng Mới:**
- **Đồng bộ hơn**: HTTP calls có response ngay
- **Đơn giản hơn**: Ít component, ít dependency
- **Dễ debug hơn**: Có thể trace qua HTTP logs
- **Trực tiếp hơn**: Không qua message broker

---

*Tài liệu này mô tả chi tiết các luồng nghiệp vụ sau khi đã sửa đổi toàn bộ hệ thống*

