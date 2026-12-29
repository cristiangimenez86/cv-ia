/**
 * Parser for the side projects section. Each project is a `## Title` block with its dates in bold, a description,
 * an architecture list, a list of technical decisions, its technologies and an optional link.
 */

import { parseBulletList, splitH2Blocks, splitOnDash, splitTopLevelCommas } from "./primitives";

export type SideProject = {
  title: string;
  dates: string;
  description: string[];
  /** Steps of the diagram, in order. */
  architecture: { name: string; detail: string }[];
  decisions: { title: string; text: string }[];
  technologies: string[];
  link?: { label: string; href: string };
};

const LABEL = /^\*\*(Arquitectura|Architecture|Decisiones técnicas|Technical decisions|Tecnologías|Technologies):\*\*\s*(.*)$/;

export function parseSideProjects(body: string): SideProject[] {
  return splitH2Blocks(body ?? "").map(({ title, body: block }) => {
    const project: SideProject = { title, dates: "", description: [], architecture: [], decisions: [], technologies: [] };
    let current = "";

    for (const line of block.split("\n").map((l) => l.trim()).filter(Boolean)) {
      const label = line.match(LABEL);
      const link = line.match(/^\[([^\]]+)\]\((https:\/\/[^)\s]+)\)$/);
      const dates = line.match(/^\*\*([^*]+)\*\*$/);
      if (label) {
        current = label[1];
        if (label[2]) project.technologies = splitTopLevelCommas(label[2]);
      } else if (link) {
        project.link = { label: link[1], href: link[2] };
      } else if (line.startsWith("-")) {
        const [item] = parseBulletList(line);
        if (/^(Arquitectura|Architecture)$/.test(current)) {
          const [name, detail] = splitOnDash(item);
          project.architecture.push({ name, detail });
        } else {
          const decision = item.match(/^\*\*(.+?):\*\*\s*(.*)$/);
          if (decision) project.decisions.push({ title: decision[1], text: decision[2] });
        }
      } else if (dates) {
        project.dates = dates[1];
      } else {
        project.description.push(line);
      }
    }

    return project;
  });
}
