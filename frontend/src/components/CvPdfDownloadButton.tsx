import { Download } from "lucide-react";
import type { Locale } from "@/lib/content/types";
import { cvPdfPath } from "@/lib/cvPdfDownload";

export function CvPdfDownloadButton({ locale }: { locale: Locale }) {
  const es = locale === "es";
  const description = es ? "Descargar PDF para portales de empleo (ATS)" : "Download PDF for job portals (ATS)";
  return (
    <div className="cv-downloads">
      <a className="cv-button cv-button-primary" href={cvPdfPath(locale)} download>
        <Download size={16} aria-hidden />{es ? "Descargar CV" : "Download CV"}
      </a>
      <a className="cv-button cv-ats" href={cvPdfPath(locale, true)} download title={description} aria-label={description}>
        PDF ATS
      </a>
    </div>
  );
}
