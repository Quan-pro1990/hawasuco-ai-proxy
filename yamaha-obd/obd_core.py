"""Lõi giao tiếp đọc/xoá mã lỗi (DTC) qua adapter ELM327 theo chuẩn OBD-II.

Module này không phụ thuộc giao diện. CLI (dtc_tool.py) và GUI (dtc_gui.py)
đều dùng chung lớp Obd ở đây.

Mã lệnh dùng:
  01 01  -> trạng thái đèn MIL (check engine) và số lỗi đang lưu
  03     -> đọc mã lỗi đã xác nhận (stored)
  07     -> đọc mã lỗi đang chờ (pending)
  04     -> xoá mã lỗi và reset trạng thái đèn
"""
from __future__ import annotations

import re
import time
from dataclasses import dataclass
from typing import List, Optional

# Ký tự đầu của mã lỗi theo 2 bit cao của byte A.
_LOAI_MA = {0: "P", 1: "C", 2: "B", 3: "U"}

# Mô tả tiếng Việt cho các mã phổ biến (mã SAE chung).
# Mã riêng của Yamaha (thường bắt đầu bằng P1xxx) cần tra thêm trong YDT.
MO_TA_MA = {
    "P0100": "Cảm biến lưu lượng khí nạp (MAF) - mạch điện",
    "P0105": "Cảm biến áp suất đường nạp (MAP) - mạch điện",
    "P0110": "Cảm biến nhiệt độ khí nạp (IAT) - mạch điện",
    "P0115": "Cảm biến nhiệt độ nước làm mát (ECT) - mạch điện",
    "P0120": "Cảm biến vị trí bướm ga (TPS) - mạch điện",
    "P0130": "Cảm biến oxy (O2) bank 1, cảm biến 1 - mạch điện",
    "P0171": "Hệ thống nhiên liệu quá nghèo (bank 1)",
    "P0172": "Hệ thống nhiên liệu quá giàu (bank 1)",
    "P0201": "Mạch vòi phun xi-lanh 1",
    "P0300": "Bỏ máy ngẫu nhiên / nhiều xi-lanh",
    "P0301": "Bỏ máy xi-lanh 1",
    "P0335": "Mạch cảm biến vị trí trục khuỷu",
    "P0340": "Mạch cảm biến vị trí trục cam",
    "P0350": "Mạch cuộn đánh lửa",
    "P0505": "Hệ thống điều khiển tốc độ không tải",
    "P0560": "Điện áp hệ thống bất thường",
    "P0562": "Điện áp hệ thống thấp",
    "P0563": "Điện áp hệ thống cao",
    "P0601": "Lỗi bộ nhớ ECU (checksum)",
    "P0606": "Lỗi bộ xử lý ECU",
    "U0100": "Mất liên lạc với ECU động cơ",
}

MO_TA_MAC_DINH = "Chưa có trong bảng mô tả - tra YDT hoặc sách sửa chữa Yamaha"

# Mã hiển thị của chính xe Exciter 150 (đồng hồ hoặc chế độ tự chẩn đoán),
# không phải mã OBD-II P/C/B/U. Nguồn: bảng "Bảng mã lỗi xe Yamaha Exciter 150
# cập nhật mới nhất" của một trang tham khảo bên thứ ba. CHƯA xác nhận với sách
# chính hãng và CHƯA rõ đời xe (bảng không ghi). Dùng để tham khảo.
MA_HIEN_THI_EXCITER_150 = {
    "12": "Cảm biến tốc độ truyền tín hiệu không bình thường",
    "13": "Cảm biến nhiệt độ khí nạp truyền tín hiệu không bình thường",
    "14": "Bướm ga có vấn đề hoặc hệ thống khí nạp không ổn định",
    "15": "Mất tín hiệu từ cảm biến bướm ga",
    "16": "Cảm biến vị trí bướm ga bị lỗi",
    "21": "Không có tín hiệu từ cảm biến nhiệt độ dung dịch làm mát",
    "22": "Cảm biến nhiệt độ khí nạp không truyền tín hiệu",
    "24": "Cảm biến O2 không hoạt động",
    "30": "Xe bị lật",
    "39": "Vòi phun xăng không có tín hiệu",
    "41": "Không nhận được tín hiệu từ cảm biến góc nghiêng",
    "42": "Cảm biến tốc độ không truyền tín hiệu bình thường",
    "44": "Lỗi trong ECU",
    "46": "Bộ điều chỉnh không hoạt động (ắc quy/sạc)",
    "50": "Bộ nhớ trong ECU gặp sự cố",
    "96": "Điện áp ắc quy giảm ngay sau khi bật công tắc",
    "Er1": "ECU không truyền tín hiệu (liên quan dụng cụ chẩn đoán)",
    "Er2": "ECU không gửi tín hiệu trong thời gian quy định",
    "Er3": "Không nhận tín hiệu từ ECU",
    "Er4": "Không nhận tín hiệu từ đồng hồ đo / dụng cụ chẩn đoán",
}


def tra_ma_hien_thi(ma: str) -> str:
    """Tra mã hiển thị của xe (ví dụ '39' hoặc 'Er1'). Không phân biệt hoa thường."""
    khoa = ma.strip()
    if khoa.lower().startswith("er"):
        khoa = "Er" + khoa[2:]
    return MA_HIEN_THI_EXCITER_150.get(khoa, "Không có trong bảng mã hiển thị Exciter 150")

# Các chuỗi adapter trả về khi có lỗi giao tiếp.
_CHUOI_LOI = (
    "NO DATA",
    "UNABLE TO CONNECT",
    "BUS INIT",
    "BUS ERROR",
    "CAN ERROR",
    "BUFFER FULL",
    "STOPPED",
    "ERROR",
    "?",
)


class ObdError(Exception):
    """Lỗi giao tiếp với adapter hoặc ECU."""


@dataclass
class MaLoi:
    ma: str
    mo_ta: str


@dataclass
class TrangThaiMIL:
    den_bao_loi_bat: bool
    so_loi: int


def giai_ma_dtc(byte_a: int, byte_b: int) -> Optional[str]:
    """Chuyển 2 byte DTC thành chuỗi mã, ví dụ 0x01,0x71 -> P0171.

    Trả về None nếu là 0000 (không có lỗi).
    """
    if byte_a == 0 and byte_b == 0:
        return None
    loai = _LOAI_MA[(byte_a >> 6) & 0x3]
    chu_so_1 = (byte_a >> 4) & 0x3
    chu_so_2 = byte_a & 0xF
    return f"{loai}{chu_so_1}{chu_so_2:X}{byte_b:02X}"


def ma_thanh_byte(ma: str) -> tuple[int, int]:
    """Chuyển chuỗi mã (P0171) về 2 byte. Dùng cho giả lập và kiểm thử."""
    loai = {v: k for k, v in _LOAI_MA.items()}[ma[0].upper()]
    chu_so_1 = int(ma[1])
    chu_so_2 = int(ma[2], 16)
    byte_a = (loai << 6) | (chu_so_1 << 4) | chu_so_2
    byte_b = int(ma[3:5], 16)
    return byte_a, byte_b


def _chuan_hoa(raw: str) -> str:
    """Gộp phản hồi nhiều dòng thành một chuỗi hex in hoa, bỏ prefix 'N:' của CAN."""
    phan = []
    for dong in raw.upper().replace(">", "").splitlines():
        dong = re.sub(r"^\s*\d+:", "", dong.strip())
        phan.append(re.sub(r"\s", "", dong))
    return "".join(phan)


def _co_loi_adapter(raw: str) -> bool:
    raw_hoa = raw.upper()
    return any(chuoi in raw_hoa for chuoi in _CHUOI_LOI)


def phan_tich_dtc(raw: str, tien_to: str) -> List[str]:
    """Phân tích phản hồi mode 03 (tien_to='43') hoặc mode 07 (tien_to='47')."""
    if _co_loi_adapter(raw) and not raw.strip().upper().startswith(tien_to):
        # Phản hồi là thông báo lỗi, không phải dữ liệu DTC.
        if "NO DATA" in raw.upper():
            return []
        raise ObdError(f"Adapter báo lỗi: {raw.strip()}")

    chuoi = _chuan_hoa(raw)
    vi_tri = chuoi.find(tien_to)
    if vi_tri < 0:
        return []
    phan_du_lieu = chuoi[vi_tri + 2:]

    ket_qua = []
    for i in range(0, len(phan_du_lieu) - 3, 4):
        ma = giai_ma_dtc(int(phan_du_lieu[i:i + 2], 16),
                         int(phan_du_lieu[i + 2:i + 4], 16))
        if ma and ma not in ket_qua:
            ket_qua.append(ma)
    return ket_qua


def phan_tich_mil(raw: str) -> TrangThaiMIL:
    """Phân tích phản hồi mode 01 PID 01."""
    if _co_loi_adapter(raw):
        raise ObdError(f"Adapter báo lỗi: {raw.strip()}")
    m = re.search(r"4101([0-9A-F]{2})", _chuan_hoa(raw))
    if not m:
        raise ObdError(f"Phản hồi không hợp lệ: {raw.strip()}")
    byte_a = int(m.group(1), 16)
    return TrangThaiMIL(den_bao_loi_bat=bool(byte_a & 0x80), so_loi=byte_a & 0x7F)


class TransportBase:
    """Giao diện chung: gửi một lệnh, trả về toàn bộ phản hồi đến dấu '>'."""

    def exchange(self, lenh: str, timeout: float = 5.0) -> str:  # pragma: no cover
        raise NotImplementedError

    def close(self) -> None:
        pass


class SerialTransport(TransportBase):
    """Kết nối adapter ELM327 qua cổng nối tiếp (USB, hoặc Bluetooth đã ghép cặp
    thành cổng COM / /dev/rfcomm*). Cần cài pyserial."""

    def __init__(self, cong: str, baud: int = 38400):
        try:
            import serial  # type: ignore
        except ImportError as e:
            raise ObdError("Thiếu thư viện pyserial: pip install pyserial") from e
        self._ser = serial.Serial(cong, baud, timeout=0.1)

    def exchange(self, lenh: str, timeout: float = 5.0) -> str:
        self._ser.reset_input_buffer()
        self._ser.write((lenh + "\r").encode("ascii"))
        bo_dem = b""
        het_gio = time.time() + timeout
        while time.time() < het_gio:
            doan = self._ser.read(256)
            if doan:
                bo_dem += doan
                if b">" in bo_dem:
                    break
        return bo_dem.decode("ascii", errors="ignore").replace("\r", "\n")

    def close(self) -> None:
        self._ser.close()


class SimTransport(TransportBase):
    """Giả lập ECU để thử phần mềm khi không có xe hoặc adapter."""

    def __init__(self, dtc: Optional[List[str]] = None, mil: bool = True):
        self.dtc = list(dtc or [])
        self.mil = mil

    def exchange(self, lenh: str, timeout: float = 5.0) -> str:
        lenh = lenh.strip().upper()
        if lenh.startswith("AT"):
            return "ELM327 v1.5\r\r>" if lenh == "ATZ" else "OK\r\r>"
        if lenh == "0101":
            byte_a = (0x80 if self.mil else 0) | len(self.dtc)
            return f"41 01 {byte_a:02X} 00 00 00\r\r>"
        if lenh == "03":
            if not self.dtc:
                return "43 00 00\r\r>"
            du_lieu = " ".join(f"{a:02X} {b:02X}" for a, b in map(ma_thanh_byte, self.dtc))
            return f"43 {du_lieu}\r\r>"
        if lenh == "04":
            self.dtc = []
            self.mil = False
            return "44\r\r>"
        return "NO DATA\r\r>"


class Obd:
    """Các thao tác mức cao: khởi tạo, đọc lỗi, đọc đèn MIL, xoá lỗi."""

    def __init__(self, transport: TransportBase):
        self.t = transport

    def khoi_tao(self) -> None:
        self.t.exchange("ATZ", timeout=3.0)
        for lenh in ("ATE0", "ATL0", "ATS0", "ATH0", "ATSP0"):
            self.t.exchange(lenh)

    def doc_mil(self) -> TrangThaiMIL:
        return phan_tich_mil(self.t.exchange("0101"))

    def doc_ma_da_xac_nhan(self) -> List[MaLoi]:
        ma = phan_tich_dtc(self.t.exchange("03"), "43")
        return [MaLoi(m, MO_TA_MA.get(m, MO_TA_MAC_DINH)) for m in ma]

    def doc_ma_dang_cho(self) -> List[MaLoi]:
        ma = phan_tich_dtc(self.t.exchange("07"), "47")
        return [MaLoi(m, MO_TA_MA.get(m, MO_TA_MAC_DINH)) for m in ma]

    def xoa_ma(self) -> bool:
        """Gửi mode 04. Trả về True nếu ECU xác nhận đã xoá."""
        raw = self.t.exchange("04", timeout=5.0)
        if _co_loi_adapter(raw) and "44" not in _chuan_hoa(raw):
            raise ObdError(f"Không xoá được lỗi: {raw.strip()}")
        return "44" in _chuan_hoa(raw)

    def dong(self) -> None:
        self.t.close()
