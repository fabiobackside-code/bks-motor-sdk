# Mede o sql/ da API de exemplo: linhas, distância de cada spt ao template normativo, ramos IF, blocos de
# exceção, idempotência dos scripts, cabeçalho e COMMENT ON, e a faixa dos códigos de erro.
# Uso: python -I sample-api-sql-metrics.py <pasta sql/ da API> <spt_template.sql>
import difflib
import pathlib
import re
import sys

folder = pathlib.Path(sys.argv[1])
template = pathlib.Path(sys.argv[2]).read_text(encoding="utf-8").splitlines()

def strip(lines):
    return [l.strip() for l in lines if l.strip() and not l.strip().startswith("--")]

tpl = strip(template)
RANGE = {"wallet": (62100, 62199), "gym": (62200, 62299), "clinic": (62300, 62399)}

print("script;linhas;cabecalho;objetos_criados;idempotente;comment_on")
for f in sorted(folder.glob("*.sql")):
    text = f.read_text(encoding="utf-8")
    lines = text.splitlines()
    header = lines[0].startswith("--") if lines else False
    creates = re.findall(r"CREATE\s+(?:OR\s+REPLACE\s+)?(PROCEDURE|TABLE|SCHEMA|EXTENSION)\s+(?:IF\s+NOT\s+EXISTS\s+)?([\w.]+)", text, re.I)
    # O INSERT dentro da spt é a gravação de negócio, não um passo de deploy.
    inserts = 0 if "spt_" in f.name else len(re.findall(r"\bINSERT\s+INTO\b", text, re.I))
    guarded = (len(re.findall(r"ON\s+CONFLICT", text, re.I)) + len(re.findall(r"WHERE\s+NOT\s+EXISTS|WHERE\s+\(SELECT\s+count", text, re.I)))
    plain_create = len(re.findall(r"CREATE\s+(TABLE|SCHEMA|EXTENSION)\s+(?!IF\s+NOT\s+EXISTS)", text, re.I))
    idem = "sim" if plain_create == 0 and guarded >= inserts else f"nao ({plain_create} CREATE sem guarda, {inserts - guarded} INSERT sem guarda)"
    comments = len(re.findall(r"COMMENT\s+ON", text, re.I))
    objs = ", ".join(f"{k.lower()} {n}" for k, n in creates) or "-"
    print(f"{f.name};{len(lines)};{'sim' if header else 'nao'};{objs};{idem};{comments}")

print("\nspt;linhas;linhas_iguais_ao_template;linhas_proprias;pct_template;IF;EXCEPTION;profundidade_max_IF;parametros;codigos;fora_da_faixa")
for f in sorted(folder.glob("*spt_*.sql")):
    text = f.read_text(encoding="utf-8")
    body = strip(text.splitlines())
    sm = difflib.SequenceMatcher(a=tpl, b=body, autojunk=False)
    same = sum(b.size for b in sm.get_matching_blocks())
    ifs = len(re.findall(r"^\s*IF\b", text, re.M))
    exc = len(re.findall(r"^\s*EXCEPTION\b", text, re.M))
    depth = maxd = 0
    for line in text.splitlines():
        s = line.strip()
        if re.match(r"IF\b", s) and not s.startswith("IF NOT EXISTS ("):
            depth += 1
            maxd = max(maxd, depth)
        if s.startswith("END IF"):
            depth -= 1
    sig = re.search(r"PROCEDURE\s+[\w.]+\((.*?)\)\s*LANGUAGE", text, re.S)
    params = len([p for p in sig.group(1).split(",") if p.strip()]) if sig else 0
    schema = re.search(r"PROCEDURE\s+(\w+)\.", text).group(1)
    codes = sorted({int(c) for c in re.findall(r"'code',\s*(\d+)", text)})
    business = [c for c in codes if 60000 <= c < 70000]
    lo, hi = RANGE.get(schema, (0, 0))
    out = [c for c in business if not lo <= c <= hi]
    print(f"{f.name};{len(text.splitlines())};{same};{len(body) - same};{100 * same / len(body):.0f}%;{ifs};{exc};{maxd};{params};{codes};{out or '-'}")

print("\nspt;recusa_business;bloco;saida (RETURN ou RAISE)")
for f in sorted(folder.glob("*spt_*.sql")):
    lines = f.read_text(encoding="utf-8").splitlines()
    block = "-"
    for i, line in enumerate(lines):
        m = re.search(r"\[bloco\]\s*(.+)$", line)
        if m:
            block = m.group(1).strip()
        code = re.search(r"p_status := (6\d{4});", line)
        if not code:
            continue
        exit_kind = "-"
        for nxt in lines[i + 1: i + 8]:
            if re.search(r"^\s*RETURN;", nxt):
                exit_kind = "RETURN"
                break
            if re.search(r"^\s*RAISE;", nxt):
                exit_kind = "RAISE"
                break
        print(f"{f.name};{code.group(1)};{block};{exit_kind}")

print("\nliterais com cara de segredo (só a contagem, nunca o valor)")
for f in sorted(folder.glob("*.sql")):
    hits = len(re.findall(r"crypt\('[^']+'", f.read_text(encoding="utf-8")))
    if hits:
        print(f"{f.name};{hits} senha(s) de exemplo em claro dentro de crypt()")
