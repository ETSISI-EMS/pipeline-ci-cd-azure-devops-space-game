"""Genera la guía en Word y PDF para cada asignatura, a partir de guia.md y cursos.json.

Uso:  python docs/guia/generar.py [ems|iss]
Necesita pandoc y, para el PDF, Microsoft Word (solo Windows).
"""
import json
import os
import subprocess
import sys
from pathlib import Path

AQUI = Path(__file__).resolve().parent
SALIDA = AQUI.parent / "salida"
WORD_A_PDF = """
$ErrorActionPreference = 'Stop'
$word = New-Object -ComObject Word.Application
$previos = $word.Documents.Count
try {
    $word.Visible = $false
    $word.DisplayAlerts = 0
    $doc = $word.Documents.Open($env:GUIA_DOCX, $false, $false)
    $doc.PageSetup.PaperSize = 7  # A4
    foreach ($t in $doc.Tables) {
        $t.Borders.Enable = 1
        $t.Borders.InsideColor = 12566463
        $t.Borders.OutsideColor = 12566463
        $t.Rows.Item(1).Shading.BackgroundPatternColor = 16247773
        $t.Rows.Item(1).HeadingFormat = -1
        $t.Rows.AllowBreakAcrossPages = 0
    }
    foreach ($toc in $doc.TablesOfContents) { $toc.Update() }
    $doc.Save()
    $doc.ExportAsFixedFormat($env:GUIA_PDF, 17)
} finally {
    # Solo se cierra la instancia de Word creada aquí, nunca una con otros documentos.
    if ($previos -eq 0) { $word.Quit([ref]0) }
}
exit 0
"""


def generar(clave, cursos):
    datos = {**cursos["comun"], **cursos[clave]}
    texto = (AQUI / "guia.md").read_text(encoding="utf-8")
    texto = texto.replace("{{SIGLAS}}", datos["siglas"]).replace("{{REPO_URL}}", datos["repo_url"])
    if "{{" in texto:
        sys.exit("Queda alguna variable {{...}} sin sustituir en guia.md")
    if "PENDIENTE" in datos["repo_url"]:
        print(f"AVISO [{clave}]: falta indicar repo_url en cursos.json")

    SALIDA.mkdir(exist_ok=True)
    docx = SALIDA / f"{datos['fichero']}.docx"
    orden = ["pandoc", "-f", "markdown", "-o", str(docx), "--number-sections", "--toc", "--toc-depth=1",
             "--resource-path", str(AQUI), "-M", "lang=es", "-M", "toc-title=Contenido",
             "-M", f"title={datos['titulo']}", "-M", f"subtitle={datos['asignatura']}",
             "-M", f"date={datos['curso']}"]
    if "autor" in datos:
        orden += ["-M", f"author={datos['autor']}"]
    subprocess.run(orden, input=texto.encode("utf-8"), check=True)
    print("Creado", docx.name)

    if sys.platform == "win32":
        pdf = docx.with_suffix(".pdf")
        entorno = {**os.environ, "GUIA_DOCX": str(docx), "GUIA_PDF": str(pdf)}
        subprocess.run(["powershell", "-NoProfile", "-NonInteractive", "-Command", WORD_A_PDF],
                       env=entorno, check=True, timeout=180)
        print("Creado", pdf.name)


if __name__ == "__main__":
    cursos = json.loads((AQUI / "cursos.json").read_text(encoding="utf-8"))
    elegidos = sys.argv[1:] or [c for c in cursos if c != "comun"]
    for clave in elegidos:
        if clave == "comun" or clave not in cursos:
            sys.exit(f"Asignatura desconocida: {clave}")
        generar(clave, cursos)
