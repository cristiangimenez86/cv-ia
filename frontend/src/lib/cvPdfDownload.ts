import type { Locale } from "./content/types";

export function cvPdfPath(locale: Locale, ats = false): string {
  return `/cv/cv-cristian-gimenez-${locale}${ats ? "-ats" : ""}.pdf`;
}
