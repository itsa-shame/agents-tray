"""An IconBitmap as a PNG: 8-bit RGBA, no filtering, zlib from the standard library (UI/Design/PngEncoder.cs)."""

from __future__ import annotations

import struct
import zlib
from typing import Final

from agents_toolkit.design.icon_bitmap import IconBitmap

_SIGNATURE: Final = b"\x89PNG\r\n\x1a\n"
_BIT_DEPTH: Final = 8
_COLOUR_TYPE_RGBA: Final = 6
_FILTER_NONE: Final = b"\x00"


def encode(bitmap: IconBitmap) -> bytes:
    header = struct.pack(">IIBBBBB", bitmap.width, bitmap.height, _BIT_DEPTH, _COLOUR_TYPE_RGBA, 0, 0, 0)
    return _SIGNATURE + _chunk(b"IHDR", header) + _chunk(b"IDAT", _compress(bitmap)) + _chunk(b"IEND", b"")


def _compress(bitmap: IconBitmap) -> bytes:
    stride = bitmap.width * 4
    rows = b"".join(_FILTER_NONE + bitmap.rgba[y * stride : (y + 1) * stride] for y in range(bitmap.height))
    return zlib.compress(rows)


def _chunk(kind: bytes, data: bytes) -> bytes:
    """Length, type, data and the CRC-32 of type and data (zlib's CRC is PNG's)."""
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
