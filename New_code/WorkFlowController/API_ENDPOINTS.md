# WORKFLOW CONTROLLER API ENDPOINTS

## ✅ ĐÃ IMPLEMENT

### 1. POST `/api/run-by-name`
**Chạy workflow theo tên (từ workflows/ directory)**

**Request Body:**
```json
{
  "workflow_name": "coffee_basic",  // hoặc "coffee_basic.json"
  "order_id": "ORDER123",           // optional
  "kiosk_id": "KIOSK456",           // optional: để phân biệt kiosk (support cả kioskId)
  "callback_url": "http://localhost:7554/api/v1/workflow-callback",  // optional
  "params": {                        // optional: thay thế biến trong workflow
    "device": "IceMake2",
    "kioskId": "KIOSK456"            // Cũng có thể có trong params
  }
}
```

**Response:**
```json
{
  "ok": true,
  "run_id": "wf_ORDER123_1704067200",
  "workflow_name": "coffee_basic.json",
  "status": "queued",
  "estimated_time": 50  // seconds
}
```

**Cách hoạt động:**
1. Load workflow từ `workflows/{workflow_name}.json`
2. Tạo run_id duy nhất
3. Áp dụng parameters nếu có
4. Ghi vào inbox để worker loop xử lý
5. Worker loop sẽ chạy và gửi callback nếu có callback_url

---

### 2. GET `/api/run-status/{run_id}`
**Lấy trạng thái workflow đang chạy**

**Response:**
```json
{
  "ok": true,
  "run_id": "wf_ORDER123_1704067200",
  "status": "completed|running|failed",
  "results": [
    {
      "step": "arm_move_to_ice",
      "response": { "ok": true }
    }
  ]
}
```

---

### 3. POST `/api/v1/workflow-callback` (trong BE)
**Endpoint nhận callback từ WorkflowController**

**Callback Payload:**
```json
{
  "run_id": "wf_ORDER123_1704067200",
  "order_id": "ORDER123",
  "kiosk_id": "KIOSK456",            // optional: KioskId để phân biệt kiosk
  "workflow_name": "coffee_basic.json",
  "status": "completed|failed",
  "completed_at": "2025-01-01T12:01:30Z",  // nếu completed
  "failed_at": "2025-01-01T12:01:30Z",      // nếu failed
  "error": "Error message",                  // nếu failed
  "results": [
    {
      "step": "arm_move_to_ice",
      "response": { "ok": true }
    }
  ]
}
```

---

## 🔄 LUỒNG HOẠT ĐỘNG

```
BE System
  └─→ POST /api/run-by-name
      Body: {
        workflow_name: "coffee_basic",
        order_id: "ORDER123",
        callback_url: "http://be/api/v1/workflow-callback"
      }
      
WorkflowController
  ├─→ Load workflow từ workflows/coffee_basic.json
  ├─→ Tạo run_id = "wf_ORDER123_1704067200"
  ├─→ Ghi vào inbox/
  └─→ Return { ok: true, run_id: "...", status: "queued" }
      
Worker Loop (WorkflowController)
  ├─→ Đọc workflow từ inbox/
  ├─→ Chạy từng step tuần tự
  ├─→ Ghi kết quả vào outbox/
  └─→ Nếu có callback_url → Gửi callback đến BE
      
WorkflowCallbackController (BE)
  ├─→ Nhận callback từ WorkflowController
  ├─→ Parse status (completed/failed)
  └─→ Publish WorkflowDone/WorkflowFailed event
      
CoffeeMakingStateMachine (BE)
  └─→ Nhận event → CompleteOrder/FailOrder
```

---

## 📝 NOTES

1. **Workflow Name**: Có thể có hoặc không có extension `.json`
2. **Callback**: Chỉ gửi nếu có `callback_url` trong request
3. **Parameters**: Có thể thay thế các biến trong workflow steps
4. **Run ID**: Format `wf_{order_id}_{timestamp}` hoặc UUID
5. **Worker Loop**: Poll inbox mỗi 0.2 giây và tự động xử lý

---

## ✅ TEST

### Test với cURL:
```bash
# Chạy workflow theo tên
curl -X POST http://localhost:8003/api/run-by-name \
  -H "Content-Type: application/json" \
  -d '{
    "workflow_name": "coffee_basic",
    "order_id": "TEST_ORDER_001",
    "callback_url": "http://localhost:7554/api/v1/workflow-callback"
  }'

# Kiểm tra status
curl http://localhost:8003/api/run-status/wf_TEST_ORDER_001_1704067200
```

