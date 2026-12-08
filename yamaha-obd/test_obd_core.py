"""Kiểm thử lõi OBD bằng giả lập (không cần xe hay adapter thật).

Chạy: python -m unittest -v test_obd_core
"""
import unittest

from obd_core import (
    Obd,
    ObdError,
    SimTransport,
    giai_ma_dtc,
    ma_thanh_byte,
    phan_tich_dtc,
    phan_tich_mil,
)


class TestGiaiMa(unittest.TestCase):
    def test_cac_loai_ma(self):
        self.assertEqual(giai_ma_dtc(0x01, 0x71), "P0171")
        self.assertEqual(giai_ma_dtc(0x41, 0x00), "C0100")
        self.assertEqual(giai_ma_dtc(0x81, 0x00), "B0100")
        self.assertEqual(giai_ma_dtc(0xC1, 0x00), "U0100")
        self.assertEqual(giai_ma_dtc(0xC0, 0x00), "U0000")
        self.assertEqual(giai_ma_dtc(0x1A, 0xBC), "P1ABC")

    def test_khong_co_loi(self):
        self.assertIsNone(giai_ma_dtc(0x00, 0x00))

    def test_ma_thanh_byte_la_nghich_dao(self):
        for ma in ["P0171", "P0300", "C0100", "B1234", "U0100"]:
            self.assertEqual(giai_ma_dtc(*ma_thanh_byte(ma)), ma)


class TestPhanTichDtc(unittest.TestCase):
    def test_phan_tich_co_nhieu_ma(self):
        self.assertEqual(phan_tich_dtc("43 01 71 05 62 00 00", "43"), ["P0171", "P0562"])

    def test_khong_co_ma(self):
        self.assertEqual(phan_tich_dtc("43 00 00", "43"), [])

    def test_nhieu_dong_co_prefix(self):
        raw = "0: 43 01 71 05\r1: 62 00 00\r"
        self.assertEqual(phan_tich_dtc(raw, "43"), ["P0171", "P0562"])

    def test_no_data(self):
        self.assertEqual(phan_tich_dtc("NO DATA\r>", "43"), [])

    def test_loi_adapter(self):
        with self.assertRaises(ObdError):
            phan_tich_dtc("BUS INIT: ...ERROR\r>", "43")

    def test_pending_mode_07(self):
        self.assertEqual(phan_tich_dtc("47 01 33", "47"), ["P0133"])


class TestMIL(unittest.TestCase):
    def test_mil_bat_va_so_loi(self):
        st = phan_tich_mil("41 01 82 00 00 00\r>")
        self.assertTrue(st.den_bao_loi_bat)
        self.assertEqual(st.so_loi, 2)

    def test_mil_tat(self):
        st = phan_tich_mil("41 01 00 00 00 00")
        self.assertFalse(st.den_bao_loi_bat)
        self.assertEqual(st.so_loi, 0)


class TestObdVoiGiaLap(unittest.TestCase):
    def test_doc_va_xoa(self):
        obd = Obd(SimTransport(dtc=["P0171", "P0562"], mil=True))
        obd.khoi_tao()

        mil = obd.doc_mil()
        self.assertTrue(mil.den_bao_loi_bat)
        self.assertEqual(mil.so_loi, 2)

        ma = obd.doc_ma_da_xac_nhan()
        self.assertEqual([m.ma for m in ma], ["P0171", "P0562"])
        self.assertIn("nhiên liệu", ma[0].mo_ta)

        self.assertTrue(obd.xoa_ma())
        self.assertEqual(obd.doc_ma_da_xac_nhan(), [])
        self.assertFalse(obd.doc_mil().den_bao_loi_bat)

    def test_ma_la_van_hien_thi_mo_ta_mac_dinh(self):
        obd = Obd(SimTransport(dtc=["P1234"]))
        obd.khoi_tao()
        ma = obd.doc_ma_da_xac_nhan()
        self.assertEqual(ma[0].ma, "P1234")
        self.assertIn("tra YDT", ma[0].mo_ta)


class TestMaHienThi(unittest.TestCase):
    def test_tra_ma_so_va_er(self):
        from obd_core import tra_ma_hien_thi
        self.assertIn("phun xăng", tra_ma_hien_thi("39"))
        self.assertIn("ECU không truyền", tra_ma_hien_thi("Er1"))
        self.assertIn("ECU không truyền", tra_ma_hien_thi("er1"))

    def test_ma_khong_co(self):
        from obd_core import tra_ma_hien_thi
        self.assertIn("Không có", tra_ma_hien_thi("99"))


if __name__ == "__main__":
    unittest.main()
