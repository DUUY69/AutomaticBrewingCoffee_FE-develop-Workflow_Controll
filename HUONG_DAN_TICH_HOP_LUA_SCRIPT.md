# 🤖 Hướng Dẫn Tích Hợp Lua Script Vào DeviceFunction

## Tổng Quan

Hệ thống hỗ trợ gắn Lua script vào **Chức Năng Thiết Bị (DeviceFunction)**. Khi gọi chức năng trong Workflow, Lua script sẽ tự động được thực thi.

## Luồng Hoạt Động

```
DeviceFunction (có LuaScriptFileName)
    ↓
Workflow Step (chọn DeviceFunction)
    ↓
Tự động tạo RequestJson với:
{
  "type": "run_lua",
  "file": "MoveToMotor.lua"
}
    ↓
WorkflowController → ArmController
    ↓
ArmController chạy Lua script
```

## Các Thay Đổi Đã Thực Hiện

### 1. Backend - Database Model

**File:** `AutomaticBrewingCoffee_BE/AutomaticBrewingCoffee.Main/Domains/Models/DeviceFunction.cs`

Thêm field:
```csharp
[StringLength(200)] public string? LuaScriptFileName { get; set; }
```

### 2. Frontend - Interface

**File:** `AutomaticBrewingCoffee_FE-develop/interfaces/device.ts`

```typescript
export interface DeviceFunction {
    // ...
    luaScriptFileName?: string | null;
}
```

### 3. Frontend - UI Component

**File:** `AutomaticBrewingCoffee_FE-develop/components/common/device-function-card.tsx`

Đã thêm input field để nhập tên file Lua script.

### 4. Frontend - Schema Validation

**File:** `AutomaticBrewingCoffee_FE-develop/schema/device.schema.ts`

Đã thêm validation cho `luaScriptFileName`.

## Cách Sử Dụng

### Bước 1: Tạo Mẫu Thiết Bị với Chức Năng có Lua Script

1. Vào **Quản lý → Mẫu Thiết Bị → Tạo Mẫu Thiết Bị**
2. Thêm chức năng (ví dụ: "Di chuyển tới máy khuấy")
3. Trong field **"File Lua Script"**, nhập tên file: `MoveToMotor.lua`
4. Thêm các tham số nếu cần (ví dụ: tốc độ, vị trí...)
5. Lưu Mẫu Thiết Bị

### Bước 2: Tạo Thiết Bị từ Mẫu

1. Tạo thiết bị mới
2. Chọn Mẫu Thiết Bị vừa tạo
3. Nhập Serial Number, COM Port, v.v.
4. Lưu thiết bị

### Bước 3: Sử dụng trong Workflow

Khi tạo Workflow và chọn Step:

**Option A: Tự động (Nếu hệ thống hỗ trợ)**

Khi chọn DeviceFunction có Lua script, hệ thống tự động tạo Step với:
```json
{
  "system": "arm",
  "request": {
    "type": "run_lua",
    "file": "MoveToMotor.lua"
  }
}
```

**Option B: Thủ công (Hiện tại)**

Trong Workflow JSON, tạo Step:
```json
{
  "id": "arm_move_to_mixer",
  "system": "arm",
  "timeout": 20,
  "request": {
    "type": "run_lua",
    "file": "MoveToMotor.lua"
  }
}
```

## Ví Dụ Cụ Thể

### Ví dụ 1: Cánh tay di chuyển tới máy khuấy

**1. Tạo Mẫu Thiết Bị:**
- Tên: "Cánh Tay Robot ARM-001"
- Chức năng 1:
  - Tên: `moveToMixer`
  - Label: "Di chuyển tới máy khuấy"
  - **File Lua Script:** `MoveToMotor.lua`
  - Tham số:
    - `speed` (Integer): Min=50, Max=100, Default=80
    - `position` (String): Default="MixerPosition"

**2. Trong Workflow:**
```json
{
  "steps": [
    {
      "id": "arm_move_to_mixer",
      "system": "arm",
      "timeout": 20,
      "request": {
        "type": "run_lua",
        "file": "MoveToMotor.lua"
      }
    }
  ]
}
```

**3. Lua Script (MoveToMotor.lua):**
```lua
-- Di chuyển cánh tay tới vị trí máy khuấy
PTP(HomeLeft, 100, -1, 0)
PTP(MoveMoto, 100, -1, 0)
PTP(TakeMoto, 100, -1, 0)
```

### Ví dụ 2: Cánh tay lấy đá

**1. Chức năng:**
- Tên: `getIce`
- Label: "Lấy đá"
- **File Lua Script:** `OutMotor.lua`

**2. Workflow Step:**
```json
{
  "id": "arm_get_ice",
  "system": "arm",
  "request": {
    "type": "run_lua",
    "file": "OutMotor.lua"
  }
}
```

## Tạo Migration

Sau khi thêm field `LuaScriptFileName`, cần tạo migration:

```bash
cd AutomaticBrewingCoffee_BE/AutomaticBrewingCoffee.Main
dotnet ef migrations add AddLuaScriptFileNameToDeviceFunction --project Domains --startup-project APIs
dotnet ef database update --project Domains --startup-project APIs
```

**SQL Migration (Nếu chạy thủ công):**
```sql
ALTER TABLE DeviceFunctions
ADD LuaScriptFileName NVARCHAR(200) NULL;
```

## Lưu Ý

1. **File Lua phải tồn tại**: Đảm bảo file Lua script đã được upload vào `lua_scripts/` hoặc sync từ filesystem
2. **Tên file chính xác**: Nhập đúng tên file kèm extension `.lua` (ví dụ: `MoveToMotor.lua`)
3. **Hệ thống**: Chỉ áp dụng cho thiết bị cánh tay robot (system = "arm")
4. **Optional**: Field này là tùy chọn, không bắt buộc phải có Lua script

## Cải Tiến Tương Lai

1. **Dropdown chọn Lua script**: Thay vì nhập text, có thể dropdown danh sách Lua scripts từ database
2. **Tự động tạo Step**: Khi tạo Workflow Step từ DeviceFunction, tự động điền RequestJson với Lua script
3. **Validate file tồn tại**: Kiểm tra file Lua có tồn tại trước khi lưu

## Test

1. Tạo Mẫu Thiết Bị với chức năng có Lua script
2. Kiểm tra field `luaScriptFileName` được lưu trong database
3. Tạo Workflow Step và verify RequestJson chứa `"type": "run_lua"` và `"file": "..."`

