THƯ MỤC INBOX - ARM CONTROLLER
=================================

Thư mục này dùng để nhận các lệnh JSON từ WorkFlowController hoặc từ hệ thống bên ngoài.

Cách sử dụng:
1. Tạo file JSON với lệnh (ví dụ: command.json)
2. Đặt file vào thư mục này
3. ArmController sẽ tự động đọc và xử lý
4. File sẽ bị xóa sau khi đọc
5. Kết quả sẽ được ghi vào thư mục outbox/

Ví dụ lệnh JSON:
{
  "id": "cmd_001",
  "type": "run_lua",
  "file": "MoveToMotor.lua"
}

Hoặc:
{
  "id": "cmd_002",
  "type": "upload_lua",
  "path": "lua_scripts/MyScript.lua"
}

