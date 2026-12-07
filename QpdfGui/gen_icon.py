"""生成 app.ico：蓝色圆角底 + 白色文档图形。仅用标准库（zlib + struct）。"""
import struct
import zlib
import os

BG = (37, 99, 235)        # #2563EB
BG_DARK = (29, 78, 216)   # #1D4ED8
DOC = (255, 255, 255)
LINE = (147, 197, 253)    # #93C5FD
LINE2 = (191, 219, 254)   # #BFDBFE


def rounded_rect(x, y, x0, y0, x1, y1, r):
    if x < x0 or x > x1 or y < y0 or y > y1:
        return False
    cx = min(max(x, x0 + r), x1 - r)
    cy = min(max(y, y0 + r), y1 - r)
    dx = x - cx
    dy = y - cy
    return dx * dx + dy * dy <= r * r


def render(size):
    S = 4
    W = size * S
    acc = [[[0, 0, 0, 0] for _ in range(size)] for _ in range(size)]

    for py in range(W):
        for px in range(W):
            fx = (px + 0.5) / W
            fy = (py + 0.5) / W

            color = None

            # 背景圆角矩形，带轻微垂直渐变
            if rounded_rect(fx, fy, 0.01, 0.01, 0.99, 0.99, 0.205):
                t = fy
                color = (
                    int(BG[0] * (1 - t) + BG_DARK[0] * t),
                    int(BG[1] * (1 - t) + BG_DARK[1] * t),
                    int(BG[2] * (1 - t) + BG_DARK[2] * t),
                    255,
                )

            # 文档主体（右上角折角）
            if 0.295 <= fx <= 0.705 and 0.205 <= fy <= 0.795:
                folded = False
                if fx > 0.585 and fy < 0.315:
                    # 折角区域：x+y 关系决定三角形
                    if (fx - 0.585) > (0.315 - fy):
                        folded = True
                if not folded:
                    color = (DOC[0], DOC[1], DOC[2], 255)

            # 折角的小三角（浅蓝）
            if 0.585 <= fx <= 0.705 and 0.205 <= fy <= 0.315:
                if (fx - 0.585) <= (0.315 - fy):
                    color = (219, 234, 254, 255)

            # 文字线
            for (ly, lx1, col) in (
                (0.40, 0.625, LINE),
                (0.495, 0.625, LINE),
                (0.59, 0.545, LINE2),
                (0.685, 0.625, LINE2),
            ):
                if lx1 >= fx >= 0.375 and ly <= fy <= ly + 0.042:
                    color = (col[0], col[1], col[2], 255)

            if color is not None:
                cell = acc[py // S][px // S]
                cell[0] += color[0]
                cell[1] += color[1]
                cell[2] += color[2]
                cell[3] += color[3]

    rows = []
    n = S * S
    for y in range(size):
        row = bytearray()
        for x in range(size):
            r, g, b, a = acc[y][x]
            if a == 0:
                row += bytes((0, 0, 0, 0))
            else:
                # 颜色按 alpha 加权平均，alpha 取平均
                avg_a = a / n
                scale = a / 255.0
                row += bytes((
                    int(r / scale) if scale > 0 else 0,
                    int(g / scale) if scale > 0 else 0,
                    int(b / scale) if scale > 0 else 0,
                    int(avg_a),
                ))
        rows.append(bytes(row))
    return rows


def png_encode(w, h, rows):
    raw = b"".join(b"\x00" + r for r in rows)
    idat = zlib.compress(raw, 9)

    def chunk(tag, data):
        return (struct.pack(">I", len(data)) + tag + data
                + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF))

    ihdr = struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)
    return (b"\x89PNG\r\n\x1a\n"
            + chunk(b"IHDR", ihdr)
            + chunk(b"IDAT", idat)
            + chunk(b"IEND", b""))


def main():
    sizes = [256, 64, 48, 32, 16]
    images = []
    for s in sizes:
        print("rendering", s)
        images.append((s, png_encode(s, s, render(s))))

    count = len(images)
    header = struct.pack("<HHH", 0, 1, count)
    offset = 6 + 16 * count
    entries = b""
    blob = b""
    for s, data in images:
        w = 0 if s == 256 else s
        entries += struct.pack("<BBBBHHII", w, w, 0, 0, 1, 32, len(data), offset)
        offset += len(data)
        blob += data

    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "app.ico")
    with open(out, "wb") as f:
        f.write(header + entries + blob)
    print("written", out, os.path.getsize(out), "bytes")


if __name__ == "__main__":
    main()
