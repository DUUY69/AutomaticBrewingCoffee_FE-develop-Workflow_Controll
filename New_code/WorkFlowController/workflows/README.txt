THƯ MỤC WORKFLOWS - WORKFLOW TEMPLATES
========================================

Thư mục này dùng để lưu các mẫu quy trình (workflow templates) có thể tái sử dụng.

Cách sử dụng:
1. Tạo file JSON workflow và lưu vào đây (ví dụ: coffee_basic.json)
2. Có thể load workflow qua API: GET /api/workflows/{name}
3. Có thể chạy workflow theo tên qua API: POST /api/run-by-name (nếu đã implement)

Ví dụ cấu trúc workflow:
{
  "id": "coffee_basic",
  "name": "Coffee Basic: get ice, drop ice, arm home",
  "steps": [
    {
      "id": "arm_move_to_ice",
      "system": "arm",
      "timeout": 20,
      "request": {
        "type": "run_lua",
        "file": "MoveToMotor.lua"
      }
    },
    {
      "id": "ice_drop",
      "system": "iot",
      "timeout": 10,
      "request": {
        "command": "send_hex",
        "device": "IceMake",
        "hex": "04 07 AA 02 05 BC FF",
        "flush": true,
        "read_len": 16
      }
    }
  ]
}

LƯU Ý:
- File trong thư mục này là template, không tự động chạy
- Muốn chạy, copy vào inbox/ hoặc gọi API /api/run
- Có thể quản lý qua Web UI: http://localhost:8003/ui

