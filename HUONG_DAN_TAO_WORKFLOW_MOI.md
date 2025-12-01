# 📘 Hướng Dẫn Tạo Workflow Mới (Thiết Kế Mới)

## 📋 Tổng Quan

Quy trình tạo workflow đã được thiết kế lại để **100% tương thích** với Workflow_Controll. Khi tạo workflow trên Web, hệ thống sẽ:

1. ✅ Lưu vào Database (Workflow + Steps)
2. ✅ Tự động generate `WorkflowJson` (format Workflow_Controll)
3. ✅ Tự động đồng bộ đến Workflow_Controll (lưu file JSON)
4. ✅ Sẵn sàng chạy ngay!

---

## 🎯 Cấu Trúc Step Mới

### **1. Robot Arm Step**

```json
{
  "name": "Move to Ice",
  "type": "arm_move",
  "system": "arm",
  "timeout": 20,
  "request": {
    "type": "run_lua",
    "file": "MoveToMotor.lua"
  },
  "deviceModelId": "FR5_MODEL_ID",
  "sequence": 1,
  "stepCode": "arm_move_to_ice"
}
```

**Lưu ý:**
- `system`: **"arm"** (bắt buộc)
- `request.type`: **"run_lua"** (cho robot arm)
- `request.file`: Tên file Lua script
- `deviceModelId`: ID của DeviceModel (ví dụ: FR5)

### **2. IoT Device Step**

```json
{
  "name": "Drop Ice",
  "type": "iot_command",
  "system": "iot",
  "timeout": 10,
  "request": {
    "command": "send_hex",
    "device": "IceMake",
    "hex": "04 07 AA 02 05 BC FF",
    "flush": true,
    "read_len": 16
  },
  "deviceModelId": "ICEMAKER_MODEL_ID",
  "sequence": 2,
  "stepCode": "ice_drop"
}
```

**Lưu ý:**
- `system`: **"iot"** (bắt buộc)
- `request.device`: **Tên device** (ví dụ: "IceMake", "Pump", "Scale")
  - Tên này phải khớp với tên trong IotController (`devices.json`)
- `request.command`: Loại command (ví dụ: "send_hex", "read", ...)

---

## 🔄 Quy Trình Tạo Workflow

### **Bước 1: Tạo Workflow trên Frontend**

**API:** `POST /api/v1/workflows`

**Request Body:**
```json
{
  "name": "Coffee Basic",
  "type": "Coffee",
  "kioskVersionId": "VERSION_001",
  "steps": [
    {
      "name": "Move to Ice",
      "type": "arm_move",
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
      "type": "iot_command",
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

### **Bước 2: Backend Xử Lý**

1. **Lưu vào Database:**
   - Tạo `Workflow` record
   - Tạo các `Step` records
   - Set `WorkflowId` cho các steps

2. **Generate WorkflowJson:**
   - Chuyển đổi từ Database format → Workflow_Controll format
   - Lưu vào field `WorkflowJson` trong database

3. **Đồng bộ đến Workflow_Controll:**
   - Gọi API: `POST http://localhost:8003/api/workflows`
   - Workflow_Controll lưu file: `workflows/{workflowName}.json`

### **Bước 3: Kết Quả**

**Database:**
- `Workflow.WorkflowJson` chứa JSON string (format Workflow_Controll)
- `Workflow.WorkflowName` = "coffee_basic" (tên file)

**Workflow_Controll:**
- File: `workflows/coffee_basic.json`
- Format: 100% tương thích với Workflow_Controll

---

## 📝 Mapping DeviceModel → Device Name

### **Robot Arm:**

- `DeviceModelId` → Model name (ví dụ: "FR5")
- Request không cần `device` field
- Request format: `{ "type": "run_lua", "file": "..." }`

### **IoT Device:**

- `DeviceModelId` → Device name (ví dụ: "IceMake", "Pump", "Scale")
- Request **phải có** `device` field với tên device
- Tên device phải khớp với tên trong IotController (`devices.json`)

**Ví dụ:**
- DeviceModel: "IceMaker" → Device name: "IceMake"
- DeviceModel: "WaterPump" → Device name: "Pump"
- DeviceModel: "WeightScale" → Device name: "Scale"

---

## 🔍 Kiểm Tra Kết Quả

### **1. Kiểm tra trong Database:**

```sql
SELECT WorkflowId, Name, WorkflowName, WorkflowJson
FROM Workflows
WHERE WorkflowId = 'WF_XXX'
```

### **2. Kiểm tra trong Workflow_Controll:**

```bash
# List workflows
curl http://localhost:8003/api/workflows

# Get workflow
curl http://localhost:8003/api/workflows/coffee_basic.json
```

### **3. Kiểm tra file:**

```bash
# Xem file workflow
cat Workflow_Controll/New_code/WorkFlowController/workflows/coffee_basic.json
```

---

## ⚠️ Lưu Ý Quan Trọng

### **1. Device Name phải khớp**

- ✅ Tên device trong `request.device` phải khớp với tên trong IotController
- ✅ Kiểm tra file: `IotController/devices.json`
- ❌ Nếu không khớp, workflow sẽ lỗi khi chạy

### **2. StepCode là bắt buộc**

- ✅ Mỗi step phải có `stepCode` (dùng làm `id` trong workflow JSON)
- ✅ Format: `{system}_{action}_{target}` (ví dụ: "arm_move_to_ice", "ice_drop")
- ❌ Nếu không có, sẽ dùng `StepId` (UUID, khó đọc)

### **3. System phải đúng**

- ✅ Robot Arm: `system = "arm"`
- ✅ IoT Device: `system = "iot"`
- ❌ Nếu sai, workflow sẽ không chạy được

### **4. Request Format**

**Robot Arm:**
```json
{
  "type": "run_lua",
  "file": "MoveToMotor.lua"
}
```

**IoT Device:**
```json
{
  "command": "send_hex",
  "device": "IceMake",
  "hex": "04 07 AA 02 05 BC FF",
  "flush": true,
  "read_len": 16
}
```

---

## 🐛 Troubleshooting

### ❌ Lỗi: "Workflow not found in Workflow_Controll"

**Nguyên nhân:**
- Workflow chưa được đồng bộ
- `WorkflowName` không đúng

**Giải pháp:**
1. Kiểm tra `WorkflowJson` trong database
2. Kiểm tra file trong `workflows/` folder
3. Đồng bộ lại workflow

### ❌ Lỗi: "Device not found" khi chạy workflow

**Nguyên nhân:**
- Device name không khớp
- Device chưa được đồng bộ với IotController

**Giải pháp:**
1. Kiểm tra `request.device` trong step
2. Kiểm tra `devices.json` trong IotController
3. Đảm bảo device đã được đồng bộ

### ❌ Lỗi: "Unknown system" khi chạy workflow

**Nguyên nhân:**
- `system` field không đúng ("arm" hoặc "iot")

**Giải pháp:**
1. Kiểm tra `system` field trong step
2. Đảm bảo là "arm" hoặc "iot" (chữ thường)

---

## ✅ Checklist Tạo Workflow

- [ ] ✅ Tạo workflow với `name`, `type`, `kioskVersionId`
- [ ] ✅ Thêm steps với đầy đủ thông tin:
  - [ ] `name`, `type`, `system` ("arm" hoặc "iot")
  - [ ] `timeout` (seconds)
  - [ ] `request` (object, không phải string)
  - [ ] `deviceModelId`
  - [ ] `sequence` (thứ tự)
  - [ ] `stepCode` (ID của step)
- [ ] ✅ Kiểm tra `WorkflowJson` đã được generate
- [ ] ✅ Kiểm tra workflow đã được đồng bộ đến Workflow_Controll
- [ ] ✅ Kiểm tra file JSON trong `workflows/` folder
- [ ] ✅ Test chạy workflow

---

## 📝 Ví Dụ Hoàn Chỉnh

### **Workflow: Coffee Basic**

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
      "type": "arm_move",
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
      "type": "iot_command",
      "system": "iot",
      "timeout": 10,
      "request": {
        "command": "send_hex",
        "device": "IceMake",
        "hex": "04 07 AA 02 05 BC FF",
        "flush": true,
        "read_len": 16
      },
      "deviceModelId": "ICEMAKER_MODEL_ID",
      "sequence": 2,
      "stepCode": "ice_drop"
    },
    {
      "name": "Arm Go Home",
      "type": "arm_move",
      "system": "arm",
      "timeout": 20,
      "request": {
        "type": "run_lua",
        "file": "MoveToHome.lua"
      },
      "deviceModelId": "FR5_MODEL_ID",
      "sequence": 3,
      "stepCode": "arm_go_home"
    }
  ]
}
```

**Kết quả trong Database:**
- `WorkflowName`: "coffee_basic"
- `WorkflowJson`: JSON string (format Workflow_Controll)

**Kết quả trong Workflow_Controll:**
- File: `workflows/coffee_basic.json`
- Format: 100% tương thích

**Chạy workflow:**
```http
POST http://localhost:8003/api/run-by-name
{
  "workflow_name": "coffee_basic",
  "order_id": "ORDER123",
  "kiosk_id": "KIOSK456"
}
```

---

**Với thiết kế mới này, workflow tạo trên web sẽ hoạt động hoàn hảo với Workflow_Controll!** 🎉

