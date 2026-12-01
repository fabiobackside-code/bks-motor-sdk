# Mede a parte C# da API de exemplo: linhas por arquivo, métodos (linhas, parâmetros, pontos de decisão),
# arquivos por transação, envelopes e executores repetidos.
# Uso: python -I sample-api-csharp-metrics.py <raiz da API de exemplo>
import hashlib
import pathlib
import re
import sys

root = pathlib.Path(sys.argv[1])
files = sorted(p for p in root.rglob("*.cs") if not ({"bin", "obj"} & set(p.parts)))

DECISION = re.compile(r"\b(if|else if|case|while|for|foreach|catch)\b|\?\?|\s\?\s|&&|\|\|")
SIGNATURE = re.compile(
    r"^\s*(public|private|protected|internal)[^=;{]*?\s(\w+)(<[^>]*>)?\s*\(", re.M)

def split_params(text):
    depth, cur, out = 0, "", []
    for ch in text:
        if ch in "<([":
            depth += 1
        elif ch in ">)]":
            depth -= 1
        if ch == "," and depth == 0:
            out.append(cur)
            cur = ""
        else:
            cur += ch
    if cur.strip():
        out.append(cur)
    return [p for p in out if p.strip()]

def methods(src):
    lines = src.splitlines()
    result = []
    for m in SIGNATURE.finditer(src):
        name = m.group(2)
        if name in {"class", "record", "enum", "interface"}:
            continue
        start = src[: m.start()].count("\n")
        open_at = m.end() - 1
        depth, i = 0, open_at
        while i < len(src):
            if src[i] == "(":
                depth += 1
            elif src[i] == ")":
                depth -= 1
                if depth == 0:
                    break
            i += 1
        params = split_params(src[open_at + 1: i])
        j = i + 1
        while j < len(src) and src[j] in " \r\n\t":
            j += 1
        if src.startswith("=>", j):
            k = src.find(";", j)
            depth = 0
            k = j
            while k < len(src):
                c = src[k]
                if c in "({[":
                    depth += 1
                elif c in ")}]":
                    depth -= 1
                elif c == ";" and depth <= 0:
                    break
                k += 1
            end = src[:k].count("\n")
        elif j < len(src) and src[j] == "{":
            depth, k = 0, j
            while k < len(src):
                if src[k] == "{":
                    depth += 1
                elif src[k] == "}":
                    depth -= 1
                    if depth == 0:
                        break
                k += 1
            end = src[:k].count("\n")
        else:
            continue
        body = "\n".join(lines[start: end + 1])
        decisions = len(DECISION.findall(re.sub(r'"[^"]*"', '""', body)))
        result.append((name, end - start + 1, len(params), decisions))
    return result

print("arquivo;linhas")
total = 0
for f in files:
    n = len(f.read_text(encoding="utf-8").splitlines())
    total += n
    print(f"{f.relative_to(root).as_posix()};{n}")
print(f"TOTAL C#;{total} linhas em {len(files)} arquivos")

print("\narquivo;metodo;linhas;parametros;pontos_de_decisao")
all_methods = []
for f in files:
    for name, n, p, d in methods(f.read_text(encoding="utf-8")):
        all_methods.append((n, p, d))
        print(f"{f.relative_to(root).as_posix()};{name};{n};{p};{d}")
if all_methods:
    print(f"\nmetodos: {len(all_methods)}; maior: {max(m[0] for m in all_methods)} linhas; "
          f"<=15 linhas: {sum(1 for m in all_methods if m[0] <= 15)}; "
          f"<=4 parametros: {sum(1 for m in all_methods if m[1] <= 4)}; "
          f"<=4 decisoes: {sum(1 for m in all_methods if m[2] <= 4)}; "
          f"mais parametros: {max(m[1] for m in all_methods)}")

print("\nforma normalizada (nomes de tipo trocados por X);arquivos")
groups = {}
for f in files:
    if not re.search(r"(Envelope|Executor)\.cs$", f.name):
        continue
    src = f.read_text(encoding="utf-8")
    norm = re.sub(r"\b(?:[A-Z]\w*?)?(Envelope|Executor|Input|Check|Balance|Created|Workout|Schedule)\b", "X", src)
    norm = re.sub(r"namespace [\w.]+;", "namespace N;", norm)
    norm = re.sub(r"/// <summary>.*?</summary>", "///", norm)
    key = hashlib.sha1(norm.encode()).hexdigest()[:8]
    groups.setdefault(key, []).append(f.name)
for key, names in sorted(groups.items(), key=lambda kv: -len(kv[1])):
    print(f"{key};{len(names)};{', '.join(names)}")

print("\npasta;transacoes;arquivos de tipo por transacao")
for folder in ("Wallet", "Gym", "Clinic"):
    cs = [p for p in (root / folder).glob("*.cs") if not p.name.endswith("Module.cs")]
    tx = [p for p in cs if p.name.endswith("Executor.cs")]
    print(f"{folder};{len(tx)};{len(cs) / max(len(tx), 1):.1f}")
