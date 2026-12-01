"""Sinais do repertório BKS 1.0.0 no código da API de exemplo.

Uso: python -I sample-api-repertorio-signals.py <raiz-da-api> [arquivo-de-teste ...]

Procura, por expressão regular, o sinal "contra" de cada item do repertório que se mede por busca.
Imprime arquivo:linha de cada ocorrência e nunca o conteúdo de linha com literal de senha.
"""
import os
import re
import sys
from collections import defaultdict

SECRET_NAMES = r"(Password|Secret|Token|ApiKey|Credential)"

CS_RULES = {
    "K-13 dispatcher": r"\b(IMediator|ISender|MediatR)\b",
    "K-43 bloqueio síncrono": r"\.Result\b(?!\s*\.)|\.Wait\(\)|GetAwaiter\(\)\.GetResult\(\)|async\s+void",
    "K-44 fire-and-forget": r"Task\.Run\(|^\s*_\s*=\s*\w+.*Async\(",
    "K-61 Activity à mão": r"StartActivity\(|new\s+Activity\(",
    "K-62 Console": r"\bConsole\.",
    "K-72 relógio do sistema": r"DateTime(Offset)?\.(Utc)?Now|Task\.Delay\(",
    "K-84 dynamic/object": r"\bdynamic\b|\(object\b|\bobject\s+\w+\s*[,)=]",
    "K-84 tipo anônimo na borda": r"new\s*\{",
    "K-86 IActionResult": r"\bIActionResult\b",
    "K-90 #region": r"#region",
}
SPEC_CODE = r"\b(ADR-\d+|TASK-\d+|FEAT-[\w-]+|CA-\d+|RF-?\d+)\b"
SEVERITY = "[\U0001F534⚠\U0001F7E1✅\U0001F4CC]"


def files(root, ext):
    for base, dirs, names in os.walk(root):
        dirs[:] = [d for d in dirs if d not in ("bin", "obj", "TestResults")]
        for name in sorted(names):
            if name.endswith(ext):
                yield os.path.join(base, name)


def read(path):
    with open(path, encoding="utf-8-sig") as handle:
        return handle.read().splitlines()


def comment_blocks(lines, marker):
    block, start = 0, 0
    for number, line in enumerate(lines + [""], 1):
        if line.strip().startswith(marker):
            if block == 0:
                start = number
            block += 1
            continue
        if block > 5:
            yield start, block
        block = 0


def scan_csharp(root, hits, tests):
    for path in files(root, ".cs"):
        rel = os.path.relpath(path, root)
        lines = read(path)
        for number, line in enumerate(lines, 1):
            for rule, pattern in CS_RULES.items():
                if re.search(pattern, line):
                    hits[rule].append(f"{rel}:{number}")
            if re.search(r"\brecord\b", line) and re.search(r"\b\w*" + SECRET_NAMES + r"\b", line):
                hits["K-83 record com segredo"].append(f"{rel}:{number}")
            stripped = line.strip()
            if stripped.startswith("//") and (re.search(SPEC_CODE, line) or re.search(SEVERITY, line)):
                hits["K-76 código de spec ou marca em comentário"].append(f"{rel}:{number}")
            match = re.match(r"\s*namespace\s+([\w.]+)", line)
            if match and not tests:
                folder = os.path.dirname(rel).replace(os.sep, ".")
                if not match.group(1).endswith(folder):
                    hits["K-80 namespace fora da pasta"].append(f"{rel}:{number}")
            if re.search(r"\.Length\s*==\s*0\s*\?\s*null\s*:", line):
                hits["K-09 leitura 'vazio vira nulo'"].append(f"{rel}:{number}")
        for start, size in comment_blocks(lines, "//"):
            hits["K-76 bloco de comentário > 5 linhas"].append(f"{rel}:{start} ({size} linhas)")
        if tests and not any("[Trait(" in line for line in lines):
            hits["K-68 classe de integração sem Trait"].append(rel)


def scan_sql(root, hits):
    defaults = {}
    for path in files(root, ".sql"):
        rel = os.path.relpath(path, root)
        lines = read(path)
        table = None
        for number, line in enumerate(lines, 1):
            create = re.match(r"\s*CREATE TABLE IF NOT EXISTS\s+([\w.]+)", line, re.I)
            if create:
                table = create.group(1)
                body = "\n".join(lines[number:number + 30]).split(");")[0]
                if "tenant_id" not in body:
                    hits["K-37 tabela sem tenant_id"].append(f"{rel}:{number}")
                if not re.search(r"\bCHECK\b", body, re.I) and re.search(r"\bboolean\b", body, re.I):
                    hits["K-38 tabela com coluna de decisão e sem CHECK"].append(f"{rel}:{number}")
            column = re.match(r"\s*(\w+)\s+boolean\b.*\bDEFAULT\b", line, re.I)
            if column and table:
                defaults.setdefault(table, []).append(column.group(1))
                hits["K-38 coluna de decisão com DEFAULT"].append(f"{rel}:{number}")
            if re.search(r"\bnow\(\)|current_timestamp", line, re.I):
                hits["K-39 now() em PostgreSQL"].append(f"{rel}:{number}")
            if re.search(r"=\s*crypt\(|crypt\([^)]*\)\s*=", line, re.I):
                hits["K-57 hash comparado com ="].append(f"{rel}:{number}")
            if re.search(r"\b(real|double precision|float)\b", line, re.I):
                hits["K-36 ponto flutuante"].append(f"{rel}:{number}")
            if line.strip().startswith("--") and re.search(SPEC_CODE, line):
                hits["K-76 código de spec ou marca em comentário"].append(f"{rel}:{number}")
        for start, size in comment_blocks(lines, "--"):
            hits["K-76 bloco de comentário > 5 linhas"].append(f"{rel}:{start} ({size} linhas)")
    for path in files(root, ".sql"):
        rel = os.path.relpath(path, root)
        text = "\n".join(read(path))
        for match in re.finditer(r"INSERT INTO\s+([\w.]+)\s*\(([^)]*)\)", text, re.I):
            for column in defaults.get(match.group(1), []):
                if column not in match.group(2):
                    number = text[:match.start()].count("\n") + 1
                    hits["K-38 INSERT que deixa a decisão ao DEFAULT"].append(f"{rel}:{number} ({column})")


def scan_docs(root, hits):
    for name in ("README.md", "ARCHITECTURE.md"):
        if not os.path.exists(os.path.join(root, name)):
            hits["K-77 documento ausente na raiz"].append(name)
    readme = os.path.join(root, "README.md")
    if os.path.exists(readme):
        for number, line in enumerate(read(readme), 1):
            if re.search(SPEC_CODE, line):
                hits["K-77 ADR ou spec no corpo do README"].append(f"README.md:{number}")
            if re.search(r"\b(passa a|antes era|deixou de|agora)\b", line, re.I):
                hits["K-78 histórico no README"].append(f"README.md:{number}")


def main():
    root = sys.argv[1]
    hits = defaultdict(list)
    scan_csharp(root, hits, tests=False)
    scan_sql(os.path.join(root, "sql"), hits)
    scan_docs(root, hits)
    for test in sys.argv[2:]:
        scan_csharp(os.path.dirname(test), hits_for := defaultdict(list), tests=True)
        name = os.path.basename(test)
        for rule, places in hits_for.items():
            hits[f"{rule} (testes)"].extend(place for place in places if place.startswith(name))
    sys.stdout.reconfigure(encoding="utf-8")
    for rule in sorted(rule for rule in hits if hits[rule]):
        print(f"{rule}: {len(hits[rule])}")
        for place in hits[rule]:
            print(f"  {place}")


if __name__ == "__main__":
    main()
