# 📦 Vai Trò Thư Mục Setup Trong Kết Nối Hệ Thống

## 📋 Tổng Quan

Thư mục setup `kiosk_b5167176-c3a4-4005-89ca-17693ad322a7_testv0_kios_caffe_setup` là **file cấu hình tự động** được tạo ra khi tạo kiosk mới trên trang Admin. Nó chứa tất cả thông tin cần thiết để **tự động cấu hình và kết nối** thiết bị với Workflow_Controll.

---

## 🎯 Tác Dụng Chính

### 1. **Tự Động Cấu Hình Thiết Bị**

Thư mục setup cho phép hệ thống **tự động đọc và cấu hình** thiết bị mà không cần can thiệp thủ công:

```
Thư mục Setup
  └─→ Script auto_sync_from_setup.py
      ├─→ Đọc file .env của từng thiết bị
      ├─→ Phân loại thiết bị (Robot Arm / IoT Device)
      └─→ Đồng bộ cấu hình vào Workflow_Controll
```

### 2. **Kết Nối Robot Arm với ArmController**

**Ví dụ với FR5:**

Thư mục: `FR5_a0d39156-cf78-4b2a-8d3e-af4ec74c66f2/.env`

```env
ROBOT_IP=192.168.58.2
XMLRPC_PORT=20003
TCP_UPLOAD_PORT=20010
KIOSKID=b5167176-c3a4-4005-89ca-17693ad322a7
```

**Tác dụng:**
- ✅ Script tự động đọc thông tin robot arm
- ✅ Cập nhật file `ArmController/.env_arm_config`
- ✅ ArmController biết cách kết nối đến robot arm
- ✅ Không cần cấu hình thủ công

### 3. **Kết Nối IoT Devices với IotController**

**Ví dụ với Pump, Scale, IceMake:**

Thư mục: `Pump_DEVICE_ID_001/.env`

```env
SERIAL_PORT=COM7
BAUD_RATE=115200
KIOSKID=b5167176-c3a4-4005-89ca-17693ad322a7
```

**Tác dụng:**
- ✅ Script tự động đọc thông tin COM port
- ✅ Gửi API đến IotController: `POST /devices/sync`
- ✅ IotController tự động cấu hình thiết bị
- ✅ Thiết bị sẵn sàng sử dụng ngay

### 4. **Xác Định Kiosk và Thiết Bị**

Thư mục setup chứa:
- **Kiosk ID**: `b5167176-c3a4-4005-89ca-17693ad322a7`
- **Device ID**: `a0d39156-cf78-4b2a-8d3e-af4ec74c66f2`
- **Device Model**: `FR5` (từ tên thư mục)

Giúp hệ thống:
- ✅ Xác định kiosk nào sở hữu thiết bị
- ✅ Mapping thiết bị với kiosk
- ✅ Quản lý thiết bị theo kiosk

---

## 🔄 Quy Trình Kết Nối

### Bước 1: Tạo Kiosk trên Admin

```
Admin Frontend
  └─→ Tạo kiosk mới
      └─→ Backend tạo file setup
          └─→ Download: kiosk_{kioskId}_setup.zip
```

### Bước 2: Đặt Thư Mục Setup

```
Giải nén file setup vào:
D:\2025\Arm-3-11\kiosk_b5167176-c3a4-4005-89ca-17693ad322a7_testv0_kios_caffe_setup\
```

### Bước 3: Chạy Script Đồng Bộ

```bash
cd Workflow_Controll
run_all_servers.bat
```

Script sẽ tự động:
1. ✅ Tìm thư mục setup (tên bắt đầu bằng `kiosk_`)
2. ✅ Đọc file `.env` của từng thiết bị
3. ✅ Phân loại: Robot Arm hoặc IoT Device
4. ✅ Đồng bộ cấu hình:
   - Robot Arm → `ArmController/.env_arm_config`
   - IoT Devices → IotController qua API

### Bước 4: Kết Nối Tự Động

```
ArmController
  └─→ Đọc .env_arm_config
      └─→ Kết nối đến ROBOT_IP:XMLRPC_PORT
          └─→ Robot Arm sẵn sàng

IotController
  └─→ Nhận cấu hình từ API /devices/sync
      └─→ Mở Serial Port (COM7, COM5, ...)
          └─→ IoT Devices sẵn sàng
```

---

## 📁 Cấu Trúc Thư Mục Setup

```
kiosk_b5167176-c3a4-4005-89ca-17693ad322a7_testv0_kios_caffe_setup/
│
├── kiosk/                          # Thư mục cấu hình kiosk (tùy chọn)
│   └── .env                        # ApiKey, Tunnel Token, ...
│
└── {ModelName}_{DeviceId}/         # Thư mục thiết bị
    └── .env                        # Cấu hình thiết bị
        ├── ROBOT_IP (cho Robot Arm)
        ├── SERIAL_PORT (cho IoT Device)
        ├── KIOSKID
        └── ...
```

### Ví dụ Cụ Thể:

```
kiosk_b5167176-c3a4-4005-89ca-17693ad322a7_testv0_kios_caffe_setup/
│
├── kiosk/
│   └── .env
│       ├── ApiKey=xxx
│       ├── TUNNEL_TOKEN=xxx
│       └── KIOSK_ID=b5167176-c3a4-4005-89ca-17693ad322a7
│
└── FR5_a0d39156-cf78-4b2a-8d3e-af4ec74c66f2/
    └── .env
        ├── ROBOT_IP=192.168.58.2
        ├── XMLRPC_PORT=20003
        ├── TCP_UPLOAD_PORT=20010
        └── KIOSKID=b5167176-c3a4-4005-89ca-17693ad322a7
```

---

## 🔗 Vai Trò Trong Kết Nối Hệ Thống

### 1. **Kết Nối Backend → Workflow_Controll**

Thư mục setup **KHÔNG trực tiếp** kết nối Backend với Workflow_Controll, nhưng nó **cấu hình** Workflow_Controll để sẵn sàng nhận request từ Backend:

```
Backend
  └─→ Gọi workflow qua WorkflowHttpClient
      └─→ WorkFlowController (8003)
          ├─→ Cần ArmController (8001) ← Đã được cấu hình từ setup
          └─→ Cần IotController (8002) ← Đã được cấu hình từ setup
```

### 2. **Kết Nối Workflow_Controll → Thiết Bị**

Thư mục setup **trực tiếp** cấu hình kết nối đến thiết bị:

```
Workflow_Controll
  │
  ├─→ ArmController
  │   └─→ .env_arm_config (từ setup)
  │       └─→ ROBOT_IP=192.168.58.2
  │           └─→ Kết nối TCP/IP đến Robot Arm
  │
  └─→ IotController
      └─→ devices.json (từ setup)
          └─→ SERIAL_PORT=COM7
              └─→ Kết nối Serial đến IoT Device
```

### 3. **Kết Nối Kiosk → Backend**

Thư mục setup chứa thông tin kết nối kiosk:

```
Kiosk Device
  └─→ Đọc file kiosk/.env
      ├─→ ApiKey → Xác thực với Backend
      ├─→ TUNNEL_TOKEN → Cloudflare Tunnel
      └─→ KIOSK_ID → Nhận diện kiosk
```

---

## ⚙️ Cơ Chế Hoạt Động

### Script `auto_sync_from_setup.py`

```python
# 1. Tìm thư mục setup
setup_folders = find_setup_folders(base_path)
# → Tìm: kiosk_*.zip hoặc kiosk_*_setup/

# 2. Đọc thông tin thiết bị
iot_devices, arm_devices = get_device_info_from_setup(setup_folder)
# → Đọc file .env trong mỗi thư mục thiết bị

# 3. Đồng bộ Robot Arm
sync_arm_config(arm_devices)
# → Cập nhật ArmController/.env_arm_config

# 4. Đồng bộ IoT Devices
sync_devices_to_iot_controller(iot_devices)
# → Gửi API đến IotController: POST /devices/sync
```

### Khi Nào Script Chạy?

1. **Tự động khi khởi động:**
   ```batch
   run_all_servers.bat
   └─→ python auto_sync_from_setup.py  # Chạy đầu tiên
   └─→ Khởi động các service
   ```

2. **Chạy thủ công:**
   ```bash
   python auto_sync_from_setup.py
   ```

---

## ✅ Lợi Ích

### 1. **Tự Động Hóa**

- ✅ Không cần cấu hình thủ công từng thiết bị
- ✅ Chỉ cần đặt thư mục setup và chạy script
- ✅ Hệ thống tự động nhận diện và cấu hình

### 2. **Đồng Bộ Hóa**

- ✅ Đảm bảo cấu hình thiết bị khớp với database
- ✅ Tự động cập nhật khi có thay đổi
- ✅ Tránh lỗi cấu hình sai

### 3. **Quản Lý Theo Kiosk**

- ✅ Mỗi kiosk có thư mục setup riêng
- ✅ Dễ dàng quản lý nhiều kiosk
- ✅ Cô lập cấu hình giữa các kiosk

### 4. **Khởi Động Nhanh**

- ✅ Chỉ cần chạy `run_all_servers.bat`
- ✅ Tự động đồng bộ và khởi động
- ✅ Sẵn sàng sử dụng ngay

---

## 🔍 Ví Dụ Cụ Thể

### Scenario: Tạo Kiosk Mới với Robot Arm FR5

1. **Admin tạo kiosk:**
   - Kiosk ID: `b5167176-c3a4-4005-89ca-17693ad322a7`
   - Device: FR5 (ID: `a0d39156-cf78-4b2a-8d3e-af4ec74c66f2`)
   - Robot IP: `192.168.58.2`

2. **Backend tạo file setup:**
   ```
   kiosk_b5167176-c3a4-4005-89ca-17693ad322a7_testv0_kios_caffe_setup/
   └── FR5_a0d39156-cf78-4b2a-8d3e-af4ec74c66f2/
       └── .env
           ├── ROBOT_IP=192.168.58.2
           ├── XMLRPC_PORT=20003
           └── KIOSKID=b5167176-c3a4-4005-89ca-17693ad322a7
   ```

3. **Đặt thư mục setup vào project:**
   ```
   D:\2025\Arm-3-11\kiosk_b5167176-c3a4-4005-89ca-17693ad322a7_testv0_kios_caffe_setup\
   ```

4. **Chạy script:**
   ```bash
   run_all_servers.bat
   ```

5. **Kết quả:**
   - ✅ Script đọc file `.env` của FR5
   - ✅ Cập nhật `ArmController/.env_arm_config`:
     ```
     ROBOT_IP=192.168.58.2
     XMLRPC_PORT=20003
     ```
   - ✅ ArmController khởi động và kết nối đến robot arm
   - ✅ Robot arm sẵn sàng nhận lệnh từ workflow

---

## 📝 Tóm Tắt

### Thư mục setup có tác dụng:

1. ✅ **Tự động cấu hình** thiết bị cho Workflow_Controll
2. ✅ **Kết nối Robot Arm** với ArmController (qua TCP/IP)
3. ✅ **Kết nối IoT Devices** với IotController (qua Serial Port)
4. ✅ **Xác định kiosk** và mapping thiết bị
5. ✅ **Đồng bộ hóa** cấu hình từ Backend
6. ✅ **Tự động hóa** quy trình setup

### Không có thư mục setup:

- ❌ Phải cấu hình thủ công từng thiết bị
- ❌ Dễ bị sai cấu hình
- ❌ Khó quản lý nhiều kiosk
- ❌ Mất thời gian setup

### Có thư mục setup:

- ✅ Tự động cấu hình
- ✅ Đồng bộ với database
- ✅ Quản lý dễ dàng
- ✅ Khởi động nhanh

---

**Thư mục setup là "cầu nối" giữa Backend (quản lý kiosk) và Workflow_Controll (điều khiển thiết bị)!** 🌉

