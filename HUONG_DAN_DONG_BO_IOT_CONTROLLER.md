# 🔄 Hướng Dẫn Đồng Bộ Với IotController

## Tổng Quan

Backend đã được cập nhật để hỗ trợ đồng bộ thiết bị với IotController:
- Thêm field `ComPort` vào bảng `Devices`
- Tạo API endpoint để trả về mapping thiết bị
- Hỗ trợ cấu hình COM port khi tạo/cập nhật thiết bị

## Các Thay Đổi

### 1. Database Model
- Thêm field `ComPort` (nullable, nvarchar(20)) vào bảng `Devices`

### 2. DTOs
- `CreateDeviceDto`: Thêm field `ComPort?`
- `UpdateDeviceDto`: Thêm field `ComPort?`
- `DeviceDto`: Thêm field `ComPort?`

### 3. API Endpoints
- `GET /api/devices/iot-mapping`: Lấy danh sách thiết bị với mapping cho IotController

## Tạo Migration

Sau khi thêm field `ComPort`, cần tạo migration:

```bash
# Trong thư mục AutomaticBrewingCoffee.Main
dotnet ef migrations add AddComPortToDevice --project Domains --startup-project APIs
dotnet ef database update --project Domains --startup-project APIs
```

## Cách Sử Dụng

### 1. Tạo/Cập nhật thiết bị với COM Port

**POST /api/devices**
```json
{
  "name": "Pump",
  "serialNumber": "PUMP001",
  "description": "Máy bơm",
  "deviceModelId": "MODEL_001",
  "status": "Stock",
  "comPort": "COM7"
}
```

**PUT /api/devices/{deviceId}**
```json
{
  "name": "Pump",
  "serialNumber": "PUMP001",
  "description": "Máy bơm",
  "deviceModelId": "MODEL_001",
  "status": "Working",
  "comPort": "COM7"
}
```

### 2. Lấy mapping để đồng bộ với IotController

**GET /api/devices/iot-mapping**

**Response:**
```json
{
  "isSuccess": true,
  "message": "Devices mapping retrieved successfully",
  "response": {
    "devices": [
      {
        "device_name": "Pump",
        "device_id": "DEVICE_ID_001",
        "serial_number": "PUMP001",
        "com_port": "COM7",
        "baudrate": "115200",
        "status": "Working"
      },
      {
        "device_name": "Scale",
        "device_id": "DEVICE_ID_002",
        "serial_number": "SCALE001",
        "com_port": "COM5",
        "baudrate": "115200",
        "status": "Stock"
      }
    ]
  }
}
```

### 3. Đồng Bộ Từ Backend → IotController

#### Option A: Script Python (Khuyến nghị)

Tạo script `sync_devices_to_iot.py`:

```python
import requests
import json

BACKEND_URL = "http://localhost:5000/api"
IOT_CONTROLLER_URL = "http://localhost:8002"

# 1. Lấy mapping từ Backend
response = requests.get(f"{BACKEND_URL}/devices/iot-mapping")
data = response.json()

if not data.get('isSuccess'):
    print(f"Error: {data.get('message')}")
    exit(1)

backend_devices = data['response']['devices']

# 2. Chuyển đổi format cho IotController
iot_devices = {}
for device in backend_devices:
    device_name = device['device_name']
    com_port = device['com_port']
    
    # Bỏ qua nếu không có COM port
    if not com_port:
        print(f"Warning: Device {device_name} chưa có COM port, bỏ qua")
        continue
    
    iot_devices[device_name] = {
        'com': com_port,
        'baud': device['baudrate'],
        'device_id': device['device_id']
    }

# 3. Đồng bộ lên IotController
sync_response = requests.post(
    f"{IOT_CONTROLLER_URL}/devices/sync",
    json={'devices': iot_devices}
)

print(f"Sync result: {sync_response.json()}")
```

#### Option B: Tích hợp trong Backend (C#)

Trong `DeviceService.CreateDevice()` hoặc `DeviceService.UpdateDevice()`, sau khi lưu thành công:

```csharp
// Sau khi commit thành công
if (newDevice.ComPort != null)
{
    // Gọi API IotController để đồng bộ
    try
    {
        var httpClient = new HttpClient();
        var iotPayload = new
        {
            name = newDevice.Name,
            com = newDevice.ComPort,
            baud = "115200",
            device_id = newDevice.DeviceId
        };
        
        var iotResponse = await httpClient.PostAsJsonAsync(
            "http://localhost:8002/devices/add",
            iotPayload
        );
        
        // Log kết quả
        LogMessage(LogLevel.Information, "Synced to IotController", iotResponse.StatusCode);
    }
    catch (Exception ex)
    {
        // Log lỗi nhưng không fail việc tạo thiết bị
        LogMessage(LogLevel.Warning, "Failed to sync to IotController", ex.Message);
    }
}
```

## Lưu Ý

1. **COM Port là Optional**: Nếu không có COM port, thiết bị vẫn có thể được tạo, nhưng sẽ không đồng bộ được với IotController
2. **Baudrate mặc định**: Hiện tại sử dụng "115200" làm mặc định. Có thể mở rộng để lưu trong database nếu cần
3. **Tên thiết bị**: IotController sử dụng `device_name` (từ field `Name` của Device) làm key. Đảm bảo tên thiết bị là duy nhất
4. **Automatic Sync**: Có thể tự động đồng bộ sau khi tạo/cập nhật thiết bị, nhưng nên xử lý lỗi một cách graceful

## Migration SQL (Nếu cần chạy thủ công)

```sql
ALTER TABLE Devices
ADD ComPort NVARCHAR(20) NULL;
```

## Test

1. Tạo thiết bị mới với COM port:
```bash
POST /api/devices
{
  "name": "TestDevice",
  "serialNumber": "TEST001",
  "description": "Test",
  "deviceModelId": "...",
  "status": "Stock",
  "comPort": "COM3"
}
```

2. Lấy mapping:
```bash
GET /api/devices/iot-mapping
```

3. Kiểm tra trong IotController:
```bash
GET http://localhost:8002/devices
```

