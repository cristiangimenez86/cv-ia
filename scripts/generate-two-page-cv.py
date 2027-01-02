"""Generate the designed, two-page CV PDFs from the shared CV content."""

from __future__ import annotations

import argparse
from html import escape
from pathlib import Path
from shutil import copyfile

from reportlab.lib import colors
from reportlab.lib.enums import TA_LEFT
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.pdfgen import canvas
from reportlab.platypus import Paragraph

from cv_markdown import SITE_CONFIG, experience, profile_copy, section_text, list_items, skills as read_skills


ROOT = Path(__file__).resolve().parents[1]
PAGE_W, PAGE_H = A4
MARGIN = 44
WIDTH = PAGE_W - 2 * MARGIN

INK = colors.HexColor("#252923")
MUTED = colors.HexColor("#4c574f")
SUBTLE = colors.HexColor("#687269")
COPPER = colors.HexColor("#946436")
LINE = colors.HexColor("#d9d7ce")
PAPER = colors.HexColor("#f7f5f0")
CARD = colors.HexColor("#fffdf9")
TINT = colors.HexColor("#f3eee6")

FONT_SETS = [
    (Path("C:/Windows/Fonts/segoeui.ttf"), Path("C:/Windows/Fonts/segoeuib.ttf"), Path("C:/Windows/Fonts/segoeuii.ttf")),
    (Path("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"), Path("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"), Path("/usr/share/fonts/truetype/dejavu/DejaVuSans-Oblique.ttf")),
]
font_files = next((files for files in FONT_SETS if all(path.is_file() for path in files)), None)
if font_files is None:
    raise RuntimeError("Segoe UI or DejaVu Sans font files are required to generate the CV PDFs")
for name, path in zip(("Segoe", "SegoeBold", "SegoeItalic"), font_files):
    pdfmetrics.registerFont(TTFont(name, str(path)))


def clean(value: str) -> str:
    return (value.replace("\u2011", "-").replace("\u2013", "-")
            .replace("\u2014", " - ").replace("\u2019", "'"))


def para(text: str, size: float = 8.6, leading: float = 12.0,
         color=INK, bold: bool = False, italic: bool = False) -> Paragraph:
    face = "SegoeBold" if bold else "SegoeItalic" if italic else "Segoe"
    style = ParagraphStyle(
        name=f"{face}-{size}-{leading}", fontName=face, fontSize=size,
        leading=leading, textColor=color, alignment=TA_LEFT,
        splitLongWords=True, spaceAfter=0, spaceBefore=0,
    )
    return Paragraph(escape(clean(text)), style)


def text_block(c: canvas.Canvas, text: str, x: float, top: float,
               width: float, size: float = 8.6, leading: float = 12.0,
               color=INK, bold: bool = False, italic: bool = False) -> float:
    block = para(text, size, leading, color, bold, italic)
    _, height = block.wrap(width, PAGE_H)
    block.drawOn(c, x, top - height)
    return top - height


def line(c: canvas.Canvas, x1: float, y: float, x2: float, color=LINE) -> None:
    c.setStrokeColor(color)
    c.setLineWidth(0.7)
    c.line(x1, y, x2, y)


def section(c: canvas.Canvas, number: str, title: str, y: float) -> float:
    c.setFillColor(COPPER)
    c.setFont("SegoeBold", 7.3)
    c.drawString(MARGIN, y - 7, f"{number} / {title.upper()}")
    line(c, MARGIN, y - 14, PAGE_W - MARGIN)
    return y - 19


def bullet(c: canvas.Canvas, text: str, x: float, top: float,
           width: float, size: float = 8.4, leading: float = 11.4) -> float:
    c.setFillColor(COPPER)
    c.circle(x + 2.2, top - 5.5, 1.6, stroke=0, fill=1)
    return text_block(c, text, x + 11, top, width - 11, size, leading)


def contact_rows(data: dict) -> list:
    profile = SITE_CONFIG["profile"]
    urls = [link["href"] for link in profile["links"]] + [SITE_CONFIG["siteUrl"]]
    return [
        [(data["location"], None), (profile["phone"], "tel:" + profile["phone"].replace(" ", "")),
         (profile["email"], "mailto:" + profile["email"])],
        [(url.removeprefix("https://").removeprefix("www.").rstrip("/"), url) for url in urls],
    ]


def header(c: canvas.Canvas, data: dict, second: bool = False) -> float:
    c.setFillColor(PAPER)
    c.rect(0, 0, PAGE_W, PAGE_H, stroke=0, fill=1)

    if second:
        c.setFillColor(INK)
        c.setFont("SegoeBold", 15)
        c.drawString(MARGIN, PAGE_H - MARGIN - 9, "Cristian Gimenez")
        c.setFillColor(COPPER)
        c.setFont("SegoeBold", 8)
        c.drawRightString(PAGE_W - MARGIN, PAGE_H - MARGIN - 7, data["role"].upper())
        line(c, MARGIN, PAGE_H - MARGIN - 20, PAGE_W - MARGIN)
        return PAGE_H - MARGIN - 38

    c.setFillColor(COPPER)
    c.roundRect(MARGIN, PAGE_H - MARGIN - 28, 29, 29, 7, stroke=0, fill=1)
    c.setFillColor(CARD)
    c.setFont("SegoeBold", 10)
    c.drawCentredString(MARGIN + 14.5, PAGE_H - MARGIN - 18.5, "CG")
    c.setFillColor(INK)
    c.setFont("SegoeBold", 25)
    c.drawString(MARGIN + 40, PAGE_H - MARGIN - 11, "Cristian Gimenez")
    c.setFillColor(COPPER)
    c.setFont("SegoeBold", 9.2)
    c.drawString(MARGIN + 41, PAGE_H - MARGIN - 29, data["role"].upper())
    line(c, MARGIN, PAGE_H - MARGIN - 40, PAGE_W - MARGIN)

    top = PAGE_H - MARGIN - 50
    for index, row in enumerate(contact_rows(data)):
        x = MARGIN
        baseline = top - 9 - index * 15
        c.setFont("Segoe", 8.65)
        c.setFillColor(COPPER if index else MUTED)
        for label, url in row:
            if x > MARGIN:
                separator = "   |   "
                c.drawString(x, baseline, separator)
                x += pdfmetrics.stringWidth(separator, "Segoe", 8.65)
            c.drawString(x, baseline, label)
            end = x + pdfmetrics.stringWidth(label, "Segoe", 8.65)
            if url:
                c.linkURL(url, (x, baseline - 3, end, baseline + 9), relative=0)
            x = end
    return top - 31


def footer(c: canvas.Canvas, data: dict, page: int) -> None:
    line(c, MARGIN, 31, PAGE_W - MARGIN)
    c.setFillColor(SUBTLE)
    c.setFont("Segoe", 7)
    c.drawString(MARGIN, 19, f'Cristian Gimenez  /  {data["role"]}  ·  {SITE_CONFIG["version"]}')
    c.setFillColor(COPPER)
    c.setFont("SegoeBold", 7)
    c.drawRightString(PAGE_W - MARGIN, 19, f"{page} / 2")


def achievements(c: canvas.Canvas, items: list[str], y: float) -> float:
    col_gap = 18
    col_w = (WIDTH - col_gap) / 2
    row_top = y
    for start in range(0, len(items), 2):
        bottoms = []
        row = items[start:start + 2]
        for col, item in enumerate(row):
            width = WIDTH if len(row) == 1 else col_w
            bottoms.append(bullet(c, item, MARGIN + col * (col_w + col_gap), row_top, width, 8.6, 11.7))
        row_top = min(bottoms) - 7
    return row_top - 2


def skills(c: canvas.Canvas, data: dict, y: float) -> float:
    entries = data["skills"]
    gap = 11
    pad = 12
    col_w = (WIDTH - gap) / 2
    middle = (len(entries) + 1) // 2
    columns = [entries[:middle], entries[middle:]]
    measured = []
    for column in columns:
        height = pad
        for label, body in column:
            block = para(body, 8.3, 10.9, MUTED)
            _, h = block.wrap(col_w - 2 * pad, PAGE_H)
            height += 10 + h + 8
        measured.append(height + pad - 7)
    box_h = max(measured)
    for col, column in enumerate(columns):
        x = MARGIN + col * (col_w + gap)
        c.setFillColor(CARD)
        c.setStrokeColor(LINE)
        c.roundRect(x, y - box_h, col_w, box_h, 9, stroke=1, fill=1)
        top = y - pad
        for label, body in column:
            c.setFillColor(COPPER)
            c.setFont("SegoeBold", 7.25)
            c.drawString(x + pad, top - 7, label.upper())
            top -= 11
            top = text_block(c, body, x + pad, top, col_w - 2 * pad, 8.3, 10.9, MUTED) - 8
    return y - box_h - 11


def tag_row(c: canvas.Canvas, tags: list[str], y: float, x: float = MARGIN,
            width: float = WIDTH) -> float:
    cursor = x
    bottom = y
    for tag in tags:
        tag = clean(tag)
        tag_w = pdfmetrics.stringWidth(tag, "Segoe", 7.7) + 13
        if cursor + tag_w > x + width:
            cursor = x
            bottom -= 15
        c.setFillColor(TINT)
        c.roundRect(cursor, bottom - 12, tag_w, 13, 3, stroke=0, fill=1)
        c.setFillColor(COPPER)
        c.setFont("Segoe", 7.7)
        c.drawString(cursor + 6.5, bottom - 8.7, tag)
        cursor += tag_w + 5
    return bottom - 18


def job(c: canvas.Canvas, item: dict, y: float, compact: bool = False, *, skip_lead_bullet: bool = False) -> float:
    c.setFillColor(INK)
    c.setFont("SegoeBold", 10.0 if not compact else 9.5)
    c.drawString(MARGIN, y - 9, item["title"])
    c.setFillColor(SUBTLE)
    c.setFont("SegoeBold", 7.5)
    c.drawRightString(PAGE_W - MARGIN, y - 8, clean(item["date"]))
    y -= 14 if compact else 15
    c.setFillColor(COPPER)
    c.setFont("SegoeBold", 8.1)
    c.drawString(MARGIN, y - 7, item["company"])
    y -= 12 if compact else 13
    if item.get("context"):
        y = text_block(c, item["context"], MARGIN, y, WIDTH, 8.0, 10.8, MUTED, italic=True) - 2
    if item.get("responsibility"):
        y = text_block(c, item["responsibility"], MARGIN, y, WIDTH, 8.0, 10.8, MUTED) - 3
    for point in item["bullets"][1 if skip_lead_bullet else 0:]:
        y = bullet(c, point, MARGIN, y, WIDTH, 8.7, 11.0 if compact else 11.8) - 3
    if item.get("tags"):
        y = tag_row(c, item["tags"], y - 1)
    return y - (4 if compact else 10)


def ust_job(c: canvas.Canvas, item: dict, y: float) -> float:
    c.setFillColor(INK)
    c.setFont("SegoeBold", 9.5)
    c.drawString(MARGIN, y - 9, item["title"])
    c.setFillColor(SUBTLE)
    c.setFont("SegoeBold", 7.5)
    c.drawRightString(PAGE_W - MARGIN, y - 8, clean(item["date"]))
    y -= 15
    c.setFillColor(COPPER)
    c.setFont("SegoeBold", 8.1)
    c.drawString(MARGIN, y - 7, item["company"])
    y -= 13
    for project in item["projects"]:
        c.setFillColor(INK)
        c.setFont("SegoeBold", 8.5)
        c.drawString(MARGIN, y - 7, project["name"])
        y -= 11
        y = text_block(c, project["context"], MARGIN, y, WIDTH, 8.0, 10.8, MUTED, italic=True) - 2
        for point in project["bullets"]:
            y = bullet(c, point, MARGIN, y, WIDTH, 8.6, 11.0) - 2
        if project.get("tags"):
            y = tag_row(c, project["tags"], y)
        else:
            y -= 2
    return y - 4


def earlier_roles(c: canvas.Canvas, items: list[dict], y: float) -> float:
    for item in items:
        c.setFillColor(COPPER)
        c.circle(MARGIN + 2, y - 5.5, 1.6, stroke=0, fill=1)
        c.setFillColor(INK)
        c.setFont("SegoeBold", 8.5)
        c.drawString(MARGIN + 11, y - 8, item["company"])
        c.setFillColor(SUBTLE)
        c.setFont("Segoe", 7.7)
        date_x = MARGIN + 16 + pdfmetrics.stringWidth(item["company"], "SegoeBold", 8.5)
        c.drawString(date_x, y - 8, clean(item["meta"]))
        y -= 12
        y = text_block(c, item["description"], MARGIN + 11, y, WIDTH - 11, 8.5, 10.6, MUTED) - 2
    return y


def education(c: canvas.Canvas, data: dict, y: float) -> float:
    gap = 22
    col_w = (WIDTH - gap) / 2
    x2 = MARGIN + col_w + gap
    c.setFillColor(INK)
    c.setFont("SegoeBold", 8.8)
    c.drawString(MARGIN, y - 8, data["degree"])
    left = text_block(c, data["institution"], MARGIN, y - 13, col_w, 8.0, 10.5, MUTED) - 3
    for course in data["courses"]:
        left = bullet(c, course, MARGIN, left, col_w, 8.0, 10.4) - 2

    right = y
    for title, detail in data["certifications"]:
        c.setFillColor(INK)
        c.setFont("SegoeBold", 8.8)
        c.drawString(x2, right - 8, title)
        right = text_block(c, detail, x2, right - 13, col_w, 8.0, 10.5, MUTED) - 7
    return min(left, right) - 7


def languages(c: canvas.Canvas, values: list[tuple[str, str]], y: float) -> float:
    for index, (label, value) in enumerate(values):
        x = MARGIN + index * 210
        c.setFillColor(INK)
        c.setFont("SegoeBold", 8.6)
        c.drawString(x, y - 9, f"{label}:")
        value_x = x + pdfmetrics.stringWidth(f"{label}:", "SegoeBold", 8.6) + 6
        c.setFillColor(MUTED)
        c.setFont("Segoe", 8.6)
        c.drawString(value_x, y - 9, value)
    return y - 16


projects = {locale: experience(locale) for locale in ("en", "es")}
profiles = {locale: profile_copy(locale) for locale in ("en", "es")}


def featured_job(locale: str, project: str, title: str, date: str, company: str) -> dict:
    entry = projects[locale][project]
    return {
        "title": title,
        "date": date,
        "company": company,
        "context": entry["context"],
        "responsibility": entry["responsibility"],
        "bullets": entry["bullets"],
        "tags": entry["tags"],
    }


def ust_projects(locale: str) -> list[dict]:
    burger_king = "RB Iberia (Burger King Portugal & Spain)"
    stores = projects[locale][burger_king]
    dell = projects[locale]["Dell"]
    return [
        {"name": burger_king, "context": stores["context"],
         "bullets": [stores["responsibility"], stores["bullets"][0]], "tags": stores["tags"]},
        {"name": "Dell", "context": dell["context"], "bullets": dell["bullets"]},
    ]


def tenaris_summary(locale: str) -> str:
    entry = projects[locale]["Tenaris - Dispatch Planning"]
    return " ".join([entry["responsibility"], *entry["bullets"]])


CV = {
    "en": {
        "role": SITE_CONFIG["profile"]["headline"]["en"],
        "location": "Barcelona, Spain",
        "labels": ["Profile", "Key Achievements", "Skills", "Experience", "Experience / Continued", "Earlier Roles", "Education & Certifications", "Languages"],
        "profile": profiles["en"][0],
        "focus": [*profiles["en"][1], "Authorised to work in the EU"],
        "project": "Interactive CV (2026 - present) | Built a bilingual interview assistant with Next.js, .NET 10, OpenAI, PostgreSQL and pgvector. It retrieves answers from my CV and supports voice calls over WebRTC.",
        "achievements": list_items(section_text("en", "key-achievements")),
        "skills": read_skills("en"),
        "first_jobs": [
            featured_job("en", "Payment Processing", "Senior Software Engineer", "Jul 2025 - Present", "PayRetailers · Barcelona, Spain"),
            featured_job("en", "vPayment", "Full Stack .NET Core Developer", "Jan 2024 - Jul 2025", "Travelport · Barcelona, Spain"),
        ],
        "ust": {"title": "Full Stack .NET Core Developer", "date": "Oct 2021 - May 2023", "company": "UST · Barcelona, Spain", "projects": ust_projects("en")},
        "later_jobs": [
            {"title": "Freelance .NET Core Developer", "date": "Nov 2019 - Oct 2021", "company": "Rosario, Argentina", "context": "End-to-end improvements across multiple .NET applications, focusing on modernization and stability.",
             "bullets": projects["en"]["Freelance"]["bullets"],
             "tags": [".NET Core", ".NET Framework", "SQL Server", "Entity Framework", "REST APIs"]},
            {"title": ".NET Core Developer", "date": "Oct 2018 - Apr 2019", "company": "Adrenalin Media · Sydney, Australia", "context": "Hungry Jack's (Burger King) - high-traffic consumer app with thousands of active users.",
             "bullets": ["Improved app stability, reducing connectivity-related issues by 40%.", "Increased positive feedback on app stores by 20%."],
             "tags": [".NET Core 2", "AWS (EC2, Lambda, DynamoDB, Redis, SQS, SNS, SES)", "Azure DevOps", "Octopus Deploy"]},
            {"title": "Full Stack Developer", "date": "Jun 2016 - Jun 2018", "company": "Stratos Technology Partners · Christchurch, New Zealand", "context": "",
             "bullets": ["WineWorks: Rebuilt a legacy application, helped migrate 200+ clients and reduced work order errors by 30%.", "Metrocard: Developed a secure payment portal for 200K+ active users, reducing transaction errors by 20%."],
             "tags": [".NET Web API", "AngularJS", "SQL Server", "Entity Framework"]},
        ],
        "earlier": [
            {"company": "Rosario Bus S.A.", "meta": "· Nov 2015 - Apr 2016 · Rosario, Argentina", "description": "Built an internal driver communication platform, reducing paper usage by 70%."},
            {"company": "Globant", "meta": "· Jul 2013 - Nov 2015 · Rosario, Argentina", "description": tenaris_summary("en")},
            {"company": "Neoris", "meta": "· Nov 2011 - Jul 2013 · Rosario, Argentina", "description": "SharePoint 2010 solutions for the NeoEnergia group (8 companies)."},
        ],
        "degree": "BSc in Computer Systems Analysis",
        "institution": "Instituto Superior San Pablo, Villa Constitución, Argentina",
        "courses": ["Angular: Zero to Expert (2023)", "React: Zero to Expert (2023)", "AI Eng. with Claude Code (2026)"],
        "certifications": [("Google Associate Cloud Engineer", "April 2023 · ID: aOL1JI"), ("Google Cloud Digital Leader", "December 2022 · ID: QSLPH9")],
        "languages": [("Spanish", "Native"), ("English", "Professional (B2)")],
    },
    "es": {
        "role": SITE_CONFIG["profile"]["headline"]["es"],
        "location": "Barcelona, España",
        "labels": ["Perfil", "Logros Clave", "Habilidades", "Experiencia", "Experiencia / Continuación", "Roles Anteriores", "Educación y certificaciones", "Idiomas"],
        "profile": profiles["es"][0],
        "focus": [*profiles["es"][1], "Permiso de trabajo en la UE"],
        "project": "CV interactivo (2026 - actualidad) | Desarrollé un asistente bilingüe con Next.js, .NET 10, OpenAI, PostgreSQL y pgvector. Busca información en mi CV y permite llamadas de voz con WebRTC.",
        "achievements": list_items(section_text("es", "key-achievements")),
        "skills": read_skills("es"),
        "first_jobs": [
            featured_job("es", "Payment Processing", "Ingeniero de Software Senior", "Jul 2025 - Presente", "PayRetailers · Barcelona, España"),
            featured_job("es", "vPayment", "Desarrollador Full Stack .NET Core", "Ene 2024 - Jul 2025", "Travelport · Barcelona, España"),
        ],
        "ust": {"title": "Desarrollador Full Stack .NET Core", "date": "Oct 2021 - May 2023", "company": "UST · Barcelona, España", "projects": ust_projects("es")},
        "later_jobs": [
            {"title": "Freelance .NET Core Developer", "date": "Nov 2019 - Oct 2021", "company": "Rosario, Argentina", "context": "Mejoras end-to-end en múltiples aplicaciones .NET, con foco en modernización y estabilidad.",
             "bullets": projects["es"]["Freelance"]["bullets"],
             "tags": [".NET Core", ".NET Framework", "SQL Server", "Entity Framework", "REST APIs"]},
            {"title": "Desarrollador .NET Core", "date": "Oct 2018 - Abr 2019", "company": "Adrenalin Media · Sydney, Australia", "context": "Hungry Jack's (Burger King) - app de alto tráfico con miles de usuarios activos.",
             "bullets": ["Reduje un 40 % las incidencias de conectividad.", "Aumenté un 20 % las reseñas positivas en las tiendas de aplicaciones."],
             "tags": [".NET Core 2", "AWS (EC2, Lambda, DynamoDB, Redis, SQS, SNS, SES)", "Azure DevOps", "Octopus Deploy"]},
            {"title": "Desarrollador Full Stack", "date": "Jun 2016 - Jun 2018", "company": "Stratos Technology Partners · Christchurch, Nueva Zelanda", "context": "",
             "bullets": ["WineWorks: Modernicé la aplicación y ayudé a migrar a más de 200 clientes. Reduje un 30 % los errores en órdenes de producción.", "Metrocard: Reduje un 20 % los errores de transacción en un portal de pagos con más de 200.000 usuarios activos."],
             "tags": [".NET Web API", "AngularJS", "SQL Server", "Entity Framework"]},
        ],
        "earlier": [
            {"company": "Rosario Bus S.A.", "meta": "· Nov 2015 - Abr 2016 · Rosario, Argentina", "description": "Plataforma de comunicación para choferes, reduciendo uso de papel en 70%."},
            {"company": "Globant", "meta": "· Jul 2013 - Nov 2015 · Rosario, Argentina", "description": tenaris_summary("es")},
            {"company": "Neoris", "meta": "· Nov 2011 - Jul 2013 · Rosario, Argentina", "description": "Soluciones SharePoint 2010 para el grupo NeoEnergia (8 empresas)."},
        ],
        "degree": "Licenciatura en Análisis de Sistemas Informáticos",
        "institution": "Instituto Superior San Pablo, Villa Constitución, Argentina",
        "courses": ["Angular: De cero a Experto (2023)", "React: De cero a Experto (2023)", "Ing. IA con Claude Code (2026)"],
        "certifications": [("Google Associate Cloud Engineer", "Abril 2023 · ID: aOL1JI"), ("Google Cloud Digital Leader", "Diciembre 2022 · ID: QSLPH9")],
        "languages": [("Español", "Nativo"), ("Inglés", "Profesional (B2)")],
    },
}


def generate(locale: str, target: Path) -> None:
    data = CV[locale]
    target.parent.mkdir(parents=True, exist_ok=True)
    c = canvas.Canvas(str(target), pagesize=A4, pageCompression=1)
    c.setTitle(f'Cristian Gimenez - CV - {locale.upper()}')
    c.setAuthor('Cristian Gimenez')
    c.setSubject('Senior software engineer curriculum vitae')

    y = header(c, data)
    y = section(c, '01', data['labels'][0], y)
    y = text_block(c, data['profile'], MARGIN, y, WIDTH, 9.3, 12.4, MUTED) - 5
    y = text_block(c, ' · '.join(data['focus']), MARGIN, y, WIDTH, 8.3, 10.9, MUTED) - 8
    y = section(c, '02', data['labels'][1], y)
    highlights = data['achievements'][:4]
    y = achievements(c, highlights, y) - 3
    y = section(c, '03', data['labels'][2], y)
    y = skills(c, data, y)
    y = section(c, '04', data['labels'][3], y)
    for index, item in enumerate(data['first_jobs']):
        # The PayRetailers migration is already listed in the highlights.
        y = job(c, item, y, compact=True, skip_lead_bullet=index == 0)
    y = section(c, '05', "Proyecto personal" if locale == "es" else "Side project", y)
    y = text_block(c, data["project"], MARGIN, y, WIDTH, 8.7, 11.5, MUTED) - 8
    if y < 42:
        raise ValueError(f'{locale} first page overflows: y={y:.1f}')
    print(f'{locale} page 1 bottom: {y:.1f} pt')
    footer(c, data, 1)
    c.showPage()

    y = header(c, data, second=True)
    y = section(c, '06', data['labels'][4], y)
    y = ust_job(c, data['ust'], y)
    for item in data['later_jobs']:
        y = job(c, item, y, compact=True)
    y = section(c, '07', data['labels'][5], y)
    y = earlier_roles(c, data['earlier'], y) - 6
    y = section(c, '08', data['labels'][6], y)
    y = education(c, data, y)
    y = section(c, '09', data['labels'][7], y)
    y = languages(c, data['languages'], y)
    if y < 42:
        raise ValueError(f'{locale} second page overflows: y={y:.1f}')
    print(f'{locale} page 2 bottom: {y:.1f} pt')
    footer(c, data, 2)
    c.showPage()
    c.save()


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--output-dir', type=Path, default=ROOT / 'output' / 'pdf')
    parser.add_argument('--sync-downloads', action='store_true', help='Also update the two PDFs served by the API.')
    args = parser.parse_args()
    for language in ('en', 'es'):
        generate(language, args.output_dir / f'cv-cristian-gimenez-{language}.pdf')
    if args.sync_downloads:
        for language in ('en', 'es'):
            copyfile(args.output_dir / f'cv-cristian-gimenez-{language}.pdf',
                     ROOT / 'backend' / 'src' / 'CvIa.Api' / 'Assets' / 'Cv' / f'cv.{language}.pdf')
