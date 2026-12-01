"""Métricas estáticas dos scripts SQL do motor (app/sql/postgresql), para o parecer de manutenibilidade.

Uso: python -I sql-metrics.py <raiz app/sql/postgresql>
Saída: uma tabela por rotina (linhas, corpo, parâmetros, pontos de decisão, literais de estado,
RAISE, COMMENT ON), uma por script (objetos, construção de idempotência) e a duplicação
template x samples.
"""
import difflib
import pathlib
import re
import sys

ROOT = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else "app/sql/postgresql")

ROUTINE = re.compile(r"CREATE\s+OR\s+REPLACE\s+(PROCEDURE|FUNCTION)\s+([\w.]+)\s*\(", re.I)
# Pontos de decisão: IF, ELSIF e WHEN (o END IF não conta; CASE conta pelos WHEN).
DECISION = re.compile(r"(?<!END )\b(IF|ELSIF|WHEN)\b(?!\s+NOT\s+EXISTS)", re.I)
CREATE_OBJ = re.compile(r"\bCREATE\s+(?:OR\s+REPLACE\s+|UNIQUE\s+)?(SCHEMA|TABLE|SEQUENCE|INDEX|PROCEDURE|FUNCTION)\b", re.I)
IDEMP = {
    "IF NOT EXISTS": re.compile(r"IF\s+NOT\s+EXISTS", re.I),
    "CREATE OR REPLACE": re.compile(r"CREATE\s+OR\s+REPLACE", re.I),
    "ON CONFLICT": re.compile(r"ON\s+CONFLICT", re.I),
    "DROP IF EXISTS": re.compile(r"DROP\s+\w+\s+IF\s+EXISTS", re.I),
}
# Literais numéricos soltos em comparação ou atribuição de estado/action (ex.: "IN (2, 3)", "= 1", "2::smallint").
STATE_LITERAL = re.compile(r"(?:\bIN\s*\(\s*\d+(?:\s*,\s*\d+)*\s*\)|(?:=|<>|BETWEEN)\s*\d{1,2}\b|\b\d{1,2}::smallint)", re.I)
JSON_ERROR = re.compile(r"jsonb_build_object\(\s*'type'", re.I)


def strip_comments(text: str) -> str:
    return "\n".join(re.sub(r"--.*$", "", line) for line in text.splitlines())


def routines(path: pathlib.Path):
    text = path.read_text(encoding="utf-8")
    for match in ROUTINE.finditer(text):
        kind, name = match.group(1).upper(), match.group(2)
        start = match.start()
        body_open = text.index("$$", start)
        body_close = text.index("$$", body_open + 2)
        header = text[match.end():body_open]
        header = re.split(r"\bRETURNS\b", header, flags=re.I)[0]
        params_block = header[: header.rfind(")")]
        params = [p for p in re.split(r",\s*\n", params_block) if p.strip()]
        inout = sum(1 for p in params if re.match(r"\s*INOUT\b", p, re.I))
        body = text[body_open + 2:body_close]
        code = strip_comments(body)
        body_lines = [l for l in code.splitlines() if l.strip()]
        total_lines = text[start:body_close].count("\n") + 1
        yield {
            "file": path.relative_to(ROOT).as_posix(),
            "kind": kind,
            "name": name,
            "lines": total_lines,
            "body": len(body_lines),
            "params": len(params),
            "inout": inout,
            "decisions": len(DECISION.findall(code)),
            "state_literals": len(STATE_LITERAL.findall(code)),
            "raise": len(re.findall(r"\bRAISE\s+EXCEPTION\b", code, re.I)),
            "json_error": len(JSON_ERROR.findall(code)),
            "comment_on": bool(re.search(rf"COMMENT\s+ON\s+{kind}\s+{re.escape(name)}\b", text, re.I)),
        }


def main() -> None:
    files = sorted(p for p in ROOT.rglob("*.sql"))
    print("## Rotinas")
    print("arquivo | tipo | nome | linhas | corpo (sem branco/comentário) | parâmetros | INOUT | decisões | literais de estado | RAISE | erro jsonb montado | COMMENT ON")
    for path in files:
        for r in routines(path):
            print(" | ".join(str(r[k]) for k in ("file", "kind", "name", "lines", "body", "params", "inout",
                                                   "decisions", "state_literals", "raise", "json_error", "comment_on")))

    print("\n## Scripts")
    print("arquivo | linhas | objetos criados | " + " | ".join(IDEMP) + " | COMMENT ON")
    for path in files:
        text = path.read_text(encoding="utf-8")
        objs = CREATE_OBJ.findall(text)
        idem = [str(len(rx.findall(text))) for rx in IDEMP.values()]
        comments = len(re.findall(r"\bCOMMENT\s+ON\b", text, re.I))
        print(f"{path.relative_to(ROOT).as_posix()} | {text.count(chr(10)) + 1} | {len(objs)} ({', '.join(o.upper() for o in objs)}) | " + " | ".join(idem) + f" | {comments}")

    print("\n## Template x samples (linhas iguais ao template, após normalizar espaços)")
    template = (ROOT / "templates" / "spt_template.sql").read_text(encoding="utf-8").splitlines()
    norm = lambda lines: [re.sub(r"\s+", " ", l).strip() for l in lines if l.strip()]
    t = norm(template)
    for sample in sorted((ROOT / "samples").glob("9[1-9]*-spt_*.sql")):
        s = norm(sample.read_text(encoding="utf-8").splitlines())
        matcher = difflib.SequenceMatcher(a=t, b=s, autojunk=False)
        same = sum(b.size for b in matcher.get_matching_blocks())
        print(f"{sample.name}: {same} de {len(s)} linhas não vazias iguais ao template ({same * 100 // len(s)}%)")


if __name__ == "__main__":
    main()
