from __future__ import annotations

import struct
import zlib

import pytest

from agents_toolkit.design import png_encoder, tray_icon_raster
from agents_toolkit.design.icon_bitmap import IconBitmap
from agents_toolkit.design.rgba import Rgba
from agents_toolkit.design.tray_icon_state import TrayIconState

ACCENT = Rgba(0x00, 0x5F, 0xB8)


def test_pixels_convert_for_windows_and_status_notifier_hosts() -> None:
    bitmap = IconBitmap(1, 1, bytes([1, 2, 3, 4]))

    assert bitmap.to_bgra() == bytes([3, 2, 1, 4])
    assert bitmap.to_argb_big_endian() == bytes([4, 1, 2, 3])


def test_every_pixel_is_swizzled() -> None:
    bitmap = IconBitmap(2, 1, bytes([1, 2, 3, 4, 5, 6, 7, 8]))

    assert bitmap.to_argb_big_endian() == bytes([4, 1, 2, 3, 8, 5, 6, 7])
    assert bitmap.pixel(1, 0) == Rgba(5, 6, 7, 8)


def test_a_bitmap_needs_four_bytes_per_pixel() -> None:
    with pytest.raises(ValueError, match="2×2"):
        IconBitmap(2, 2, bytes(15))


def test_png_has_the_signature_the_size_and_valid_chunks() -> None:
    png = png_encoder.encode(tray_icon_raster.render(TrayIconState(20, 1, 1, False, ACCENT)))

    assert png[:8] == bytes([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])
    assert png[12:16] == b"IHDR"
    assert struct.unpack(">I", png[16:20])[0] == 20
    assert struct.unpack(">I", png[20:24])[0] == 20
    assert png[-8:-4] == b"IEND"
    # The CRC of IEND with no data is a known constant.
    assert struct.unpack(">I", png[-4:])[0] == 0xAE426082


def test_png_data_holds_the_rows_unfiltered() -> None:
    bitmap = IconBitmap(2, 2, bytes(range(16)))
    png = png_encoder.encode(bitmap)

    header_end = 8 + 8 + 13 + 4
    (length,) = struct.unpack(">I", png[header_end : header_end + 4])
    assert png[header_end + 4 : header_end + 8] == b"IDAT"
    data = png[header_end + 8 : header_end + 8 + length]
    assert zlib.decompress(data) == b"\x00" + bytes(range(8)) + b"\x00" + bytes(range(8, 16))
    (crc,) = struct.unpack(">I", png[header_end + 8 + length : header_end + 12 + length])
    assert crc == zlib.crc32(b"IDAT" + data)
