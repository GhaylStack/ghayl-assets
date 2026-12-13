"""Read one downloaded dashboard PNG using an independent optical decoder."""
import sys
from pathlib import Path
from uuid import UUID

from PIL import Image
import zxingcpp


def verify(path: Path, expected: str) -> None:
    if str(UUID(expected)) != expected:
        raise ValueError("Expected a canonical asset UUID")
    with Image.open(path) as image:
        if image.format != "PNG" or image.size != (320, 320):
            raise ValueError("Expected a 320 x 320 PNG label")
        for name, variant in (
            ("original", image),
            ("half-size", image.resize((160, 160))),
            ("rotated", image.transpose(Image.Transpose.ROTATE_90)),
        ):
            results = zxingcpp.read_barcodes(variant)
            if len(results) != 1 or results[0].format != zxingcpp.BarcodeFormat.QRCode:
                raise ValueError(f"{name} must contain exactly one QR code")
            if results[0].bytes != expected.encode("ascii"):
                raise ValueError(f"{name} payload differs from the expected UUID")
        print(results[0].bytes.decode("ascii"))


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit("Usage: verify-asset-label.py FILE.png EXPECTED_UUID")
    verify(Path(sys.argv[1]), sys.argv[2])
