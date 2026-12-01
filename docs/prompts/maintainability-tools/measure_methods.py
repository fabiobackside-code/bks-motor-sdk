"""Mede cada método de um projeto C#: linhas, parâmetros, pontos de decisão e aninhamento.

Uso:
    python measure_methods.py <raiz-do-projeto-csharp> [--top N] [--csv saida.csv]

Régua (repetir igual na execução seguinte):
- linhas: da linha da assinatura até a linha que fecha o corpo, contando linhas em branco internas;
- parâmetros: vírgulas de primeiro nível dentro dos parênteses da assinatura;
- pontos de decisão (aproximação da complexidade ciclomática, McCabe): if, for, foreach, while,
  case, catch, when, &&, ||, ?? , ternário " ? " e braço de switch expression (" => " dentro de switch);
- aninhamento: profundidade máxima de chaves dentro do corpo, menos a do próprio corpo.
Ignora bin/ e obj/. Lambdas e funções locais contam dentro do método que as contém.
"""
import csv
import os
import re
import sys

MEMBER = re.compile(
    r"^\s*(?:\[[^\]]*\]\s*)*"
    r"(?:(?:public|private|protected|internal|static|async|override|virtual|abstract|sealed|new|extern|partial)\s+)+"
    r"(?!class\b|record\b|struct\b|interface\b|enum\b|delegate\b|const\b|event\b)"
    r"[\w<>\[\],.?()\s]*?\b(?P<name>\w+)\s*(?:<[^>]*>)?\s*\("
)
TYPE_DECL = re.compile(r"\b(class|record|struct|interface|enum|delegate)\s+\w+")
DECISION = re.compile(r"\b(if|for|foreach|while|case|catch|when)\b|&&|\|\||\?\?(?!=)|\s\?\s")


def strip_noise(text):
    """Troca strings, chars e comentários por espaços, preservando as quebras de linha."""
    out = []
    i, n = 0, len(text)
    while i < n:
        c = text[i]
        if text.startswith("//", i):
            j = text.find("\n", i)
            j = n if j < 0 else j
            out.append(" " * (j - i)); i = j; continue
        if text.startswith("/*", i):
            j = text.find("*/", i + 2); j = n if j < 0 else j + 2
            out.append(re.sub(r"[^\n]", " ", text[i:j])); i = j; continue
        if text.startswith('"""', i):
            j = text.find('"""', i + 3); j = n if j < 0 else j + 3
            while j < n and text[j] == '"':
                j += 1
            out.append('"' + re.sub(r"[^\n]", " ", text[i + 1:j - 1]) + '"'); i = j; continue
        if c == '"' or (c in "$@" and i + 1 < n and text[i + 1] == '"') or text.startswith('$@"', i) or text.startswith('@$"', i):
            start = i
            verbatim = "@" in text[i:i + 3].split('"')[0]
            i = text.find('"', i) + 1
            while i < n:
                if not verbatim and text[i] == "\\":
                    i += 2; continue
                if text[i] == '"':
                    if verbatim and i + 1 < n and text[i + 1] == '"':
                        i += 2; continue
                    i += 1; break
                i += 1
            out.append('"' + re.sub(r"[^\n]", " ", text[start + 1:i - 1]) + '"'); continue
        if c == "'" and i + 2 < n:
            j = i + 1
            if text[j] == "\\":
                j += 1
            k = text.find("'", j + 1)
            if 0 < k - i <= 8:
                out.append("' '"); out.append(" " * (k - i - 2)); i = k + 1; continue
        out.append(c); i += 1
    return "".join(out)


def close_paren(text, start):
    depth = 0
    for k in range(start, len(text)):
        if text[k] == "(":
            depth += 1
        elif text[k] == ")":
            depth -= 1
            if depth == 0:
                return k
    return -1


def count_params(inner):
    inner = inner.strip()
    if not inner:
        return 0
    depth = 0
    commas = 0
    for ch in inner:
        if ch in "<([{":
            depth += 1
        elif ch in ">)]}":
            depth -= 1
        elif ch == "," and depth == 0:
            commas += 1
    return commas + 1


def body_end(text, pos):
    """Devolve (fim, tipo) do corpo que começa depois de pos: bloco {...} ou expressão => ...;"""
    k = pos
    while k < len(text) and text[k] in " \t\r\n":
        k += 1
    # cláusulas where, base(...) e this(...) entre a assinatura e o corpo
    while True:
        m = re.match(r"(where\s+[^{=;]+|:\s*(?:base|this)\s*)", text[k:])
        if not m:
            break
        k += m.end()
        if text[k - 1:k] == "(" or text[k:k + 1] == "(":
            k = close_paren(text, text.find("(", k - 1)) + 1
        while k < len(text) and text[k] in " \t\r\n":
            k += 1
    if text.startswith("=>", k):
        depth = 0
        for j in range(k, len(text)):
            ch = text[j]
            if ch in "({[":
                depth += 1
            elif ch in ")}]":
                depth -= 1
            elif ch == ";" and depth == 0:
                return j, "expr", k
        return -1, None, k
    if k < len(text) and text[k] == "{":
        depth = 0
        for j in range(k, len(text)):
            if text[j] == "{":
                depth += 1
            elif text[j] == "}":
                depth -= 1
                if depth == 0:
                    return j, "block", k
    return -1, None, k


def nesting(body):
    depth = best = 0
    for ch in body:
        if ch == "{":
            depth += 1; best = max(best, depth)
        elif ch == "}":
            depth -= 1
    return max(best - 1, 0)


def decisions(body):
    count = len(DECISION.findall(body))
    for sw in re.finditer(r"\bswitch\s*\{", body):
        depth, j = 0, sw.end() - 1
        arms = 0
        while j < len(body):
            if body[j] == "{":
                depth += 1
            elif body[j] == "}":
                depth -= 1
                if depth == 0:
                    break
            elif body.startswith("=>", j) and depth == 1:
                arms += 1
            j += 1
        count += max(arms - 1, 0)
    return count


def measure_file(path, rel):
    raw = open(path, encoding="utf-8-sig").read()
    text = strip_noise(raw)
    lines_at = [0]
    for idx, ch in enumerate(text):
        if ch == "\n":
            lines_at.append(idx + 1)

    def line_of(pos):
        lo, hi = 0, len(lines_at) - 1
        while lo < hi:
            mid = (lo + hi + 1) // 2
            if lines_at[mid] <= pos:
                lo = mid
            else:
                hi = mid - 1
        return lo + 1

    results = []
    pos = 0
    for line_start in lines_at:
        segment = text[line_start:text.find("\n", line_start) if text.find("\n", line_start) >= 0 else len(text)]
        m = MEMBER.match(segment)
        if not m or line_start < pos:
            continue
        name = m.group("name")
        if TYPE_DECL.search(segment[:m.end()]):
            continue
        if name in ("if", "for", "foreach", "while", "switch", "using", "catch", "return", "new", "nameof", "typeof"):
            continue
        open_at = line_start + m.end() - 1
        close_at = close_paren(text, open_at)
        if close_at < 0:
            continue
        end, kind, body_start = body_end(text, close_at + 1)
        if end < 0:
            continue
        body = text[body_start:end + 1]
        first, last = line_of(line_start), line_of(end)
        results.append({
            "file": rel,
            "member": name,
            "line": first,
            "lines": last - first + 1,
            "params": count_params(text[open_at + 1:close_at]),
            "decisions": decisions(body),
            "nesting": nesting(body) if kind == "block" else 0,
        })
        pos = end
    return results


def main():
    if len(sys.argv) < 2:
        print(__doc__); sys.exit(1)
    root = sys.argv[1]
    top = int(sys.argv[sys.argv.index("--top") + 1]) if "--top" in sys.argv else 15
    out_csv = sys.argv[sys.argv.index("--csv") + 1] if "--csv" in sys.argv else None
    rows = []
    for folder, dirs, files in os.walk(root):
        dirs[:] = [d for d in dirs if d not in ("bin", "obj")]
        for f in files:
            if f.endswith(".cs"):
                full = os.path.join(folder, f)
                rows.extend(measure_file(full, os.path.relpath(full, root).replace("\\", "/")))
    rows.sort(key=lambda r: (-r["lines"], r["file"]))
    total = len(rows)

    def share(pred):
        k = sum(1 for r in rows if pred(r))
        return f"{k}/{total} ({100.0 * k / total:.1f}%)" if total else "0/0"

    print(f"Métodos medidos: {total}")
    print(f"Linhas <= 15: {share(lambda r: r['lines'] <= 15)}")
    print(f"Linhas <= 30: {share(lambda r: r['lines'] <= 30)}")
    print(f"Linhas > 30 : {share(lambda r: r['lines'] > 30)}")
    print(f"Linhas > 60 : {share(lambda r: r['lines'] > 60)}")
    print(f"Parâmetros <= 4: {share(lambda r: r['params'] <= 4)}")
    print(f"Decisões <= 4: {share(lambda r: r['decisions'] <= 4)}")
    print(f"Aninhamento <= 1: {share(lambda r: r['nesting'] <= 1)}")
    print(f"Método 5 completo (<=15 linhas, <=4 decisões, <=4 parâmetros): "
          f"{share(lambda r: r['lines'] <= 15 and r['decisions'] <= 4 and r['params'] <= 4)}")
    print(f"Máximo de linhas: {max((r['lines'] for r in rows), default=0)}")
    print(f"Máximo de parâmetros: {max((r['params'] for r in rows), default=0)}")
    print(f"Máximo de decisões: {max((r['decisions'] for r in rows), default=0)}")
    print()
    print(f"Top {top} por linhas:")
    for r in rows[:top]:
        print(f"  {r['lines']:>3} lin  {r['params']} par  {r['decisions']:>2} dec  {r['nesting']} ani  {r['file']}:{r['line']} {r['member']}")
    print()
    print(f"Top {top} por decisões:")
    for r in sorted(rows, key=lambda r: -r["decisions"])[:top]:
        print(f"  {r['decisions']:>2} dec  {r['lines']:>3} lin  {r['file']}:{r['line']} {r['member']}")
    print()
    print("Acima de 4 parâmetros:")
    for r in sorted(rows, key=lambda r: -r["params"]):
        if r["params"] > 4:
            print(f"  {r['params']} par  {r['file']}:{r['line']} {r['member']}")
    if out_csv:
        with open(out_csv, "w", newline="", encoding="utf-8") as handle:
            writer = csv.DictWriter(handle, fieldnames=list(rows[0].keys()))
            writer.writeheader(); writer.writerows(rows)


if __name__ == "__main__":
    main()
