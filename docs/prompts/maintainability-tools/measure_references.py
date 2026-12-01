"""Conta os arquivos que citam cada símbolo e os hotspots do histórico do Git.

Uso:
    python measure_references.py <raiz-app-dotnet> <simbolo> [<simbolo> ...]
    python measure_references.py <raiz-app-dotnet> --hotspots [--top N]

Para cada símbolo (palavra inteira), lista quantos arquivos .cs o citam em src/, tests/ e samples/,
e quais são os de src/. Serve para simular cenários de mudança: quantos arquivos um ajuste toca.
Com --hotspots, conta em quantos commits cada arquivo de src/ mudou (Tornhill, Software Design X-Rays).
Ignora bin/ e obj/.
"""
import collections
import os
import re
import subprocess
import sys


def cs_files(base):
    for folder, dirs, files in os.walk(base):
        dirs[:] = [d for d in dirs if d not in ("bin", "obj")]
        for f in files:
            if f.endswith(".cs"):
                yield os.path.join(folder, f)


def references(root, symbol):
    pattern = re.compile(r"\b" + re.escape(symbol) + r"\b")
    found = collections.defaultdict(list)
    for area in ("src", "tests", "samples"):
        for path in cs_files(os.path.join(root, area)):
            if pattern.search(open(path, encoding="utf-8-sig").read()):
                found[area].append(os.path.relpath(path, root).replace("\\", "/"))
    return found


def hotspots(root, top):
    out = subprocess.run(
        ["git", "-C", root, "log", "--format=", "--name-only", "--", "src"],
        capture_output=True, text=True, encoding="utf-8", check=True,
    ).stdout
    counts = collections.Counter(line for line in out.splitlines() if line.endswith(".cs"))
    print(f"Arquivos de src/ com histórico: {len(counts)}")
    for path, n in counts.most_common(top):
        print(f"  {n:>2} commits  {path}")


def main():
    root = sys.argv[1]
    if "--hotspots" in sys.argv:
        top = int(sys.argv[sys.argv.index("--top") + 1]) if "--top" in sys.argv else 15
        hotspots(root, top)
        return
    for symbol in sys.argv[2:]:
        found = references(root, symbol)
        print(f"{symbol}: src {len(found['src'])} · tests {len(found['tests'])} · samples {len(found['samples'])}")
        for path in found["src"]:
            print(f"    {path}")


if __name__ == "__main__":
    main()
