"""
Script tự động đồng bộ thiết bị từ file setup kiosk
Chỉ cần đặt thư mục setup vào đúng vị trí và chạy script này
Tự động đồng bộ cả IotController và ArmController
"""

import os
import json
import requests
import shutil
from pathlib import Path
from typing import Dict, Optional, Tuple

# Cấu hình
BACKEND_URL = os.getenv("BACKEND_URL", "http://localhost:7554/api")
IOT_CONTROLLER_URL = os.getenv("IOT_CONTROLLER_URL", "http://localhost:8002")
ARM_CONTROLLER_PATH = os.getenv("ARM_CONTROLLER_PATH", None)  # Đường dẫn đến ArmController
SETUP_FOLDER = os.getenv("SETUP_FOLDER", None)  # Nếu None, sẽ tìm trong thư mục hiện tại


def load_env_file(env_path: Path) -> Dict[str, str]:
    """Đọc file .env và trả về dictionary"""
    env_vars = {}
    if not env_path.exists():
        return env_vars
    
    with open(env_path, 'r', encoding='utf-8') as f:
        for line in f:
            line = line.strip()
            if not line or line.startswith('#'):
                continue
            if '=' in line:
                key, value = line.split('=', 1)
                env_vars[key.strip()] = value.strip()
    return env_vars


def find_setup_folders(base_path: Path) -> list[Path]:
    """Tìm tất cả thư mục setup trong base_path"""
    setup_folders = []
    if not base_path.exists():
        return setup_folders
    
    # Tìm thư mục có tên bắt đầu bằng "kiosk_"
    for item in base_path.iterdir():
        if item.is_dir() and item.name.startswith("kiosk_"):
            setup_folders.append(item)
    
    return setup_folders


def get_device_info_from_setup(setup_folder: Path) -> Tuple[Dict[str, Dict], Dict[str, Dict]]:
    """
    Đọc thông tin thiết bị từ thư mục setup
    Trả về: 
    - iot_devices: { "device_name": { "com": "COM7", "baud": "115200", "device_id": "..." } }
    - arm_devices: { "device_name": { "robot_ip": "...", "xmlrpc_port": "...", "device_id": "..." } }
    """
    iot_devices = {}
    arm_devices = {}
    
    # Bỏ qua thư mục kiosk/
    for item in setup_folder.iterdir():
        if not item.is_dir() or item.name == "kiosk":
            continue
        
        # Thư mục thiết bị có format: {ModelName}_{DeviceId}
        # Ví dụ: FR5_a0d39156-cf78-4b2a-8d3e-af4ec74c66f2
        env_file = item / ".env"
        if not env_file.exists():
            print(f"[WARN] Khong tim thay file .env trong {item.name}")
            continue
        
        env_vars = load_env_file(env_file)
        
        # Lấy tên thiết bị từ tên thư mục (phần trước dấu _)
        # Ví dụ: FR5_a0d39156... -> device_name = "FR5"
        device_name = item.name.split("_")[0] if "_" in item.name else item.name
        
        # Lấy device_id từ tên thư mục (phần sau dấu _ đầu tiên)
        device_id = ""
        if "_" in item.name:
            parts = item.name.split("_", 1)
            if len(parts) > 1:
                device_id = parts[1]
        
        # Kiểm tra xem là robot arm (có ROBOT_IP) hay IoT device (có SERIAL_PORT)
        robot_ip = env_vars.get("ROBOT_IP", "").strip()
        serial_port = env_vars.get("SERIAL_PORT", "").strip()
        
        if robot_ip:
            # Đây là robot arm
            xmlrpc_port = env_vars.get("XMLRPC_PORT", "20003").strip()
            tcp_upload_port = env_vars.get("TCP_UPLOAD_PORT", "20010").strip()
            
            arm_devices[device_name] = {
                "robot_ip": robot_ip,
                "xmlrpc_port": xmlrpc_port,
                "tcp_upload_port": tcp_upload_port,
                "device_id": device_id
            }
            print(f"[OK] Tim thay Robot Arm: {device_name} -> {robot_ip}:{xmlrpc_port} (ID: {device_id})")
        
        elif serial_port and serial_port != "COM":
            # Đây là IoT device
            baud_rate = env_vars.get("BAUD_RATE", "115200").strip()
            kiosk_id = env_vars.get("KIOSKID", "").strip()
            
            iot_devices[device_name] = {
                "com": serial_port,
                "baud": baud_rate,
                "device_id": device_id or kiosk_id
            }
            print(f"[OK] Tim thay IoT Device: {device_name} -> {serial_port} @ {baud_rate} (ID: {device_id or kiosk_id})")
        else:
            print(f"[WARN] Thiet bi {item.name} chua co cau hinh day du (ROBOT_IP hoac SERIAL_PORT)")
    
    return iot_devices, arm_devices


def sync_devices_to_iot_controller(devices: Dict[str, Dict]) -> bool:
    """Đồng bộ thiết bị lên IotController"""
    if not devices:
        print("[WARN] Khong co thiet bi nao de dong bo")
        return False
    
    try:
        print(f"\n[DONG BO] Dang dong bo {len(devices)} thiet bi len IotController...")
        response = requests.post(
            f"{IOT_CONTROLLER_URL}/devices/sync",
            json={"devices": devices},
            timeout=10
        )
        
        if response.status_code == 200:
            result = response.json()
            if result.get("ok"):
                print(f"[OK] Dong bo thanh cong: {result.get('count')} thiet bi")
                return True
            else:
                print(f"[ERROR] Loi dong bo: {result.get('message')}")
                return False
        else:
            print(f"[ERROR] Loi HTTP {response.status_code}: {response.text}")
            return False
    except requests.exceptions.ConnectionError:
        print(f"[ERROR] Khong the ket noi den IotController tai {IOT_CONTROLLER_URL}")
        print("   Dam bao IotController dang chay (port 8002)")
        return False
    except Exception as e:
        print(f"[ERROR] Loi khi dong bo: {e}")
        return False


def sync_arm_config(arm_devices: Dict[str, Dict], arm_controller_path: Optional[Path] = None) -> bool:
    """Đồng bộ cấu hình robot arm vào ArmController"""
    if not arm_devices:
        return True  # Không có robot arm nào, không cần đồng bộ
    
    try:
        # Xác định đường dẫn ArmController
        if arm_controller_path:
            arm_path = Path(arm_controller_path)
        else:
            # Tự động tìm trong thư mục New_code
            script_dir = Path(__file__).parent
            arm_path = script_dir / "ArmController"
        
        if not arm_path.exists():
            print(f"[WARN] Khong tim thay thu muc ArmController tai: {arm_path}")
            return False
        
        config_file = arm_path / ".env_arm_config"
        
        # Lấy robot arm đầu tiên (thường chỉ có 1 robot arm)
        device_name = list(arm_devices.keys())[0]
        device_info = arm_devices[device_name]
        
        print(f"\n[DONG BO] Dang cap nhat cau hinh ArmController tu thiet bi {device_name}...")
        print(f"   Robot IP: {device_info['robot_ip']}")
        print(f"   XMLRPC Port: {device_info['xmlrpc_port']}")
        print(f"   TCP Upload Port: {device_info['tcp_upload_port']}")
        
        # Đọc file config hiện tại (nếu có)
        existing_config = load_env_file(config_file)
        
        # Cập nhật cấu hình
        config_lines = [
            f"ROBOT_IP={device_info['robot_ip']}",
            f"INPUT_DIR=./inbox",
            f"OUTPUT_DIR=./outbox",
            f"XMLRPC_PORT={device_info['xmlrpc_port']}",
            f"TCP_UPLOAD_PORT={device_info['tcp_upload_port']}"
        ]
        
        # Ghi file config
        with open(config_file, 'w', encoding='utf-8') as f:
            f.write('\n'.join(config_lines) + '\n')
        
        print(f"[OK] Da cap nhat file cau hinh: {config_file}")
        print("   [NOTE] Can khoi dong lai ArmController de ap dung cau hinh moi")
        return True
        
    except Exception as e:
        print(f"[ERROR] Loi khi dong bo ArmController: {e}")
        return False


def get_device_info_from_backend(device_id: str) -> Optional[Dict]:
    """Lấy thông tin thiết bị từ Backend để lấy tên chính xác"""
    try:
        response = requests.get(
            f"{BACKEND_URL}/devices/{device_id}",
            timeout=5
        )
        if response.status_code == 200:
            data = response.json()
            if data.get("isSuccess") and data.get("response"):
                device = data["response"]
                return {
                    "name": device.get("name"),
                    "com_port": device.get("comPort"),
                    "device_model": device.get("deviceModel", {}).get("modelName")
                }
    except Exception:
        pass
    return None


def main():
    """Hàm chính"""
    import sys
    # Fix encoding cho Windows console
    if sys.platform == 'win32':
        import io
        sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
    
    print("=" * 60)
    print("Tu dong dong bo thiet bi tu file setup kiosk")
    print("=" * 60)
    
    # Xác định thư mục setup
    if SETUP_FOLDER:
        base_path = Path(SETUP_FOLDER)
    else:
        # Tìm trong thư mục hiện tại
        base_path = Path(__file__).parent.parent.parent
    
    print(f"\n📁 Đang tìm thư mục setup trong: {base_path.absolute()}")
    
    # Tìm thư mục setup
    setup_folders = find_setup_folders(base_path)
    
    if not setup_folders:
        print(f"[ERROR] Khong tim thay thu muc setup nao (ten bat dau bang 'kiosk_')")
        print(f"   Dat thu muc setup vao: {base_path.absolute()}")
        return
    
    print(f"[OK] Tim thay {len(setup_folders)} thu muc setup:")
    for folder in setup_folders:
        print(f"   - {folder.name}")
    
    # Đọc thông tin thiết bị từ tất cả thư mục setup
    all_iot_devices = {}
    all_arm_devices = {}
    
    for setup_folder in setup_folders:
        print(f"\n📂 Đang đọc thông tin từ: {setup_folder.name}")
        iot_devices, arm_devices = get_device_info_from_setup(setup_folder)
        all_iot_devices.update(iot_devices)
        all_arm_devices.update(arm_devices)
    
    if not all_iot_devices and not all_arm_devices:
        print("\n[WARN] Khong tim thay thiet bi nao duoc cau hinh")
        print("   Vui long kiem tra file .env trong cac thu muc thiet bi")
        return
    
    success_count = 0
    
    # Đồng bộ IoT devices lên IotController
    if all_iot_devices:
        print(f"\n[TONG HOP] Tong cong: {len(all_iot_devices)} thiet bi IoT can dong bo")
        if sync_devices_to_iot_controller(all_iot_devices):
            success_count += 1
    else:
        print("\n[TONG HOP] Khong co thiet bi IoT nao can dong bo")
    
    # Đồng bộ Robot Arm vào ArmController
    if all_arm_devices:
        print(f"\n[TONG HOP] Tong cong: {len(all_arm_devices)} robot arm can dong bo")
        arm_path = Path(ARM_CONTROLLER_PATH) if ARM_CONTROLLER_PATH else None
        if sync_arm_config(all_arm_devices, arm_path):
            success_count += 1
    else:
        print("\n[TONG HOP] Khong co robot arm nao can dong bo")
    
    # Tổng kết
    print("\n" + "=" * 60)
    if success_count > 0:
        print("[OK] Hoan thanh! Thiet bi da duoc dong bo")
        if all_arm_devices:
            print("   [NOTE] Can khoi dong lai ArmController de ap dung cau hinh moi")
    else:
        print("[ERROR] Co loi xay ra khi dong bo")
    print("=" * 60)


if __name__ == "__main__":
    main()

