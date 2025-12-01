# 🔄 Hướng Dẫn Tự Động Đồng Bộ Từ File Setup Kiosk

## 📋 Tổng Quan

Hệ thống đã được cấu hình để **tự động đọc và đồng bộ** thiết bị từ thư mục setup kiosk. Khi bạn có thư mục setup (ví dụ: `kiosk_b5167176-c3a4-4005-89ca-17693ad322a7_testv0_kios_caffe_setup`), hệ thống sẽ tự động:

1. ✅ Đọc thông tin thiết bị từ các file `.env` trong thư mục setup
2. ✅ Đồng bộ thiết bị IoT lên **IotController** (port 8002)
3. ✅ Đồng bộ cấu hình robot arm vào **ArmController** (file `.env_arm_config`)
4. ✅ Tự động chạy khi khởi động hệ thống

---

## 📁 Cấu Trúc Thư Mục Setup

Thư mục setup có cấu trúc như sau:

```
kiosk_{kioskId}_{version}_{type}_setup/
├── kiosk/                    # Thư mục chứa cấu hình kiosk (tùy chọn)
│   └── .env                  # Cấu hình kiosk (ApiKey, Tunnel Token, ...)
├── {ModelName}_{DeviceId}/   # Thư mục thiết bị
│   └── .env                  # Cấu hình thiết bị
└── ...
```

### Ví dụ:

```
kiosk_b5167176-c3a4-4005-89ca-17693ad322a7_testv0_kios_caffe_setup/
├── kiosk/
└── FR5_a0d39156-cf78-4b2a-8d3e-af4ec74c66f2/
    └── .env
```

---

## 📝 Định Dạng File .env

### File .env cho Robot Arm (ví dụ: FR5)

```env
# Robot Arm FR5 Configuration
# Device ID: a0d39156-cf78-4b2a-8d3e-af4ec74c66f2
# Kiosk ID: b5167176-c3a4-4005-89ca-17693ad322a7

# Robot connection (TCP/IP)
ROBOT_IP=192.168.58.2
XMLRPC_PORT=20003
TCP_UPLOAD_PORT=20010

# Kiosk identification
KIOSKID=b5167176-c3a4-4005-89ca-17693ad322a7

# Note: Robot arms use TCP/IP, not serial port
SERIAL_PORT=
BAUD_RATE=115200
```

### File .env cho Thiết Bị IoT (ví dụ: Pump, Scale, IceMake)

```env
# IoT Device Configuration
# Device ID: DEVICE_ID_001
# Kiosk ID: b5167176-c3a4-4005-89ca-17693ad322a7

# Serial connection
SERIAL_PORT=COM7
BAUD_RATE=115200

# Kiosk identification
KIOSKID=b5167176-c3a4-4005-89ca-17693ad322a7
```

---

## 🚀 Cách Sử Dụng

### Cách 1: Tự Động Khi Khởi Động (Khuyến nghị)

1. **Đặt thư mục setup** vào thư mục gốc của project:
   ```
   D:\2025\Arm-3-11\kiosk_{kioskId}_setup\
   ```

2. **Chạy script khởi động**:
   ```bash
   cd D:\2025\Arm-3-11\Workflow_Controll
   run_all_servers.bat
   ```

   Script sẽ tự động:
   - ✅ Chạy `auto_sync_from_setup.py` để đồng bộ thiết bị
   - ✅ Khởi động ArmController
   - ✅ Khởi động IotController
   - ✅ Khởi động WorkFlowController

### Cách 2: Chạy Thủ Công

Nếu muốn chạy riêng script đồng bộ:

```bash
cd D:\2025\Arm-3-11\Workflow_Controll\New_code
python auto_sync_from_setup.py
```

---

## 🔧 Cấu Hình

### Biến Môi Trường (Tùy chọn)

Bạn có thể cấu hình các biến môi trường sau:

```bash
# URL Backend API
BACKEND_URL=http://localhost:7554/api

# URL IotController
IOT_CONTROLLER_URL=http://localhost:8002

# Đường dẫn đến ArmController (nếu khác mặc định)
ARM_CONTROLLER_PATH=D:\2025\Arm-3-11\Workflow_Controll\New_code\ArmController

# Đường dẫn đến thư mục setup (nếu khác mặc định)
SETUP_FOLDER=D:\2025\Arm-3-11
```

Nếu không cấu hình, script sẽ tự động tìm trong thư mục gốc của project.

---

## 📊 Quy Trình Đồng Bộ

### 1. Đọc Thông Tin Thiết Bị

Script sẽ:
- ✅ Tìm tất cả thư mục có tên bắt đầu bằng `kiosk_`
- ✅ Đọc file `.env` trong mỗi thư mục thiết bị
- ✅ Phân loại thiết bị:
  - **Robot Arm**: Có `ROBOT_IP` → Đồng bộ vào ArmController
  - **IoT Device**: Có `SERIAL_PORT` → Đồng bộ vào IotController

### 2. Đồng Bộ IoT Devices

- ✅ Gửi danh sách thiết bị lên IotController qua API `/devices/sync`
- ✅ IotController sẽ cập nhật cấu hình thiết bị

### 3. Đồng Bộ Robot Arm

- ✅ Cập nhật file `.env_arm_config` trong ArmController
- ✅ Ghi đè các thông số: `ROBOT_IP`, `XMLRPC_PORT`, `TCP_UPLOAD_PORT`
- ⚠️ **Lưu ý**: Cần khởi động lại ArmController để áp dụng cấu hình mới

---

## ⚠️ Lưu Ý Quan Trọng

### 1. Robot Arm

- ✅ Robot arm sử dụng kết nối **TCP/IP**, không phải COM port
- ✅ Sau khi đồng bộ, cần **khởi động lại ArmController** để áp dụng cấu hình mới
- ✅ Script sẽ lấy cấu hình từ robot arm **đầu tiên** tìm thấy (thường chỉ có 1 robot arm)

### 2. IoT Devices

- ✅ Thiết bị IoT phải có `SERIAL_PORT` được cấu hình (ví dụ: `COM7`)
- ✅ Nếu `SERIAL_PORT` trống hoặc là `"COM"` (placeholder), thiết bị sẽ bị bỏ qua
- ✅ IotController phải đang chạy (port 8002) để đồng bộ thành công

### 3. Thư Mục Setup

- ✅ Thư mục setup phải đặt trong thư mục gốc của project
- ✅ Tên thư mục phải bắt đầu bằng `kiosk_`
- ✅ Mỗi thiết bị phải có thư mục riêng với format: `{ModelName}_{DeviceId}`

---

## 🐛 Troubleshooting

### ❌ Lỗi: "Không tìm thấy thư mục setup nào"

**Nguyên nhân:**
- Thư mục setup không đặt đúng vị trí
- Tên thư mục không bắt đầu bằng `kiosk_`

**Giải pháp:**
1. Kiểm tra thư mục setup có trong `D:\2025\Arm-3-11\` không
2. Đảm bảo tên thư mục bắt đầu bằng `kiosk_`

### ❌ Lỗi: "Không tìm thấy file .env trong {device_name}"

**Nguyên nhân:**
- Thiết bị không có file `.env`

**Giải pháp:**
1. Tạo file `.env` trong thư mục thiết bị
2. Điền đầy đủ thông tin cấu hình

### ❌ Lỗi: "Thiết bị {device_name} chưa có COM port được cấu hình"

**Nguyên nhân:**
- Thiết bị IoT không có `SERIAL_PORT` hoặc `SERIAL_PORT` trống

**Giải pháp:**
1. Cập nhật `SERIAL_PORT` trong file `.env` của thiết bị
2. Đảm bảo giá trị không trống và không phải `"COM"` (placeholder)

### ❌ Lỗi: "Không thể kết nối đến IotController"

**Nguyên nhân:**
- IotController chưa được khởi động

**Giải pháp:**
1. Khởi động IotController trước:
   ```bash
   cd D:\2025\Arm-3-11\Workflow_Controll\New_code\IotController
   python iot_service.py
   ```
2. Hoặc chạy `run_all_servers.bat` để khởi động tất cả service

### ❌ Lỗi: "Không tìm thấy thư mục ArmController"

**Nguyên nhân:**
- Đường dẫn ArmController không đúng

**Giải pháp:**
1. Kiểm tra đường dẫn ArmController
2. Hoặc cấu hình biến môi trường `ARM_CONTROLLER_PATH`

---

## 📝 Ví Dụ Sử Dụng

### Ví dụ 1: Setup với Robot Arm FR5

1. Tạo thư mục setup:
   ```
   kiosk_b5167176-c3a4-4005-89ca-17693ad322a7_testv0_kios_caffe_setup/
   └── FR5_a0d39156-cf78-4b2a-8d3e-af4ec74c66f2/
       └── .env
   ```

2. File `.env`:
   ```env
   ROBOT_IP=192.168.58.2
   XMLRPC_PORT=20003
   TCP_UPLOAD_PORT=20010
   KIOSKID=b5167176-c3a4-4005-89ca-17693ad322a7
   ```

3. Chạy script:
   ```bash
   python auto_sync_from_setup.py
   ```

4. Kết quả:
   - ✅ Cập nhật file `ArmController/.env_arm_config`
   - ⚠️ Cần khởi động lại ArmController

### Ví dụ 2: Setup với IoT Devices

1. Tạo thư mục setup:
   ```
   kiosk_b5167176-c3a4-4005-89ca-17693ad322a7_testv0_kios_caffe_setup/
   ├── Pump_DEVICE_ID_001/
   │   └── .env
   ├── Scale_DEVICE_ID_002/
   │   └── .env
   └── IceMake_DEVICE_ID_003/
       └── .env
   ```

2. File `.env` cho Pump:
   ```env
   SERIAL_PORT=COM7
   BAUD_RATE=115200
   KIOSKID=b5167176-c3a4-4005-89ca-17693ad322a7
   ```

3. Chạy script:
   ```bash
   python auto_sync_from_setup.py
   ```

4. Kết quả:
   - ✅ Đồng bộ lên IotController qua API `/devices/sync`
   - ✅ IotController cập nhật cấu hình thiết bị

---

## ✅ Checklist

Sau khi setup, kiểm tra:

- [ ] ✅ Thư mục setup đã đặt đúng vị trí
- [ ] ✅ File `.env` đã được tạo cho mỗi thiết bị
- [ ] ✅ Thông tin cấu hình đã đầy đủ (ROBOT_IP hoặc SERIAL_PORT)
- [ ] ✅ Script `auto_sync_from_setup.py` chạy thành công
- [ ] ✅ IotController đã nhận thiết bị (kiểm tra API `/devices`)
- [ ] ✅ ArmController đã cập nhật cấu hình (kiểm tra file `.env_arm_config`)
- [ ] ✅ Đã khởi động lại ArmController sau khi đồng bộ (nếu có robot arm)

---

## 📞 Hỗ Trợ

Nếu gặp vấn đề, kiểm tra:

1. ✅ Log của script `auto_sync_from_setup.py`
2. ✅ Log của IotController (port 8002)
3. ✅ Log của ArmController (port 8001)
4. ✅ File cấu hình `.env_arm_config` và `devices.json`

---

**Chúc bạn thành công! 🎉**

