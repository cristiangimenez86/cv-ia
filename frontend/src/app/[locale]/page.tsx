import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { loadSiteConfig, loadSectionsForLocale } from "@/lib/content/loader";
import type { ExperienceCompany, Locale, Profile, SectionContent, SiteConfig } from "@/lib/content/types";
import { getLocalized } from "@/lib/content/types";
import { Header } from "@/components/Header";
import { Section } from "@/components/Section";
import { AboutSection } from "@/components/AboutSection";
import { ExperienceSection } from "@/components/ExperienceSection";
import { CertificationsSection } from "@/components/CertificationsSection";
import { CoreSkillsSection } from "@/components/CoreSkillsSection";
import { EducationSection } from "@/components/EducationSection";
import { KeyAchievementsSection } from "@/components/KeyAchievementsSection";
import { ProjectsSection } from "@/components/ProjectsSection";
import { LanguagesSection } from "@/components/LanguagesSection";
import { ContactSection } from "@/components/ContactSection";
import { CvHero } from "@/components/CvHero";
import { ThemeToggle } from "@/components/ThemeToggle";
import { LocaleToggle } from "@/components/LocaleToggle";
import "./cv-layout.css";

const VALID_LOCALES: Locale[] = ["es", "en"];
type PageProps = { params: Promise<{ locale: string }> };

function isValidLocale(value: string): value is Locale {
  return VALID_LOCALES.includes(value as Locale);
}

export async function generateMetadata({ params }: PageProps): Promise<Metadata> {
  const { locale } = await params;
  if (!isValidLocale(locale)) return { title: "CV" };
  const config = loadSiteConfig();
  const name = config.profile?.fullName ?? config.projectName;
  const headline = config.profile ? getLocalized(config.profile.headline, locale) : "CV";
  const intro = loadSectionsForLocale(config, locale).find(({ id }) => id === "about")?.intro;
  const siteUrl = (process.env.NEXT_PUBLIC_SITE_URL?.trim() || config.siteUrl).replace(/\/$/, "");
  const title = `${name} — ${headline}`;
  const description = intro?.replace(/\*\*/g, "") ?? title;
  const image = { url: `/assets/share-${locale}.png`, width: 1200, height: 630, alt: title };
  return {
    metadataBase: new URL(siteUrl),
    title,
    description,
    alternates: {
      canonical: `${siteUrl}/${locale}`,
      languages: {
        es: `${siteUrl}/es`,
        en: `${siteUrl}/en`,
        "x-default": `${siteUrl}/${config.defaultLocale}`,
      },
    },
    openGraph: {
      type: "profile",
      url: `${siteUrl}/${locale}`,
      siteName: name,
      locale: locale === "es" ? "es_ES" : "en_US",
      title,
      description,
      images: [image],
    },
    twitter: { card: "summary_large_image", title, description, images: [image] },
  };
}

function renderSection(
  section: SectionContent,
  context: { locale: Locale; companies?: ExperienceCompany[]; profile?: Profile },
) {
  switch (section.id) {
    case "about": return <AboutSection section={section} />;
    case "experience": return <ExperienceSection section={section} companies={context.companies} />;
    case "projects": return <ProjectsSection section={section} locale={context.locale} />;
    case "core-skills": return <CoreSkillsSection section={section} />;
    case "key-achievements": return <KeyAchievementsSection section={section} />;
    case "education": return <EducationSection section={section} />;
    case "certifications": return <CertificationsSection section={section} />;
    case "languages": return <LanguagesSection section={section} />;
    case "contact": return <ContactSection section={section} profile={context.profile} locale={context.locale} />;
    default: return <Section section={section} />;
  }
}

export default async function LocalePage({ params }: PageProps) {
  const { locale: localeParam } = await params;
  if (!isValidLocale(localeParam)) notFound();

  const config: SiteConfig = loadSiteConfig();
  const sections = loadSectionsForLocale(config, localeParam);
  const displaySections = [...sections].sort((a, b) => {
    if (a.id === "experience" && b.id === "key-achievements") return -1;
    if (a.id === "key-achievements" && b.id === "experience") return 1;
    return 0;
  });
  const achievementsIndex = displaySections.findIndex((section) => section.id === "key-achievements");
  const aboutIndex = displaySections.findIndex((section) => section.id === "about");
  if (achievementsIndex >= 0 && aboutIndex >= 0) {
    const [achievements] = displaySections.splice(achievementsIndex, 1);
    const insertionIndex = displaySections.findIndex((section) => section.id === "about") + 1;
    displaySections.splice(insertionIndex, 0, achievements);
  }
  const profile = config.profile;
  const es = localeParam === "es";
  const headline = profile ? getLocalized(profile.headline, localeParam) : es ? "Ingeniero de Software Senior" : "Senior Software Engineer";
  const about = sections.find((section) => section.id === "about");
  const navItems = displaySections
    .filter(({ id }) => config.navSections.includes(id))
    .map(({ id, title }) => ({ id, title }));

  return (
    <div className="cv-shell">
      <Header
        locale={localeParam}
        name={profile?.fullName ?? config.projectName}
        headline={headline}
        version={config.version}
        email={profile?.email}
        phone={profile?.phone}
        location={profile && getLocalized(profile.location, localeParam)}
        links={profile?.links ?? []}
        navItems={navItems}
      />
      <main id="inicio" className="cv-main">
        <div className="cv-content">
          <div className="cv-topline">
            <span>{es ? "Perfil profesional" : "Professional profile"}</span>
            <div className="cv-topline-controls">
              <ThemeToggle locale={localeParam} />
              <LocaleToggle currentLocale={localeParam} />
            </div>
          </div>
          <CvHero profile={profile} fallbackName={config.projectName} locale={localeParam}
            headline={headline} intro={about?.intro} kpis={about?.kpis ?? []} />
          <div className="cv-sections">
            {displaySections.map((section) => (
              <div className="cv-section-wrap" data-section={section.id} key={section.id}>
                {renderSection(section, { locale: localeParam, companies: config.experienceCompanies, profile })}
              </div>
            ))}
          </div>
          <footer className="cv-footer">
            <span>{profile?.fullName ?? config.projectName} · {headline}</span>
            <span>CV · {es ? "Español" : "English"} · {config.version}</span>
          </footer>
        </div>
      </main>
    </div>
  );
}

export function generateStaticParams() {
  return VALID_LOCALES.map((locale) => ({ locale }));
}
