"""Công cụ dòng lệnh: đọc và xoá mã lỗi xe Yamaha qua adapter ELM327.

Ví dụ:
  python dtc_tool.py scan --cong COM3
  python dtc_tool.py clear --cong /dev/rfcomm0 --yes
  python dtc_tool.py scan --sim            # thử với giả lập, không cần xe
"""
from __future__ import annotations

import argparse
import sys

from obd_core import (
    Obd,
    ObdError,
    SerialTransport,
    SimTransport,
    TransportBase,
)


def _mo_transport(args: argparse.Namespace) -> TransportBase:
    if args.sim:
        return SimTransport(dtc=["P0171", "P0562"], mil=True)
    if not args.cong:
        raise ObdError("Cần chỉ định --cong (ví dụ COM3 hoặc /dev/rfcomm0) hoặc --sim")
    return SerialTransport(args.cong, args.baud)


def lenh_scan(obd: Obd) -> int:
    mil = obd.doc_mil()
    print(f"Đèn báo lỗi (MIL): {'BẬT' if mil.den_bao_loi_bat else 'TẮT'}")
    print(f"Số lỗi ECU báo: {mil.so_loi}\n")

    ds = obd.doc_ma_da_xac_nhan()
    if not ds:
        print("Không có mã lỗi đã xác nhận.")
    else:
        print(f"Mã lỗi đã xác nhận ({len(ds)}):")
        for loi in ds:
            print(f"  {loi.ma}  {loi.mo_ta}")

    cho = obd.doc_ma_dang_cho()
    if cho:
        print(f"\nMã lỗi đang chờ xác nhận ({len(cho)}):")
        for loi in cho:
            print(f"  {loi.ma}  {loi.mo_ta}")
    return 0


def lenh_clear(obd: Obd, tu_dong_xac_nhan: bool) -> int:
    ds = obd.doc_ma_da_xac_nhan()
    if ds:
        print("Đang có các mã lỗi sau:")
        for loi in ds:
            print(f"  {loi.ma}  {loi.mo_ta}")
    else:
        print("Hiện không có mã lỗi đã xác nhận.")

    if not tu_dong_xac_nhan:
        tra_loi = input("\nXoá toàn bộ mã lỗi trên? Gõ 'co' để xác nhận: ").strip().lower()
        if tra_loi != "co":
            print("Đã huỷ.")
            return 1

    if obd.xoa_ma():
        print("Đã xoá mã lỗi và tắt đèn MIL.")
        print("Lưu ý: xoá lỗi không sửa được nguyên nhân. Lỗi có thể quay lại.")
        return 0
    print("ECU không xác nhận việc xoá. Kiểm tra lại kết nối và thử lại.")
    return 2


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description="Đọc và xoá mã lỗi xe Yamaha (OBD-II/ELM327)")
    parser.add_argument("lenh", choices=["scan", "clear"], help="scan: đọc lỗi; clear: xoá lỗi")
    parser.add_argument("--cong", help="Cổng adapter, ví dụ COM3 hoặc /dev/rfcomm0")
    parser.add_argument("--baud", type=int, default=38400, help="Tốc độ cổng (mặc định 38400)")
    parser.add_argument("--sim", action="store_true", help="Dùng giả lập ECU để thử")
    parser.add_argument("--yes", action="store_true", help="Xoá không hỏi xác nhận")
    args = parser.parse_args(argv)

    try:
        transport = _mo_transport(args)
    except ObdError as e:
        print(f"Lỗi: {e}", file=sys.stderr)
        return 1

    obd = Obd(transport)
    try:
        obd.khoi_tao()
        if args.lenh == "scan":
            return lenh_scan(obd)
        return lenh_clear(obd, args.yes)
    except ObdError as e:
        print(f"Lỗi: {e}", file=sys.stderr)
        return 1
    finally:
        obd.dong()


if __name__ == "__main__":
    sys.exit(main())
