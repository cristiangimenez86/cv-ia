"""Read the Markdown shared by the web and PDF editions of the CV."""

from __future__ import annotations

import json
import re
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
SITE_CONFIG = json.loads((ROOT / "content" / "site.json").read_text(encoding="utf-8"))


def section_text(locale: str, name: str) -> str:
    return (ROOT / "content" / locale / "sections" / f"{name}.md").read_text(encoding="utf-8").strip()


def list_items(text: str) -> list[str]:
    return re.findall(r"^[ \t]*- (.+)$", text, re.MULTILINE)


def profile_copy(locale: str) -> tuple[str, list[str]]:
    _, frontmatter, body = section_text(locale, "about").split("---", 2)
    intro = re.search(r'^intro: "(.+)"$', frontmatter, re.MULTILINE)
    focus_areas = re.search(r"^focusAreas:\n((?:[ \t]+- .+\n)+)", frontmatter, re.MULTILINE)
    if not intro or not focus_areas:
        raise ValueError(f"Missing intro or focusAreas in {locale}/sections/about.md")
    opening = re.split(r"(?<=[.!?])\s+(?=[A-ZÁÉÍÓÚ])", body.strip(), maxsplit=1)[0]
    return f"{opening} {intro[1].replace('**', '')}", list_items(focus_areas[1])


def skills(locale: str) -> list[tuple[str, str]]:
    """Print labelled subgroups as independent entries in both PDF layouts."""
    groups = re.split(r"^## (.+)\n", section_text(locale, "core-skills"), flags=re.MULTILINE)[1:]
    entries = []
    for title, body in zip(groups[::2], groups[1::2]):
        plain, labelled = [], []
        for item in list_items(body):
            match = re.fullmatch(r"\*\*([^*]+):\*\*\s+(.+)", item)
            if match:
                labelled.append((match[1], match[2]))
            else:
                plain.append(item)
        if plain:
            entries.append((title, ", ".join(plain)))
        entries.extend(labelled)
    return entries


def experience(locale: str) -> dict[str, dict]:
    projects = {}
    groups = re.split(r"^## (.+)\n", section_text(locale, "experience"), flags=re.MULTILINE)[1:]
    for heading, body in zip(groups[::2], groups[1::2]):
        _, _, company = heading.partition(" — ")
        fields = dict(re.findall(r"^\*\*([^\n*]+):\*\*[ \t]*([^\n]*)", body, re.MULTILINE))
        project = fields.get("Proyecto" if locale == "es" else "Project", company)
        if not project:
            continue
        tech = fields.get("Tecnologías" if locale == "es" else "Technologies", "")
        projects[project] = {
            "context": fields.get("Contexto" if locale == "es" else "Context", ""),
            "responsibility": fields.get("Responsabilidad" if locale == "es" else "Responsibility", ""),
            "bullets": list_items(body),
            "tags": re.split(r",\s+(?![^()]*\))", tech) if tech else [],
        }
    return projects
