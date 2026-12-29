import { ArrowUpRight } from "lucide-react";
import { CvChatLink } from "@/components/CvChatLink";
import { SectionHeading } from "@/components/sectionIcons";
import type { Locale, SectionContent } from "@/lib/content/types";
import { parseSideProjects } from "@/lib/markdown/projects";

type Props = { section: SectionContent; locale: Locale };

export function ProjectsSection({ section, locale }: Props) {
  const es = locale === "es";
  return (
    <section id={section.id} className="cv-section">
      <SectionHeading id={section.id} title={section.title} />
      {parseSideProjects(section.body).map((project) => (
        <article className="cv-side-project" key={project.title}>
          <div className="cv-job-heading"><h3>{project.title}</h3><span>{project.dates}</span></div>
          <div className="cv-job-description">{project.description.map((text) => <p key={text}>{text}</p>)}</div>
          {project.architecture.length > 0 && (
            <ol className="cv-side-project-flow" aria-label={es ? "Arquitectura" : "Architecture"}>
              {project.architecture.map(({ name, detail }) => (
                <li key={name}><strong>{name}</strong><span>{detail}</span></li>
              ))}
            </ol>
          )}
          {project.decisions.length > 0 && (
            <dl className="cv-side-project-decisions">
              {project.decisions.map(({ title, text }) => <div key={title}><dt>{title}</dt><dd>{text}</dd></div>)}
            </dl>
          )}
          {project.technologies.length > 0 && (
            <div className="cv-tags">{project.technologies.map((tech) => <span key={tech}>{tech}</span>)}</div>
          )}
          <div className="cv-side-project-links">
            {project.link && (
              <a className="cv-hero-link" href={project.link.href} target="_blank" rel="noopener noreferrer">
                {project.link.label} <ArrowUpRight size={17} strokeWidth={1.6} aria-hidden />
              </a>
            )}
            <CvChatLink label={es ? "Probar el chat" : "Try the chat"} />
          </div>
        </article>
      ))}
    </section>
  );
}
