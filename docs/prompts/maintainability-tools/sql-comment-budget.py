"""Mede o orçamento de comentário dos scripts SQL (repertório BKS K-75 e K-76).

Uso: python -I sql-comment-budget.py <pasta-dos-scripts>

Para cada arquivo .sql: blocos de comentário de linha (linhas seguidas que começam com --), o
maior bloco, blocos acima de 2 e de 5 linhas, e as linhas com marca de severidade, ponteiro para
outro documento ou código de spec. Não lê o texto de COMMENT ON, que é contrato no catálogo.
"""
import pathlib
import re
import sys

SEVERITY = ("\U0001F534", "⚠", "\U0001F7E1", "✅", "\U0001F4CC")
POINTER = re.compile(r"\bver\s+(o\s+|a\s+)?(ARCHITECTURE|README|ADR|FEAT|TASK)", re.IGNORECASE)
SPEC_CODE = re.compile(r"\b(ADR|TASK|FEAT|CA|RF|RNF)-\d+|\bregra\s+\d+\b", re.IGNORECASE)


def blocks(lines):
    current = []
    for number, line in enumerate(lines, 1):
        if line.strip().startswith("--"):
            current.append((number, line.strip()))
        elif current:
            yield current
            current = []
    if current:
        yield current


def main(root):
    sys.stdout.reconfigure(encoding="utf-8")
    base = pathlib.Path(root)
    print("arquivo | blocos | maior | >2 linhas | >5 linhas | severidade | ponteiro | código de spec")
    totals = [0, 0, 0, 0, 0, 0, 0]
    for path in sorted(base.rglob("*.sql")):
        lines = path.read_text(encoding="utf-8").splitlines()
        found = list(blocks(lines))
        largest = max((len(b) for b in found), default=0)
        over2 = [b[0][0] for b in found if len(b) > 2]
        over5 = [b[0][0] for b in found if len(b) > 5]
        text = [(n, t) for b in found for n, t in b]
        severity = [n for n, t in text if any(mark in t for mark in SEVERITY)]
        pointer = [n for n, t in text if POINTER.search(t)]
        spec = [n for n, t in text if SPEC_CODE.search(t)]
        rel = path.relative_to(base).as_posix()
        print(f"{rel} | {len(found)} | {largest} | {over2 or 0} | {over5 or 0} | "
              f"{severity or 0} | {pointer or 0} | {spec or 0}")
        for i, value in enumerate((len(found), largest, len(over2), len(over5),
                                   len(severity), len(pointer), len(spec))):
            totals[i] = max(totals[i], value) if i == 1 else totals[i] + value
    print(f"TOTAL | {totals[0]} | {totals[1]} | {totals[2]} | {totals[3]} | "
          f"{totals[4]} | {totals[5]} | {totals[6]}")


if __name__ == "__main__":
    main(sys.argv[1])
