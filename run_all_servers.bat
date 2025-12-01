@echo off
echo ========================================
echo Tu dong dong bo thiet bi tu file setup
echo ========================================
cd /d D:\2025\Arm-3-11\Workflow_Controll\New_code
python auto_sync_from_setup.py
timeout /t 3

echo.
echo ========================================
echo Khoi dong cac service
echo ========================================

REM Khoi dong ArmController tren port 8001
start "ArmController" cmd /k "cd /d D:\2025\Arm-3-11\Workflow_Controll\New_code\ArmController && python arm_controller.py"
timeout /t 2

REM Khoi dong IotController mới (duy nhất, gộp hết vào iot_service.py)
start "IotController" cmd /k "cd /d D:\2025\Arm-3-11\Workflow_Controll\New_code\IotController && python iot_service.py"
timeout /t 2

REM Khoi dong WorkFlowController
start "WorkFlowController" cmd /k "cd /d D:\2025\Arm-3-11\Workflow_Controll\New_code\WorkFlowController && python workflow_service.py"

echo.
echo === Tat cua so nay la xong ===
pause
