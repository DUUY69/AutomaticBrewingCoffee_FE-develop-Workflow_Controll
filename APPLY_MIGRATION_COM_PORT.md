# ✅ Apply Migration: Add ComPort To Device

## Migration đã được tạo thành công

File migration: `20251103092848_AddComPortToDevice.cs`

Migration này sẽ thêm field `ComPort` (nvarchar(20), nullable) vào bảng `Devices`.

## Cách Apply Migration

### Option 1: Sử dụng EF Core CLI (Khuyến nghị)

```bash
cd AutomaticBrewingCoffee_BE/AutomaticBrewingCoffee.Main
dotnet ef database update --project Domains --startup-project APIs
```

### Option 2: Chạy SQL trực tiếp (Nếu cần)

```sql
ALTER TABLE Devices
ADD ComPort NVARCHAR(20) NULL;
```

## Kiểm tra Migration

Sau khi apply, kiểm tra bằng cách:

1. **Kiểm tra trong database:**
   ```sql
   SELECT TOP 5 DeviceId, Name, ComPort FROM Devices;
   ```

2. **Test API:**
   - Tạo thiết bị mới với ComPort:
     ```json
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
   
   - Lấy mapping:
     ```bash
     GET /api/devices/iot-mapping
     ```

## Rollback (Nếu cần)

Nếu muốn rollback migration:

```bash
dotnet ef database update <PreviousMigrationName> --project Domains --startup-project APIs
```

Hoặc xóa column thủ công:
```sql
ALTER TABLE Devices DROP COLUMN ComPort;
```

## Lưu ý

- Field `ComPort` là **nullable**, không bắt buộc
- Có thể để trống nếu thiết bị chưa có COM port được cấu hình
- Khi có ComPort, có thể đồng bộ với IotController

