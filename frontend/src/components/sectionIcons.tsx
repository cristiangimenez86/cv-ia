import {
  Award,
  BadgeCheck,
  BriefcaseBusiness,
  CodeXml,
  FolderGit2,
  GraduationCap,
  Languages,
  Mail,
  UserRound,
  type LucideIcon,
} from "lucide-react";

/**
 * Map of canonical CV section ids → lucide icon component.
 * Keep keys aligned with `content/site.json`'s `sectionsOrder` and the
 * dispatch in `frontend/src/app/[locale]/page.tsx`. Unknown ids fall back
 * to an icon-less heading (see `SectionHeading`).
 */
export const SECTION_ICONS: Record<string, LucideIcon> = {
  about: UserRound,
  "core-skills": CodeXml,
  "key-achievements": Award,
  experience: BriefcaseBusiness,
  projects: FolderGit2,
  education: GraduationCap,
  certifications: BadgeCheck,
  languages: Languages,
  contact: Mail,
};

type SectionHeadingProps = {
  id: string;
  title: string;
  className?: string;
};

/**
 * Shared section heading: optional icon + h2.
 * Icon is decorative (`aria-hidden`). When the section id is not in
 * SECTION_ICONS, only the h2 is rendered (backwards compatible).
 */
export function SectionHeading({ id, title, className = "" }: SectionHeadingProps) {
  const Icon = SECTION_ICONS[id];
  return (
    <div className={`cv-section-heading ${className}`}>
      <h2>
        {Icon && <Icon className="cv-section-icon" strokeWidth={1.6} aria-hidden />}
        {title}
      </h2>
    </div>
  );
}
