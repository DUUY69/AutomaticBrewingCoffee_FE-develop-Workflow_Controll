# 🔗 Hướng Dẫn Kết Nối Hệ Thống

## 📋 Tổng Quan Kiến Trúc

Hệ thống gồm 3 thành phần chính:

```
┌─────────────────────┐
│   Frontend (FE)     │  Next.js - Port 3000
│  AutomaticBrewing   │
│   Coffee_FE-develop │
└──────────┬──────────┘
           │ HTTP/HTTPS
           │ /api/v1/*
           ▼
┌─────────────────────┐
│   Backend (BE)      │  ASP.NET Core - Port 5100/7554
│  AutomaticBrewing   │
│   Coffee_BE         │
└──────────┬──────────┘
           │ HTTP
           │ WorkflowHttpClient
           ▼
┌─────────────────────┐
│ Workflow_Controll   │  Python Services
│                     │
│  ┌───────────────┐  │
│  │ WorkFlowCtrl  │  │  Port 8003
│  │ (Main)        │  │
│  └───────┬───────┘  │
│          │          │
│    ┌─────┴─────┐    │
│    │           │    │
│    ▼           ▼    │
│  ┌─────┐   ┌─────┐ │
│  │ Arm │   │ IoT │ │
│  │ 8001│   │ 8002│ │
│  └─────┘   └─────┘ │
└─────────────────────┘
```

---

## 🔄 1. Kết Nối Frontend → Backend

### 1.1. Cấu Hình Frontend

**File:** `AutomaticBrewingCoffee_FE-develop/lib/axios.ts`

```typescript
baseURL: process.env.NODE_ENV === 'development' 
  ? '/api/v1'  // Development: dùng Next.js proxy
  : process.env.NEXT_PUBLIC_API_BASE_URL  // Production: URL thực tế
```

**File:** `AutomaticBrewingCoffee_FE-develop/next.config.mjs`

```javascript
async rewrites() {
  return [
    {
      source: '/api/v1/:path*',
      destination: 'http://localhost:5100/api/v1/:path*',  // Proxy đến Backend
    },
  ];
}
```

### 1.2. Cách Hoạt Động

**Development Mode:**
- Frontend chạy trên `http://localhost:3000`
- Request đến `/api/v1/*` được Next.js proxy đến `http://localhost:5100/api/v1/*`
- Tránh lỗi CORS

**Production Mode:**
- Frontend gọi trực tiếp đến `NEXT_PUBLIC_API_BASE_URL`
- Cần cấu hình biến môi trường: `NEXT_PUBLIC_API_BASE_URL=http://your-backend-url:7554`

### 1.3. API Endpoints

**File:** `AutomaticBrewingCoffee_FE-develop/constants/api.constant.ts`

Tất cả API endpoints được định nghĩa trong file này:
- `/auth/*` - Authentication
- `/devices/*` - Quản lý thiết bị
- `/kiosks/*` - Quản lý kiosk
- `/workflows/*` - Quản lý workflow
- `/orders/*` - Quản lý đơn hàng
- ... và nhiều endpoints khác

### 1.4. Authentication

Frontend sử dụng JWT token:
- Token được lưu trong Cookie: `accessToken`
- Tự động gửi trong header: `Authorization: Bearer {token}`
- Tự động refresh token khi hết hạn

---

## 🔄 2. Kết Nối Backend → Workflow_Controll

### 2.1. Cấu Hình Backend

**File:** `AutomaticBrewingCoffee_BE/AutomaticBrewingCoffee.Main/APIs/appsettings.json`

```json
{
  "WorkflowController": {
    "BaseUrl": "http://localhost:8003",
    "TimeoutSeconds": 30,
    "RetryCount": 3
  }
}
```

### 2.2. WorkflowHttpClient

**File:** `AutomaticBrewingCoffee_BE/.../Services/HttpClients/WorkflowHttpClient.cs`

Backend sử dụng `WorkflowHttpClient` để giao tiếp với Workflow_Controll:

```csharp
// Khởi tạo
var baseUrl = _configuration["WorkflowController:BaseUrl"] ?? "http://localhost:8003";
_httpClient.BaseAddress = new Uri(baseUrl);
```

### 2.3. API Endpoints

#### **POST `/api/run-by-name`** - Chạy workflow

**Request:**
```json
{
  "workflow_name": "coffee_basic",
  "order_id": "ORDER123",
  "kiosk_id": "KIOSK456",
  "callback_url": "http://localhost:7554/api/v1/workflow-callback",
  "params": {
    "device": "IceMake2"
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
  "estimated_time": 50
}
```

#### **GET `/api/run-status/{runId}`** - Lấy trạng thái workflow

**Response:**
```json
{
  "ok": true,
  "run_id": "wf_ORDER123_1704067200",
  "status": "completed|running|failed",
  "results": [...]
}
```

### 2.4. Callback từ Workflow_Controll

**Endpoint:** `POST /api/v1/workflow-callback`

Workflow_Controll gửi callback về Backend khi workflow hoàn thành hoặc thất bại:

```json
{
  "run_id": "wf_ORDER123_1704067200",
  "order_id": "ORDER123",
  "kiosk_id": "KIOSK456",
  "workflow_name": "coffee_basic.json",
  "status": "completed|failed",
  "completed_at": "2025-01-01T12:01:30Z",
  "error": "Error message",
  "results": [...]
}
```

---

## 🔄 3. Kết Nối Nội Bộ Workflow_Controll

### 3.1. Cấu Hình

**File:** `Workflow_Controll/New_code/WorkFlowController/.env_workflow_config`

```env
# Prefer HTTP endpoints over file-based when enabled
USE_HTTP=1
ARM_HTTP=http://127.0.0.1:8001
IOT_HTTP=http://127.0.0.1:8002
```

### 3.2. Các Service

#### **WorkFlowController** (Port 8003)
- Service chính, nhận request từ Backend
- Điều phối workflow execution
- Gọi ArmController và IotController qua HTTP

#### **ArmController** (Port 8001)
- Điều khiển robot arm (FR5)
- Kết nối qua TCP/IP (XMLRPC)
- Cấu hình: `Workflow_Controll/New_code/ArmController/.env_arm_config`

#### **IotController** (Port 8002)
- Điều khiển thiết bị IoT (Pump, Scale, IceMake)
- Kết nối qua Serial Port (COM)
- Cấu hình: `Workflow_Controll/New_code/IotController/.env_iot_config` hoặc `devices.json`

### 3.3. Luồng Hoạt Động

```
Backend
  └─→ POST /api/run-by-name
      └─→ WorkFlowController (8003)
          ├─→ Load workflow từ workflows/*.json
          ├─→ Parse steps
          ├─→ Execute từng step:
          │   ├─→ arm_* → ArmController (8001)
          │   └─→ iot_* → IotController (8002)
          └─→ Gửi callback về Backend
```

---

## 🚀 4. Khởi Động Hệ Thống

### 4.1. Khởi Động Workflow_Controll

**File:** `Workflow_Controll/run_all_servers.bat`

```batch
@echo off
echo Tu dong dong bo thiet bi tu file setup
cd /d D:\2025\Arm-3-11\Workflow_Controll\New_code
python auto_sync_from_setup.py
timeout /t 3

echo Khoi dong cac service
start "ArmController" cmd /k "cd /d ...\ArmController && python arm_controller.py"
timeout /t 2
start "IotController" cmd /k "cd /d ...\IotController && python iot_service.py"
timeout /t 2
start "WorkFlowController" cmd /k "cd /d ...\WorkFlowController && python workflow_service.py"
```

**Thứ tự khởi động:**
1. ✅ Đồng bộ thiết bị từ setup folder
2. ✅ Khởi động ArmController (port 8001)
3. ✅ Khởi động IotController (port 8002)
4. ✅ Khởi động WorkFlowController (port 8003)

### 4.2. Khởi Động Backend

**Cách 1: Visual Studio**
- Mở solution: `AutomaticBrewingCoffee.Main/AutomaticBrewingCoffee.sln`
- Set `APIs` project làm startup project
- Chạy (F5) hoặc Debug

**Cách 2: Command Line**
```bash
cd AutomaticBrewingCoffee_BE/AutomaticBrewingCoffee.Main/APIs
dotnet run
```

**Port mặc định:** 
- Development: `5100` (theo `launchSettings.json`)
- Production: `7554` (theo `appsettings.json`)

### 4.3. Khởi Động Frontend

```bash
cd AutomaticBrewingCoffee_FE-develop
npm install  # Lần đầu tiên
npm run dev
```

**Port mặc định:** `3000`

---

## ⚙️ 5. Cấu Hình Chi Tiết

### 5.1. Backend Configuration

**File:** `appsettings.json`

```json
{
  "WorkflowController": {
    "BaseUrl": "http://localhost:8003",  // URL của WorkFlowController
    "TimeoutSeconds": 30,                // Timeout cho HTTP requests
    "RetryCount": 3                      // Số lần retry khi lỗi
  },
  "BaseUrl": "http://localhost:7554",    // URL của Backend
  "ConnectionStrings": {
    "Db": "..."                          // Connection string SQL Server
  }
}
```

### 5.2. Frontend Configuration

**File:** `.env.local` (tạo mới nếu chưa có)

```env
# Development: không cần (dùng Next.js proxy)
# Production: cấu hình URL Backend
NEXT_PUBLIC_API_BASE_URL=http://localhost:7554
```

### 5.3. Workflow_Controll Configuration

**WorkFlowController:** `.env_workflow_config`
```env
USE_HTTP=1
ARM_HTTP=http://127.0.0.1:8001
IOT_HTTP=http://127.0.0.1:8002
```

**ArmController:** `.env_arm_config`
```env
ROBOT_IP=192.168.58.2
XMLRPC_PORT=20003
TCP_UPLOAD_PORT=20010
```

**IotController:** `.env_iot_config` hoặc `devices.json`
```json
{
  "Pump": {
    "com": "COM7",
    "baud": "115200",
    "device_id": "DEVICE_ID_001"
  }
}
```

---

## 🔍 6. Kiểm Tra Kết Nối

### 6.1. Kiểm Tra Workflow_Controll

```bash
# Kiểm tra WorkFlowController
curl http://localhost:8003/api/run-status/test

# Kiểm tra ArmController
curl http://localhost:8001/health

# Kiểm tra IotController
curl http://localhost:8002/devices
```

### 6.2. Kiểm Tra Backend

```bash
# Kiểm tra health
curl http://localhost:7554/api/v1/health

# Kiểm tra kết nối Workflow_Controll
# (Xem log trong Backend khi gọi workflow)
```

### 6.3. Kiểm Tra Frontend

- Mở browser: `http://localhost:3000`
- Kiểm tra Network tab trong DevTools
- Xem các request đến `/api/v1/*`

---

## 🐛 7. Troubleshooting

### ❌ Lỗi: Frontend không kết nối được Backend

**Nguyên nhân:**
- Backend chưa chạy
- Port không đúng
- CORS issue

**Giải pháp:**
1. Kiểm tra Backend đang chạy trên port 5100 (dev) hoặc 7554 (prod)
2. Kiểm tra Next.js proxy config trong `next.config.mjs`
3. Kiểm tra CORS settings trong Backend

### ❌ Lỗi: Backend không kết nối được Workflow_Controll

**Nguyên nhân:**
- WorkFlowController chưa chạy
- URL không đúng trong `appsettings.json`
- Firewall chặn

**Giải pháp:**
1. Kiểm tra WorkFlowController đang chạy trên port 8003
2. Kiểm tra `WorkflowController:BaseUrl` trong `appsettings.json`
3. Test kết nối: `curl http://localhost:8003/api/run-status/test`

### ❌ Lỗi: Workflow_Controll không kết nối được Arm/IoT Controller

**Nguyên nhân:**
- ArmController hoặc IotController chưa chạy
- URL không đúng trong `.env_workflow_config`

**Giải pháp:**
1. Kiểm tra các service đang chạy:
   - ArmController: port 8001
   - IotController: port 8002
2. Kiểm tra cấu hình trong `.env_workflow_config`:
   ```
   ARM_HTTP=http://127.0.0.1:8001
   IOT_HTTP=http://127.0.0.1:8002
   ```

### ❌ Lỗi: Callback không về Backend

**Nguyên nhân:**
- Callback URL không đúng
- Backend không nhận được request
- Network issue

**Giải pháp:**
1. Kiểm tra `callback_url` trong request gửi đến Workflow_Controll
2. Kiểm tra endpoint `/api/v1/workflow-callback` trong Backend
3. Xem log của WorkFlowController để kiểm tra callback được gửi

---

## 📋 8. Checklist Kết Nối

### Trước khi chạy hệ thống:

- [ ] ✅ Workflow_Controll services đã khởi động (Arm, IoT, WorkFlow)
- [ ] ✅ Backend đã khởi động và chạy trên port đúng
- [ ] ✅ Frontend đã khởi động và chạy trên port 3000
- [ ] ✅ Database đã kết nối (kiểm tra ConnectionString)
- [ ] ✅ Cấu hình ports đã đúng:
  - Frontend: 3000
  - Backend: 5100 (dev) / 7554 (prod)
  - WorkFlowController: 8003
  - ArmController: 8001
  - IotController: 8002

### Kiểm tra kết nối:

- [ ] ✅ Frontend → Backend: Mở `http://localhost:3000`, đăng nhập thành công
- [ ] ✅ Backend → Workflow_Controll: Test gọi workflow từ Backend
- [ ] ✅ Workflow_Controll → Arm/IoT: Test workflow execution
- [ ] ✅ Callback: Kiểm tra callback về Backend khi workflow hoàn thành

---

## 📝 9. Tóm Tắt

### Luồng Kết Nối:

1. **Frontend** (3000) → **Backend** (5100/7554)
   - Next.js proxy trong development
   - Direct call trong production

2. **Backend** → **WorkFlowController** (8003)
   - WorkflowHttpClient
   - API: `/api/run-by-name`, `/api/run-status/{runId}`

3. **WorkFlowController** → **ArmController** (8001) & **IotController** (8002)
   - HTTP calls
   - Cấu hình trong `.env_workflow_config`

4. **WorkFlowController** → **Backend** (Callback)
   - POST `/api/v1/workflow-callback`
   - Gửi kết quả workflow execution

### Các File Cấu Hình Quan Trọng:

- **Backend:** `appsettings.json` - WorkflowController config
- **Frontend:** `next.config.mjs` - Proxy config
- **WorkFlowController:** `.env_workflow_config` - Service URLs
- **ArmController:** `.env_arm_config` - Robot connection
- **IotController:** `.env_iot_config` hoặc `devices.json` - Device config

---

**Chúc bạn thành công! 🎉**

