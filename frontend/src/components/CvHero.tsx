import Image from "next/image";
import ReactMarkdown from "react-markdown";
import { ArrowDown, Mail, MapPin } from "lucide-react";
import { CvChatLink } from "@/components/CvChatLink";
import { CvPdfDownloadButton } from "@/components/CvPdfDownloadButton";
import { getLocalized, type Locale, type Profile, type SectionKpi } from "@/lib/content/types";

type Props = {
  profile?: Profile;
  fallbackName: string;
  locale: Locale;
  headline: string;
  intro?: string;
  kpis: SectionKpi[];
};

export function CvHero({ profile, fallbackName, locale, headline, intro, kpis }: Props) {
  const es = locale === "es";
  const name = profile?.fullName ?? fallbackName;
  const surnameStart = profile ? name.lastIndexOf(" ") : -1;
  const metricTargets = ["#experience", "#experience-ust", "#experience-metrocard"];

  return (
    <header className="cv-hero">
      <div className="cv-hero-layout">
        <div className="cv-hero-intro">
          <div className="cv-hero-identity">
            {profile?.photoSrc && (
              <Image className="cv-hero-photo" src={profile.photoSrc} alt="" width={117} height={117}
                sizes="(max-width: 530px) 68px, 117px" quality={90} priority />
            )}
            <div>
              <h1>
                {surnameStart < 0 ? name : (
                  <>{name.slice(0, surnameStart)} <em>{name.slice(surnameStart + 1)}</em></>
                )}
              </h1>
              <p className="cv-hero-role">{headline}</p>
            </div>
          </div>
          {intro && (
            <div className="cv-hero-copy"><ReactMarkdown>{intro}</ReactMarkdown></div>
          )}
          <ul className="cv-hero-meta">
            {profile && <li><MapPin size={15} strokeWidth={1.6} aria-hidden />{getLocalized(profile.location, locale)}</li>}
            <li>{es ? "Inglés B2" : "English B2"}</li>
            <li>{es ? "Autorizado para trabajar en la UE" : "Authorised to work in the EU"}</li>
          </ul>
          <div className="cv-hero-actions">
            <CvPdfDownloadButton locale={locale} />
            {profile && (
              <a className="cv-button" href={`mailto:${profile.email}`}>
                <Mail size={18} strokeWidth={1.6} aria-hidden />{es ? "Contactar" : "Contact"}
              </a>
            )}
          </div>
          <div className="cv-hero-links">
            <a className="cv-hero-link" href="#experience">
              {es ? "Experiencia" : "Experience"} <ArrowDown size={17} strokeWidth={1.6} aria-hidden />
            </a>
            <CvChatLink label={es ? "Chat con IA" : "Ask my AI"} />
            <a className="cv-hero-link" href="#projects">
              {es ? "Cómo hice este CV" : "How I built this CV"}
            </a>
          </div>
        </div>
        {kpis.length > 0 && (
          <ul className="cv-metrics" aria-label={es ? "Trayectoria en números" : "Career highlights"}>
            {kpis.slice(0, metricTargets.length).map((kpi, index) => (
              <li className="cv-metric" key={kpi.caption}>
                <a href={metricTargets[index]}>
                  <strong>{kpi.value.replace(/^~/, "≈").replace(/(\d)%$/, "$1 %")}</strong>
                  <span>{kpi.caption}</span>
                </a>
              </li>
            ))}
          </ul>
        )}
      </div>
    </header>
  );
}
