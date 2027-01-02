import { copyFileSync, mkdirSync } from "node:fs";
import { resolve } from "node:path";

// Both editions are public and should remain downloadable even if the API is offline.
const destination = resolve("public/cv");
mkdirSync(destination, { recursive: true });
for (const lang of ["en", "es"]) {
  for (const variant of ["", "-ats"]) {
    const file = `cv-cristian-gimenez-${lang}${variant}.pdf`;
    copyFileSync(resolve("../output/pdf", file), resolve(destination, file));
  }
}
