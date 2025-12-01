# 🔧 Hướng Dẫn Fix SQL Server Connection Error

## ❌ Lỗi Hiện Tại

```
Microsoft.Data.SqlClient.SqlException: 'A network-related or instance-specific error occurred while establishing a connection to SQL Server. The server was not found or was not accessible. Verify that the instance name is correct and that SQL Server is configured to allow remote connections. (provider: SQL Network Interfaces, error: 26 - Error Locating Server/Instance Specified)'
```

## 🔍 Nguyên Nhân

Connection string hiện tại:
```
Data Source=KOROKORO\PRJ301SPRING2025;Initial Catalog=AutoBrewing_BE_v1;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True;
```

**Vấn đề có thể là:**
1. ❌ SQL Server instance `KOROKORO\PRJ301SPRING2025` không tồn tại hoặc không chạy
2. ❌ Tên server không đúng
3. ❌ SQL Server chưa được cài đặt hoặc chưa start
4. ❌ Windows Authentication không đúng

---

## ✅ Cách Fix

### Option 1: Sửa Connection String (Nếu Biết Server Name Đúng)

1. **Kiểm tra SQL Server instance name**:
   ```powershell
   # Chạy trong PowerShell
   Get-Service -Name "*SQL*"
   # Hoặc
   sqlcmd -L
   ```

2. **Tìm SQL Server name**:
   - Mở **SQL Server Management Studio (SSMS)**
   - Xem server name khi connect
   - Hoặc chạy: `SELECT @@SERVERNAME` trong SQL Server

3. **Sửa `appsettings.json`**:
   ```json
   {
     "ConnectionStrings": {
       "Db": "Data Source=YOUR_SERVER_NAME;Initial Catalog=AutoBrewing_BE_v1;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True;"
     }
   }
   ```

### Option 2: Dùng LocalDB (Nếu Chưa Có SQL Server)

1. **Cài LocalDB** (nếu chưa có):
   - Download SQL Server Express hoặc SQL Server LocalDB
   - Hoặc cài từ Visual Studio Installer

2. **Sửa `appsettings.json`**:
   ```json
   {
     "ConnectionStrings": {
       "Db": "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=AutoBrewing_BE_v1;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True;"
     }
   }
   ```

### Option 3: Dùng SQL Server Express (Default Instance)

1. **Nếu có SQL Server Express đang chạy**:
   ```json
   {
     "ConnectionStrings": {
       "Db": "Data Source=localhost;Initial Catalog=AutoBrewing_BE_v1;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True;"
     }
   }
   ```

   Hoặc:
   ```json
   {
     "ConnectionStrings": {
       "Db": "Data Source=.\\SQLEXPRESS;Initial Catalog=AutoBrewing_BE_v1;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True;"
     }
   }
   ```

### Option 4: Dùng SQL Server Authentication (Thay Windows Auth)

Nếu SQL Server có username/password:

```json
{
  "ConnectionStrings": {
    "Db": "Data Source=YOUR_SERVER_NAME;Initial Catalog=AutoBrewing_BE_v1;User ID=your_username;Password=your_password;TrustServerCertificate=True;MultipleActiveResultSets=True;"
  }
}
```

### Option 5: Dùng Docker SQL Server (Recommended cho Local)

1. **Tạo `docker-compose.yml`** (nếu chưa có):
   ```yaml
   services:
     sqlserver:
       image: mcr.microsoft.com/mssql/server:2022-latest
       container_name: sqlserver_db
       environment:
         - ACCEPT_EULA=Y
         - SA_PASSWORD=YourStrong@Passw0rd
         - MSSQL_PID=Express
       ports:
         - "1433:1433"
       volumes:
         - sqlserver_data:/var/opt/mssql
   
   volumes:
     sqlserver_data:
   ```

2. **Chạy Docker**:
   ```powershell
   docker-compose up -d sqlserver
   ```

3. **Sửa `appsettings.json`**:
   ```json
   {
     "ConnectionStrings": {
       "Db": "Data Source=localhost,1433;Initial Catalog=AutoBrewing_BE_v1;User ID=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True;MultipleActiveResultSets=True;"
     }
   }
   ```

---

## 🔍 Cách Kiểm Tra SQL Server

### 1. **Kiểm Tra SQL Server Có Chạy Không**:

```powershell
# PowerShell
Get-Service -Name "*SQL*" | Select-Object Name, Status
```

Hoặc:
```cmd
# CMD
sc query MSSQLSERVER
```

### 2. **Kiểm Tra SQL Server Instance Name**:

```powershell
# PowerShell
Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL'
```

Hoặc mở **SQL Server Configuration Manager**:
- Start → SQL Server Configuration Manager
- Xem **SQL Server Services** để biết instance names

### 3. **Test Connection String**:

```powershell
# PowerShell
$connectionString = "Data Source=YOUR_SERVER_NAME;Initial Catalog=master;Integrated Security=True;TrustServerCertificate=True;"
sqlcmd -S YOUR_SERVER_NAME -E -Q "SELECT @@VERSION"
```

---

## 📝 Recommended: Tạo appsettings.Development.json

Tạo file `appsettings.Development.json` cho local development:

```json
{
  "ConnectionStrings": {
    "Db": "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=AutoBrewing_BE_v1;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True;"
  }
}
```

Hoặc nếu dùng Docker:
```json
{
  "ConnectionStrings": {
    "Db": "Data Source=localhost,1433;Initial Catalog=AutoBrewing_BE_v1;User ID=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True;MultipleActiveResultSets=True;"
  }
}
```

---

## 🚀 Sau Khi Sửa Connection String

1. **Restart ứng dụng**
2. **Kiểm tra migrations**:
   ```powershell
   cd AutomaticBrewingCoffee_BE\AutomaticBrewingCoffee.Main
   dotnet ef database update --project Domains --startup-project APIs
   ```

3. **Nếu database chưa tồn tại**, migrations sẽ tự động tạo

---

## ⚠️ Lưu Ý

1. **TrustServerCertificate=True**: Chỉ dùng cho development, không dùng cho production
2. **Integrated Security=True**: Dùng Windows Authentication
3. **MultipleActiveResultSets=True**: Cho phép multiple result sets

---

## 🎯 Quick Fix (LocalDB)

Nếu muốn quick fix cho local:

1. **Sửa `appsettings.json`**:
   ```json
   "ConnectionStrings": {
     "Db": "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=AutoBrewing_BE_v1;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True;"
   }
   ```

2. **Restart app** - migrations sẽ tự động tạo database

---

*File này hướng dẫn fix lỗi SQL Server connection. Chọn option phù hợp với môi trường của bạn.*

