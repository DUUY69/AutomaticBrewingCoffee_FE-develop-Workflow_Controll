# 🔍 Hướng Dẫn Thêm KioskId Support Cho Workflow_Controll

## 📋 Tổng Quan

BE đã gửi `KioskId` trong request để Workflow_Controll có thể:
- ✅ **Phân biệt kiosk** khi quản lý nhiều kiosk
- ✅ **Route workflow** đến đúng kiosk device
- ✅ **Log theo kiosk** để debug dễ hơn
- ✅ **Đồng bộ** workflow execution theo kiosk

## ✅ Đã Thực Hiện

### 1. **Nhận KioskId từ Request**
- ✅ File: `WorkFlowController/workflow_service.py`
- ✅ API: `POST /api/run-by-name`
- ✅ Nhận `kiosk_id` hoặc `kioskId` từ request body
- ✅ Lưu vào workflow metadata: `wf['_kiosk_id']`

### 2. **Lưu KioskId trong Workflow Metadata**
- ✅ Workflow execution lưu `_kiosk_id` trong workflow JSON
- ✅ Worker loop có thể đọc `_kiosk_id` khi xử lý

### 3. **Gửi KioskId trong Callback** (Optional)
- ✅ Thêm `kiosk_id` vào callback payload (nếu có)
- ✅ BE đã có KioskId trong WorkflowExecution, nhưng gửi thêm để confirm

---

## 📝 Request Format Từ BE

### **BE Gửi Request:**

```json
POST /api/run-by-name
{
  "workflow_name": "coffee_basic",
  "order_id": "ORDER123",
  "kiosk_id": "KIOSK456",  // ← KioskId được gửi
  "callback_url": "http://localhost:7554/api/v1/workflow-callback",
  "params": {
    "orderId": "ORDER123",
    "kioskId": "KIOSK456",  // ← Cũng có trong params
    "productIds": [...]
  }
}
```

### **Workflow_Controll Nhận:**

```python
kiosk_id = str(body.get('kiosk_id', '')) or str(body.get('kioskId', ''))
# Support cả snake_case và camelCase

# Lưu vào workflow metadata
wf['_kiosk_id'] = kiosk_id
```

---

## 🔄 Cách Sử Dụng KioskId Trong Workflow_Controll

### **Option 1: Route Đến Đúng Kiosk Device**

Nếu mỗi kiosk có device riêng, có thể sử dụng `kiosk_id` để route:

```python
# Trong dispatch_step hoặc run_workflow
kiosk_id = wf.get('_kiosk_id')
if kiosk_id:
    # Route đến đúng device của kiosk
    device_name = get_device_for_kiosk(kiosk_id)
    request['device'] = device_name
```

### **Option 2: Log Theo Kiosk**

```python
kiosk_id = wf.get('_kiosk_id')
print(f"[WF] Kiosk={kiosk_id} Workflow={wf_id} Step={step_id} ...")
```

### **Option 3: Filter/Query Theo Kiosk**

```python
# Có thể query workflows đang chạy theo kiosk
def get_running_workflows_for_kiosk(kiosk_id: str):
    # Tìm workflows trong inbox/outbox có _kiosk_id = kiosk_id
    pass
```

---

## 📤 Callback Format

### **Workflow_Controll Gửi Callback:**

```json
POST http://localhost:7554/api/v1/workflow-callback
{
  "run_id": "wf_ORDER123_1704067200",
  "order_id": "ORDER123",
  "kiosk_id": "KIOSK456",  // ← Thêm vào callback (optional)
  "workflow_name": "coffee_basic.json",
  "status": "completed",
  "completed_at": "2025-01-01T12:01:30Z",
  "results": [...]
}
```

**Lưu ý**: KioskId trong callback là **optional** vì BE đã có trong `WorkflowExecution`, nhưng gửi thêm để confirm.

---

## ✅ Code Changes Đã Thực Hiện

### 1. **Nhận KioskId từ Request** (Line ~385)

```python
kiosk_id = str(body.get('kiosk_id', '')) or str(body.get('kioskId', ''))
```

### 2. **Lưu vào Workflow Metadata** (Line ~432)

```python
if kiosk_id:
    wf['_kiosk_id'] = kiosk_id
```

### 3. **Đọc KioskId trong Worker Loop** (Line ~247)

```python
kiosk_id = wf.get('_kiosk_id')
```

### 4. **Gửi trong Callback** (Line ~471)

```python
if kiosk_id:
    payload['kiosk_id'] = kiosk_id
```

---

## 🎯 Use Cases

### **1. Multiple Kiosks - Mỗi Kiosk Có Device Riêng**

```python
# Config mapping: kiosk_id -> device_name
KIOSK_DEVICE_MAP = {
    'KIOSK1': 'ArmDevice1',
    'KIOSK2': 'ArmDevice2',
    'KIOSK3': 'IotDevice1'
}

# Trong workflow, route đến đúng device
kiosk_id = wf.get('_kiosk_id')
if kiosk_id and kiosk_id in KIOSK_DEVICE_MAP:
    device = KIOSK_DEVICE_MAP[kiosk_id]
    # Update request để dùng đúng device
```

### **2. Logging & Monitoring**

```python
kiosk_id = wf.get('_kiosk_id', 'unknown')
print(f"[WF] [Kiosk={kiosk_id}] Workflow {wf_id} started")
print(f"[WF] [Kiosk={kiosk_id}] Step {step_id} completed")
```

### **3. Query Workflows Theo Kiosk**

```python
def get_workflows_for_kiosk(kiosk_id: str):
    workflows = []
    for file in os.listdir(inbox_dir):
        wf = read_json(os.path.join(inbox_dir, file))
        if wf.get('_kiosk_id') == kiosk_id:
            workflows.append(wf)
    return workflows
```

---

## ✅ Checklist

- [x] **Nhận `kiosk_id` từ request body** (support cả snake_case và camelCase)
- [x] **Lưu `_kiosk_id` vào workflow metadata**
- [x] **Đọc `_kiosk_id` trong worker loop**
- [x] **Gửi `kiosk_id` trong callback** (optional)
- [ ] **Route workflow đến đúng device theo kiosk** (tùy implementation)
- [ ] **Log theo kiosk** (optional, nhưng recommended)
- [ ] **Filter/Query workflows theo kiosk** (nếu cần)

---

## 🔍 Test

### **Test với cURL:**

```bash
curl -X POST http://localhost:8003/api/run-by-name \
  -H "Content-Type: application/json" \
  -d '{
    "workflow_name": "coffee_basic",
    "order_id": "ORDER123",
    "kiosk_id": "KIOSK456",  // ← Test với kiosk_id
    "callback_url": "http://localhost:7554/api/v1/workflow-callback",
    "params": {
      "orderId": "ORDER123",
      "kioskId": "KIOSK456"
    }
  }'
```

---

## 📝 Notes

1. **KioskId là Optional**: 
   - Nếu không có, workflow vẫn chạy bình thường
   - Nhưng nên có để phân biệt kiosk khi có nhiều kiosk

2. **Support Cả Snake_Case và CamelCase**:
   - `kiosk_id` (snake_case) - Python style
   - `kioskId` (camelCase) - JSON/C# style
   - Code sẽ check cả 2

3. **Callback KioskId là Optional**:
   - BE đã có KioskId trong WorkflowExecution
   - Gửi thêm trong callback để confirm và dễ debug

---

**Workflow_Controll đã sẵn sàng để nhận diện và xử lý theo kiosk!** 🎉

