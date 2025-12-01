#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Test script để kiểm tra workflow JSON có đúng format không"""

import json
import os
import sys

def test_workflow_file(filepath: str) -> bool:
    """Test một workflow file"""
    try:
        with open(filepath, 'r', encoding='utf-8') as f:
            data = json.load(f)
        
        print(f"✓ JSON hợp lệ: {os.path.basename(filepath)}")
        print(f"  ID: {data.get('id', 'MISSING')}")
        print(f"  Name: {data.get('name', 'MISSING')}")
        
        steps = data.get('steps', [])
        print(f"  Steps: {len(steps)}")
        
        for i, step in enumerate(steps, 1):
            step_id = step.get('id', 'MISSING')
            system = step.get('system', 'MISSING')
            timeout = step.get('timeout', 'MISSING')
            request = step.get('request', {})
            
            print(f"    Step {i}:")
            print(f"      ID: {step_id}")
            print(f"      System: {system}")
            print(f"      Timeout: {timeout}s")
            print(f"      Request: {json.dumps(request, ensure_ascii=False, indent=8)}")
            
            # Validate step structure
            if not step_id:
                print(f"      ✗ ERROR: Step {i} thiếu 'id'")
                return False
            if system not in ['arm', 'iot']:
                print(f"      ✗ ERROR: Step {i} có system không hợp lệ: {system}")
                return False
            if not isinstance(timeout, (int, float)) or timeout <= 0:
                print(f"      ✗ ERROR: Step {i} có timeout không hợp lệ: {timeout}")
                return False
            if not request:
                print(f"      ✗ ERROR: Step {i} thiếu 'request' hoặc request rỗng")
                return False
            
            # Validate request based on system
            if system == 'arm':
                if 'type' not in request or request.get('type') != 'run_lua':
                    print(f"      ✗ ERROR: Step {i} (ARM) thiếu 'type: run_lua' trong request")
                    return False
                if 'file' not in request or not request.get('file'):
                    print(f"      ✗ ERROR: Step {i} (ARM) thiếu 'file' trong request")
                    return False
            elif system == 'iot':
                if 'command' not in request:
                    print(f"      ✗ ERROR: Step {i} (IoT) thiếu 'command' trong request")
                    return False
                if 'device' not in request or not request.get('device'):
                    print(f"      ✗ ERROR: Step {i} (IoT) thiếu 'device' trong request")
                    return False
                if 'hex' not in request or not request.get('hex'):
                    print(f"      ✗ ERROR: Step {i} (IoT) thiếu 'hex' trong request")
                    return False
        
        print(f"\n✓ Workflow '{data.get('name')}' hợp lệ và có thể sử dụng!")
        return True
        
    except json.JSONDecodeError as e:
        print(f"✗ JSON không hợp lệ: {e}")
        return False
    except FileNotFoundError:
        print(f"✗ File không tồn tại: {filepath}")
        return False
    except Exception as e:
        print(f"✗ Lỗi: {e}")
        return False

if __name__ == '__main__':
    # Test file yesssss.json
    workflow_file = os.path.join(os.path.dirname(__file__), 'workflows', 'yesssss.json')
    
    print("=" * 60)
    print("KIỂM TRA WORKFLOW JSON")
    print("=" * 60)
    print()
    
    success = test_workflow_file(workflow_file)
    
    print()
    print("=" * 60)
    if success:
        print("KẾT QUẢ: ✓ PASS - Workflow có thể sử dụng được!")
        sys.exit(0)
    else:
        print("KẾT QUẢ: ✗ FAIL - Workflow có lỗi!")
        sys.exit(1)

