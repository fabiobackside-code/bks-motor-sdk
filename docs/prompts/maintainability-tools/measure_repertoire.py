"""Mede sinais do repertório BKS 1.0.0 num componente C#, com arquivo e linha.

Uso:
    python measure_repertoire.py <raiz-src> <raiz-testes> <README.md> <ARCHITECTURE.md> [--top N]

Mede, por item do repertório (references/repertorio-bks.md do kit):
- K-43: 'await' contra 'ConfigureAwait(false)'; bloqueio síncrono sobre assíncrono;
- K-44: Task.Run, descarte de tarefa e campo estático mutável;
- K-72: relógio do sistema e Task.Delay em src/;
- K-83: classe concreta sem 'sealed';
- K-05: resolução no contêiner fora do composition root (GetRequiredService, GetService);
- K-85: comparação de texto sem StringComparison;
- K-68: testes com [Trait] e coleções que sobem contêiner;
- K-70: métodos de teste com nome em três partes (Método_Condição_Resultado);
- K-02: interface interna, quantas classes a implementam em src/ e quantos arquivos da suíte a citam;
- K-81: idioma dos comentários em src/ e na suíte, e palavra portuguesa sem acento em comentário;
- K-76: código de spec (ADR, TASK, FEAT) em comentário;
- K-77 e K-78: ADR no corpo do README; expressão de transição no README e no ARCHITECTURE.
Ignora bin/ e obj/. Contagem por expressão regular sobre o texto: é medida, não análise semântica.
"""
import os
import re
import sys

UNACCENTED = re.compile(
    r"\b(nao|transacao|transacoes|excecao|excecoes|sessao|funcao|conexao|codigo|codigos|numero|"
    r"valido|invalido|possivel|tambem|entao|unico|unica|ultimo|padrao|opcao|versao|execucao|"
    r"informacao|validacao|acao|acoes|compensacao|configuracao|descricao|operacao|referencia|"
    r"negocio|responsavel|construcao|saida|ja)\b",
    re.I,
)
PT_HINT = re.compile(r"[áàâãéêíóôõúç]|\b(o|a|os|as|do|da|dos|das|que|não|com|para|uma|um|é)\b", re.I)
EN_HINT = re.compile(r"\b(the|of|and|is|are|with|for|when|an|its|each|from|this|that)\b", re.I)
SPEC_CODE = re.compile(r"\b(ADR|TASK|FEAT|CA|RF|RNF)-\d+")
TRANSITION = re.compile(r"\b(passa a|passou a|passam a|agora|deixou de|deixa de|antes era|ainda não|ainda nao)\b", re.I)

SIGNALS_SRC = {
    "K-43 await": re.compile(r"\bawait\b"),
    "K-43 ConfigureAwait": re.compile(r"ConfigureAwait\("),
    "K-43 bloqueio síncrono": re.compile(r"GetAwaiter\(\)\.GetResult\(\)|\.Result\b|\.Wait\("),
    "K-44 Task.Run ou descarte": re.compile(r"Task\.Run\(|\b_\s*=\s*\w+Async\("),
    "K-44 estático mutável": re.compile(r"\bstatic\s+(?!readonly|class|void|async|bool|string|int|Task|ValueTask|partial|extern|implicit|explicit|operator)[\w<>,\[\]?]+\s+_?\w+\s*(=|;)"),
    "K-72 relógio ou atraso": re.compile(r"DateTime(Offset)?\.(Utc)?Now|Task\.Delay\("),
    "K-83 classe concreta sem sealed": re.compile(r"^\s*(public|internal)\s+(partial\s+)?class\s+\w+", re.M),
    "K-05 resolução no contêiner": re.compile(r"GetRequiredService|GetService<|\.GetService\("),
    "K-85 comparação sem StringComparison": re.compile(
        r"(?<![\w.])(\.StartsWith|\.EndsWith|\.IndexOf|\.Equals)\((?![^)]*StringComparison)[^)]*\)|==\s*\"[^\"]*\"|\"[^\"]*\"\s*=="),
}


def cs_files(root):
    for base, dirs, files in os.walk(root):
        dirs[:] = [d for d in dirs if d not in ("bin", "obj")]
        for name in files:
            if name.endswith(".cs"):
                yield os.path.join(base, name)


def read(path):
    with open(path, encoding="utf-8-sig") as handle:
        return handle.read().splitlines()


def comments(lines):
    for number, line in enumerate(lines, 1):
        match = re.match(r"\s*///?\s?(.*)", line)
        if match and line.strip().startswith("//"):
            text = re.sub(r"<[^>]+>", " ", match.group(1))
            yield number, text


def language(text):
    pt = len(PT_HINT.findall(text))
    en = len(EN_HINT.findall(text))
    if pt == en:
        return "indefinido"
    return "pt" if pt > en else "en"


def scan_src(root, top):
    hits = {name: [] for name in SIGNALS_SRC}
    for path in cs_files(root):
        rel = os.path.relpath(path, root).replace("\\", "/")
        lines = read(path)
        for number, line in enumerate(lines, 1):
            if line.strip().startswith("//"):
                continue
            for name, pattern in SIGNALS_SRC.items():
                if not pattern.search(line):
                    continue
                if name == "K-83 classe concreta sem sealed" and re.search(r"\b(sealed|static|abstract)\b", line):
                    continue
                hits[name].append(f"{rel}:{number}")
    print("## src/: sinais por item")
    for name, found in hits.items():
        shown = ", ".join(found[:top])
        print(f"- {name}: {len(found)}" + (f" — {shown}" if found and "await" not in name else ""))


def scan_comments(root, label, top):
    tally = {"pt": 0, "en": 0, "indefinido": 0}
    unaccented, spec = [], []
    for path in cs_files(root):
        rel = os.path.relpath(path, root).replace("\\", "/")
        for number, text in comments(read(path)):
            if not text.strip():
                continue
            tally[language(text)] += 1
            if UNACCENTED.search(text):
                unaccented.append(f"{rel}:{number} ({UNACCENTED.search(text).group(0)})")
            if SPEC_CODE.search(text):
                spec.append(f"{rel}:{number}")
    total = sum(tally.values()) or 1
    print(f"## {label}: comentários")
    print(f"- linhas de comentário: {sum(tally.values())}; pt {tally['pt']} ({100 * tally['pt'] / total:.1f}%), "
          f"en {tally['en']} ({100 * tally['en'] / total:.1f}%), indefinido {tally['indefinido']}")
    print(f"- K-81 palavra sem acento: {len(unaccented)}" + (f" — {', '.join(unaccented[:top])}" if unaccented else ""))
    print(f"- K-76 código de spec: {len(spec)}" + (f" — {', '.join(spec[:top])}" if spec else ""))


def scan_tests(root, top):
    traits, containers, methods, three_part = [], 0, 0, 0
    test_attr = re.compile(r"^\s*\[(Fact|Theory)\b")
    signature = re.compile(r"^\s*public\s+(async\s+)?[\w<>]+\s+(\w+)\s*\(")
    for path in cs_files(root):
        rel = os.path.relpath(path, root).replace("\\", "/")
        lines = read(path)
        text = "\n".join(lines)
        if re.search(r"\[Collection\(PostgreSqlCollection\.Name\)\]|IClassFixture<PostgreSqlFixture>|PostgreSqlFixture fixture", text):
            containers += 1
        pending = False
        for number, line in enumerate(lines, 1):
            if "[Trait(" in line:
                traits.append(f"{rel}:{number}")
            if test_attr.match(line):
                pending = True
                continue
            match = signature.match(line)
            if pending and match:
                methods += 1
                if len(match.group(2).split("_")) == 3:
                    three_part += 1
                pending = False
    print("## suíte: testes")
    print(f"- K-68 [Trait]: {len(traits)}; arquivos de teste que usam o contêiner PostgreSQL: {containers}")
    share = 100 * three_part / methods if methods else 0
    print(f"- K-70 métodos [Fact]/[Theory]: {methods}; nome em três partes: {three_part} ({share:.1f}%)")


def scan_interfaces(src, tests):
    declared = {}
    for path in cs_files(src):
        rel = os.path.relpath(path, src).replace("\\", "/")
        for number, line in enumerate(read(path), 1):
            match = re.match(r"\s*internal\s+interface\s+(I\w+)", line)
            if match:
                declared[match.group(1)] = f"{rel}:{number}"
    print("## K-02: interfaces internas, implementações em src/ e citações na suíte")
    header = re.compile(r"\b(?:class|record)\s+\w+(?:<[^>]*>)?\s*(?:\((?:[^()]|\([^()]*\))*\))?\s*:\s*([^{;]*)", re.S)
    for name, where in sorted(declared.items()):
        word = re.compile(r"\b" + name + r"\b")
        impl = [os.path.relpath(p, src).replace("\\", "/") for p in cs_files(src)
                if any(word.search(bases) for bases in header.findall("\n".join(read(p))))]
        cited = [p for p in cs_files(tests) if re.search(r"\b" + name + r"\b", "\n".join(read(p)))]
        print(f"- {name} ({where}): implementações {len(impl)} [{', '.join(impl)}]; arquivos da suíte que a citam {len(cited)}")


def scan_docs(readme, architecture, top):
    print("## documentação")
    for label, path in (("README", readme), ("ARCHITECTURE", architecture)):
        lines = read(path)
        spec = [f"{label}:{n}" for n, line in enumerate(lines, 1) if SPEC_CODE.search(line)]
        transition = [f"{label}:{n}" for n, line in enumerate(lines, 1) if TRANSITION.search(line)]
        print(f"- {label}: {len(lines)} linhas; código de spec (ADR/TASK/FEAT) {len(spec)}; "
              f"expressão de transição {len(transition)}" + (f" — {', '.join(transition[:top])}" if transition else ""))


def main(argv):
    top = 8
    if "--top" in argv:
        index = argv.index("--top")
        top = int(argv[index + 1])
        del argv[index:index + 2]
    src, tests, readme, architecture = argv[1:5]
    scan_src(src, top)
    scan_comments(src, "src/", top)
    scan_comments(tests, "suíte", top)
    scan_tests(tests, top)
    scan_interfaces(src, tests)
    scan_docs(readme, architecture, top)


if __name__ == "__main__":
    main(sys.argv)
