"""Giao diện đồ hoạ (Tkinter) để đọc và xoá mã lỗi xe Yamaha.

Chạy: python dtc_gui.py
"""
from __future__ import annotations

import tkinter as tk
from tkinter import messagebox, scrolledtext

from obd_core import Obd, ObdError, SerialTransport, SimTransport


class UngDung(tk.Tk):
    def __init__(self):
        super().__init__()
        self.title("Đọc lỗi xe Yamaha")
        self.geometry("640x460")
        self.obd: Obd | None = None

        khung_tren = tk.Frame(self)
        khung_tren.pack(fill="x", padx=10, pady=8)

        tk.Label(khung_tren, text="Cổng adapter:").pack(side="left")
        self.o_cong = tk.Entry(khung_tren, width=16)
        self.o_cong.insert(0, "COM3")
        self.o_cong.pack(side="left", padx=6)

        self.bien_sim = tk.BooleanVar(value=False)
        tk.Checkbutton(khung_tren, text="Giả lập (không cần xe)", variable=self.bien_sim).pack(side="left")

        self.nut_scan = tk.Button(khung_tren, text="Đọc lỗi", width=12, command=self.doc_loi)
        self.nut_scan.pack(side="left", padx=4)
        self.nut_clear = tk.Button(khung_tren, text="Xoá lỗi", width=12, command=self.xoa_loi)
        self.nut_clear.pack(side="left", padx=4)

        self.vung_chu = scrolledtext.ScrolledText(self, wrap="word", font=("Consolas", 10))
        self.vung_chu.pack(fill="both", expand=True, padx=10, pady=(0, 10))

        self.ghi("Sẵn sàng. Chọn cổng adapter rồi bấm 'Đọc lỗi'.\n")

    def ghi(self, noi_dung: str) -> None:
        self.vung_chu.insert("end", noi_dung)
        self.vung_chu.see("end")

    def _ket_noi(self) -> Obd:
        if self.obd is None:
            if self.bien_sim.get():
                transport = SimTransport(dtc=["P0171", "P0562"], mil=True)
            else:
                transport = SerialTransport(self.o_cong.get().strip())
            self.obd = Obd(transport)
            self.obd.khoi_tao()
        return self.obd

    def _ngat(self) -> None:
        if self.obd is not None:
            self.obd.dong()
            self.obd = None

    def doc_loi(self) -> None:
        self.vung_chu.delete("1.0", "end")
        try:
            obd = self._ket_noi()
            mil = obd.doc_mil()
            self.ghi(f"Đèn MIL: {'BẬT' if mil.den_bao_loi_bat else 'TẮT'}  |  Số lỗi: {mil.so_loi}\n\n")
            ds = obd.doc_ma_da_xac_nhan()
            if ds:
                self.ghi(f"Mã lỗi đã xác nhận ({len(ds)}):\n")
                for loi in ds:
                    self.ghi(f"  {loi.ma}  {loi.mo_ta}\n")
            else:
                self.ghi("Không có mã lỗi đã xác nhận.\n")
            cho = obd.doc_ma_dang_cho()
            if cho:
                self.ghi(f"\nMã đang chờ ({len(cho)}):\n")
                for loi in cho:
                    self.ghi(f"  {loi.ma}  {loi.mo_ta}\n")
        except (ObdError, OSError) as e:
            self._ngat()
            self.ghi(f"\nLỗi: {e}\n")

    def xoa_loi(self) -> None:
        if not messagebox.askyesno(
            "Xác nhận",
            "Xoá toàn bộ mã lỗi và tắt đèn MIL?\n"
            "Nên ghi lại mã lỗi trước khi xoá. Xoá không sửa được nguyên nhân.",
        ):
            return
        try:
            obd = self._ket_noi()
            if obd.xoa_ma():
                self.ghi("\nĐã xoá mã lỗi. Bấm 'Đọc lỗi' để kiểm tra lại.\n")
            else:
                self.ghi("\nECU không xác nhận việc xoá.\n")
        except (ObdError, OSError) as e:
            self._ngat()
            self.ghi(f"\nLỗi: {e}\n")


if __name__ == "__main__":
    UngDung().mainloop()
