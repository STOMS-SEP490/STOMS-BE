from __future__ import annotations

from pathlib import Path

from docx import Document


def extract_docx_to_txt(docx_path: Path, txt_path: Path) -> None:
    doc = Document(str(docx_path))

    lines: list[str] = []

    # Paragraphs
    for p in doc.paragraphs:
        t = (p.text or "").replace("\ufeff", "").strip()
        if t:
            lines.append(t)

    # Tables (row-wise, tab-delimited)
    for table in doc.tables:
        for row in table.rows:
            cells = []
            for cell in row.cells:
                cells.append((cell.text or "").replace("\ufeff", "").strip())
            if any(cells):
                lines.append("\t".join(cells))

    txt_path.parent.mkdir(parents=True, exist_ok=True)
    txt_path.write_text("\n".join(lines), encoding="utf-8")


if __name__ == "__main__":
    src = Path(r"d:\Downloads\Feature and bussiness rule.docx")
    dst = Path(r"d:\Downloads\Feature_and_business_rule.extracted.txt")
    extract_docx_to_txt(src, dst)
    print(f"Wrote: {dst}")

