"""Mede a superfície pública e as dependências de um componente C#.

Uso:
    python measure_surface.py <raiz-do-projeto-csharp> [<lista-aprovada.publicapi.txt>]

Mede:
- tipos de topo por visibilidade (public / internal) e por pasta;
- tipos públicos genéricos e a aridade de cada um;
- interfaces públicas e o número de membros de cada uma;
- membros da lista aprovada por prefixo (T:, M:, P:, F:), quando ela é informada;
- namespaces importados (using) por pasta de primeiro e segundo nível;
- construções fora do repertório da persona (stacks/dotnet.md): reflexão, 'object' em assinatura,
  bloqueio síncrono sobre assíncrono, captura genérica de Exception, Interlocked, variância explícita.
Ignora bin/ e obj/. Contagem por expressão regular sobre o texto: é medida, não análise semântica.
"""
import collections
import os
import re
import sys

TYPE = re.compile(
    r"^\s*(?P<vis>public|internal)?\s*(?:(?:sealed|abstract|static|readonly|partial|file)\s+)*"
    r"(?P<kind>class|record struct|record|struct|interface|enum|delegate)\s+"
    r"(?:(?<=delegate )[^\s(]+\s+)?(?P<name>\w+)(?P<generic><[^>(]*>)?",
    re.M,
)
USING = re.compile(r"^using\s+(?:static\s+)?([\w.]+)\s*;", re.M)
OFF_REPERTOIRE = {
    "reflexão (GetType/typeof(..).Is*/GetGenericTypeDefinition/GetInterfaces/BaseType)":
        re.compile(r"GetGenericTypeDefinition|GetInterfaces\(|\.BaseType\b|IsAssignableFrom|GetTypeInfo\(|\bActivator\."),
    "'object' em assinatura ou campo":
        re.compile(r"\(\s*object\s+\w+|,\s*object\s+\w+|<[^>]*\bobject\b[^>]*>|\bobject\s+\w+\s*[;{=)]"),
    "bloqueio síncrono sobre assíncrono (.GetAwaiter().GetResult() / .Result / .Wait())":
        re.compile(r"GetAwaiter\(\)\.GetResult\(\)|\.Wait\(\)|\.Result\b(?!\s*<)"),
    "captura genérica de Exception":
        re.compile(r"catch\s*\(\s*Exception\b"),
    "concorrência manual (Interlocked/lock/SemaphoreSlim/Channel)":
        re.compile(r"\bInterlocked\.|\block\s*\(|SemaphoreSlim|Channel<"),
    "variância explícita (in/out em parâmetro genérico)":
        re.compile(r"<\s*(?:in|out)\s+\w+"),
    "delegate/Func de ordem superior em assinatura (Func<..., Func/Task>)":
        re.compile(r"Func<[^;]*Task<"),
}


def main():
    root = sys.argv[1]
    approved = sys.argv[2] if len(sys.argv) > 2 else None
    types = []
    usings = collections.defaultdict(collections.Counter)
    off = collections.defaultdict(list)
    for folder, dirs, files in os.walk(root):
        dirs[:] = [d for d in dirs if d not in ("bin", "obj")]
        for f in files:
            if not f.endswith(".cs"):
                continue
            full = os.path.join(folder, f)
            rel = os.path.relpath(full, root).replace("\\", "/")
            text = open(full, encoding="utf-8-sig").read()
            area = "/".join(rel.split("/")[:2]) if rel.count("/") >= 2 else rel.split("/")[0]
            for m in TYPE.finditer(text):
                line_start = text.rfind("\n", 0, m.start()) + 1
                indent = len(text[line_start:m.start()].replace("\n", "")) + (m.group(0).find(m.group("vis") or m.group("kind")))
                if text[line_start:m.start() + len(m.group(0))].lstrip() != m.group(0).lstrip():
                    continue
                nested = text[line_start:line_start + 4] == "    "
                types.append({
                    "file": rel, "area": area, "vis": m.group("vis") or "internal(implícito)",
                    "kind": m.group("kind"), "name": m.group("name"),
                    "arity": (m.group("generic") or "").count(",") + (1 if m.group("generic") else 0),
                    "nested": nested, "line": text.count("\n", 0, m.start()) + 1,
                })
            for u in USING.findall(text):
                usings[area][u] += 1
            for label, pattern in OFF_REPERTOIRE.items():
                for m in pattern.finditer(text):
                    off[label].append(f"{rel}:{text.count(chr(10), 0, m.start()) + 1}")

    top = [t for t in types if not t["nested"]]
    print(f"Tipos de topo: {len(top)}")
    vis = collections.Counter(t["vis"] for t in top)
    for k, v in vis.most_common():
        print(f"  {k}: {v}")
    print()
    print("Tipos públicos por área:")
    by_area = collections.Counter(t["area"] for t in top if t["vis"] == "public")
    for k, v in sorted(by_area.items()):
        print(f"  {k}: {v}")
    print()
    print("Tipos internos por área:")
    by_area = collections.Counter(t["area"] for t in top if t["vis"] != "public")
    for k, v in sorted(by_area.items()):
        print(f"  {k}: {v}")
    print()
    print("Tipos públicos genéricos:")
    for t in top:
        if t["vis"] == "public" and t["arity"]:
            print(f"  {t['name']} aridade {t['arity']}  ({t['file']}:{t['line']})")
    print()
    print("Interfaces públicas e membros:")
    for t in top:
        if t["vis"] == "public" and t["kind"] == "interface":
            text = open(os.path.join(root, t["file"]), encoding="utf-8-sig").read()
            members = len(re.findall(r"^\s+(?!///)[\w<>\[\],.? ]+\s+\w+\s*(?:\(|\{\s*get)", text, re.M))
            print(f"  {t['name']}: {members} membro(s)")
    if approved:
        print()
        lines = [l.strip() for l in open(approved, encoding="utf-8-sig") if l.strip()]
        kinds = collections.Counter(l[:2] for l in lines)
        print(f"Lista aprovada ({os.path.basename(approved)}): {len(lines)} membros")
        for k, v in sorted(kinds.items()):
            print(f"  {k} {v}")
    print()
    print("Namespaces importados por área (só os de fora do System.*):")
    for area in sorted(usings):
        outside = {u: c for u, c in usings[area].items() if not u.startswith("System")}
        print(f"  {area}: " + ", ".join(f"{u}({c})" for u, c in sorted(outside.items())))
    print()
    print("Construções fora do repertório (stacks/dotnet.md):")
    for label in OFF_REPERTOIRE:
        hits = off.get(label, [])
        print(f"  {label}: {len(hits)}")
        for h in hits:
            print(f"      {h}")


if __name__ == "__main__":
    main()
