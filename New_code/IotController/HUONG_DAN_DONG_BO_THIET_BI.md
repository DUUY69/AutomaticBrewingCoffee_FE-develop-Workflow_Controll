# 🔄 Hướng Dẫn Đồng Bộ Thiết Bị

## Tổng Quan

IotController hỗ trợ 2 cách lưu trữ thiết bị:
1. **File JSON** (`devices.json`) - **Ưu tiên**, hỗ trợ DeviceId
2. **File .env** (`.env_iot_config`) - Fallback, hỗ trợ DeviceId (field thứ 3)

## Cấu Trúc Dữ Liệu

### Format JSON (devices.json)
```json
{
  "Pump": {
    "com": "COM7",
    "baud": "115200",
    "device_id": "DEVICE_ID_001"
  },
  "Scale": {
    "com": "COM5",
    "baud": "9600",
    "device_id": "DEVICE_ID_002"
  }
}
```

### Format .env (nếu không có devices.json)
```
# NAME=COM,BAUD,DEVICE_ID (DeviceId là optional)
Pump=COM7,115200,DEVICE_ID_001
Scale=COM5,9600,DEVICE_ID_002
```

## Các API Đồng Bộ Thiết Bị

### 1. Lấy danh sách thiết bị
```bash
GET http://localhost:8002/devices
```

**Response:**
```json
{
  "ok": true,
  "devices": {
    "Pump": {
      "com": "COM7",
      "baud": "115200",
      "device_id": "DEVICE_ID_001"
    }
  }
}
```

### 2. Đồng bộ nhiều thiết bị từ Backend
```bash
POST http://localhost:8002/devices/sync
Content-Type: application/json

{
  "devices": {
    "Pump": {
      "com": "COM7",
      "baud": "115200",
      "device_id": "DEVICE_ID_001"
    },
    "Scale": {
      "com": "COM5",
      "baud": "9600",
      "device_id": "DEVICE_ID_002"
    }
  }
}
```

**Response:**
```json
{
  "ok": true,
  "message": "Devices synced successfully",
  "count": 2
}
```

### 3. Thêm/Cập nhật một thiết bị
```bash
POST http://localhost:8002/devices/add
Content-Type: application/json

{
  "name": "Pump",
  "com": "COM7",
  "baud": "115200",
  "device_id": "DEVICE_ID_001"
}
```

**Response:**
```json
{
  "ok": true,
  "message": "Device Pump added/updated",
  "device": {
    "com": "COM7",
    "baud": "115200",
    "device_id": "DEVICE_ID_001"
  }
}
```

## Cách Đồng Bộ Từ Backend

### Option 1: Backend gọi API trực tiếp

Trong Backend (C#), khi tạo/cập nhật thiết bị, gọi API IotController:

```csharp
// Sau khi tạo/cập nhật Device trong database
public async Task SyncDeviceToIotController(Device device, string comPort)
{
    var httpClient = new HttpClient();
    var iotControllerUrl = "http://localhost:8002/devices/add";
    
    var payload = new
    {
        name = device.Name, // hoặc tên thiết bị từ DeviceModel
        com = comPort,
        baud = "115200", // hoặc lấy từ config
        device_id = device.DeviceId
    };
    
    var response = await httpClient.PostAsJsonAsync(iotControllerUrl, payload);
    // Xử lý response...
}
```

### Option 2: Tạo endpoint trong Backend để WorkflowController gọi

Trong Backend, thêm một endpoint để trả về mapping thiết bị:

```csharp
[HttpGet("devices/iot-mapping")]
public async Task<ActionResult> GetDevicesIotMapping()
{
    var devices = await _deviceService.GetAllDevices();
    var mapping = devices.Select(d => new
    {
        name = d.Name,
        device_id = d.DeviceId,
        serial_number = d.SerialNumber,
        // COM port có thể lưu trong bảng riêng hoặc config
    });
    return Ok(mapping);
}
```

Sau đó WorkflowController có thể gọi để đồng bộ:

```python
import requests

# Lấy danh sách từ Backend
response = requests.get("http://backend-api/devices/iot-mapping")
devices_data = response.json()

# Chuyển đổi format và đồng bộ
iot_devices = {}
for device in devices_data:
    iot_devices[device['name']] = {
        'com': get_com_port(device['device_id']),  # Lấy từ config/local
        'baud': '115200',
        'device_id': device['device_id']
    }

# Đồng bộ lên IotController
requests.post("http://localhost:8002/devices/sync", json={'devices': iot_devices})
```

## Lưu Ý

1. **Ưu tiên**: Nếu có `devices.json`, IotController sẽ đọc từ file này, không đọc `.env_iot_config`
2. **DeviceId**: Là optional, nhưng nên thêm để đồng bộ với Backend
3. **COM Port**: Vẫn cần cấu hình thủ công hoặc lưu trong database
4. **Reload**: Sau khi sync, thiết bị được cập nhật ngay trong bộ nhớ, không cần restart service

## Ví Dụ Đầy Đủ

### Từ Backend → IotController

```python
# Script đồng bộ (có thể chạy định kỳ hoặc sau khi thay đổi thiết bị)
import requests

BACKEND_URL = "http://your-backend-api"
IOT_CONTROLLER_URL = "http://localhost:8002"

# 1. Lấy thiết bị từ Backend
devices_response = requests.get(f"{BACKEND_URL}/devices")
backend_devices = devices_response.json()

# 2. Lấy mapping COM port (có thể từ config hoặc database)
com_port_mapping = {
    "DEVICE_ID_001": "COM7",
    "DEVICE_ID_002": "COM5",
    "DEVICE_ID_003": "COM19"
}

# 3. Chuyển đổi format
iot_devices = {}
for device in backend_devices['data']:
    device_name = device.get('name') or device.get('serialNumber')
    device_id = device['deviceId']
    
    iot_devices[device_name] = {
        'com': com_port_mapping.get(device_id, 'COM1'),
        'baud': '115200',  # Có thể lấy từ DeviceModel
        'device_id': device_id
    }

# 4. Đồng bộ lên IotController
sync_response = requests.post(
    f"{IOT_CONTROLLER_URL}/devices/sync",
    json={'devices': iot_devices}
)
print(sync_response.json())
```

