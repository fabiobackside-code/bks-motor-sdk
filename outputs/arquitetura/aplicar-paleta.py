"""Aplica a paleta BKS a um HTML do archify: cor por papel nos dois temas, rótulos de relação sempre visíveis e pt-BR."""
import sys
from pathlib import Path

ROLES = {
    "frontend": ("158, 75, 75", "#9E4B4B", "#D99A9A"),
    "backend": ("51, 102, 152", "#336698", "#98CBFF"),
    "database": ("74, 124, 99", "#4A7C63", "#8FC2A6"),
    "cloud": ("179, 144, 56", "#8A6E26", "#D9BC6E"),
    "messagebus": ("181, 113, 60", "#8A5228", "#E0A577"),
    "external": ("107, 114, 128", "#4B5563", "#A5ABB5"),
}

LEGEND = {
    "Legend": "Papéis",
    "Frontend": "Acesso",
    "Backend": "Serviço",
    "Database": "Dados",
    "Cloud": "Componente",
    "Message Bus": "Broker",
    "External": "Externo",
    "request": "chamada",
    "return": "retorno",
    "security": "segurança",
    "async trace": "assíncrono",
}


def block(theme: str) -> str:
    lines = []
    for role, (rgb, light, dark) in ROLES.items():
        alpha, stroke = ("0.16", light) if theme == "light" else ("0.28", dark)
        lines.append(f"--{role}-fill: rgba({rgb}, {alpha}); --{role}-stroke: {stroke};")
    return f'[data-theme="{theme}"] {{ ' + " ".join(lines) + " }"


def main(path: str) -> None:
    html = Path(path)
    text = html.read_text(encoding="utf-8")
    context = ('.diagram-container[data-detail-level] svg [data-detail="context"] { opacity: 1; pointer-events: auto; } '
               '.diagram-container[data-detail-level] svg [data-detail-anchor] { transform: none; }')
    style = "<style id=\"bks-palette\">" + block("dark") + " " + block("light") + " " + context + "</style>"
    if 'id="bks-palette"' not in text:
        text = text.replace("</head>", style + "\n</head>", 1)
    text = text.replace('<html lang="en"', '<html lang="pt-BR"', 1)
    for original, papel in LEGEND.items():
        text = text.replace(f">{original}<", f">{papel}<", 1)
    html.write_text(text, encoding="utf-8")


if __name__ == "__main__":
    main(sys.argv[1])
