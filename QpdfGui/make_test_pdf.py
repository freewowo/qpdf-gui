"""生成用于功能测试的多页 PDF（纯文本 PDF，无外部依赖）。"""
import os


def make_pdf(path, pages=5):
    objs = []  # (obj_number, bytes)

    # 1: Catalog, 2: Pages, 每页: Page + Contents, 最后: Font
    font_num = 3 + pages * 2
    kids = " ".join("%d 0 R" % (3 + i * 2) for i in range(pages))

    objs.append((1, b"<< /Type /Catalog /Pages 2 0 R >>"))
    objs.append((2, ("<< /Type /Pages /Kids [%s] /Count %d >>" % (kids, pages)).encode()))

    for i in range(pages):
        page_num = 3 + i * 2
        content_num = page_num + 1
        objs.append((page_num, (
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] "
            "/Resources << /Font << /F1 %d 0 R >> >> /Contents %d 0 R >>"
            % (font_num, content_num)
        ).encode()))

        text = "BT /F1 72 Tf 200 500 Td (Page %d) Tj ET" % (i + 1)
        stream = text.encode()
        objs.append((content_num, b"<< /Length %d >>\nstream\n" % len(stream) + stream + b"\nendstream"))

    objs.append((font_num, b"<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"))

    out = bytearray(b"%PDF-1.4\n%\xe2\xe3\xcf\xd3\n")
    offsets = {}
    for num, body in objs:
        offsets[num] = len(out)
        out += b"%d 0 obj\n" % num + body + b"\nendobj\n"

    xref_pos = len(out)
    max_num = max(n for n, _ in objs)
    out += b"xref\n0 %d\n" % (max_num + 1)
    out += b"0000000000 65535 f \n"
    for n in range(1, max_num + 1):
        if n in offsets:
            out += b"%010d 00000 n \n" % offsets[n]
        else:
            out += b"0000000000 65535 f \n"

    out += b"trailer\n<< /Size %d /Root 1 0 R >>\nstartxref\n%d\n%%%%EOF\n" % (max_num + 1, xref_pos)

    with open(path, "wb") as f:
        f.write(out)
    print("wrote", path, len(out), "bytes,", pages, "pages")


if __name__ == "__main__":
    d = os.path.join(os.path.dirname(os.path.abspath(__file__)), "testdata")
    if not os.path.isdir(d):
        os.makedirs(d)
    make_pdf(os.path.join(d, "sample5.pdf"), 5)
    make_pdf(os.path.join(d, "sample3.pdf"), 3)
