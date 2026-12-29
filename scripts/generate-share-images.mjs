/**
 * Generates the pictures shown when the site is shared (LinkedIn, WhatsApp, Slack), from content/.
 * Run on Windows so they keep the Segoe UI font: node scripts/generate-share-images.mjs
 */
import { readFileSync } from "node:fs";
import { createRequire } from "node:module";

const { chromium } = createRequire(new URL("../frontend/package.json", import.meta.url))("playwright");
const root = new URL("../", import.meta.url);
const { profile, siteUrl } = JSON.parse(readFileSync(new URL("content/site.json", root), "utf8"));
const photo = readFileSync(new URL(`frontend/public${profile.photoSrc}`, root)).toString("base64");
const escape = (text) => text.replace(/[&<>]/g, (c) => `&#${c.charCodeAt(0)};`);
const callToAction = { es: "Leé mi CV o hablá con mi versión digital", en: "Read my CV or talk to my digital version" };
const technologies = [".NET", "Azure", "React", { es: "IA", en: "AI" }];

const browser = await chromium.launch({ channel: "msedge" });
const page = await browser.newPage({ viewport: { width: 1200, height: 630 } });
for (const locale of ["es", "en"]) {
  await page.setContent(`<style>
    body { margin: 0; width: 1200px; height: 630px; box-sizing: border-box; padding: 0 84px; display: flex; align-items: center; gap: 64px; background: #141411; color: #f0efe8; font-family: "Segoe UI", sans-serif; border-bottom: 12px solid #e5bc82; }
    img { width: 290px; height: 290px; flex: none; border-radius: 50%; object-fit: cover; border: 4px solid #e5bc82; }
    h1 { margin: 0; font: 600 82px/1.05 Georgia, serif; letter-spacing: -2px; } h1 em { color: #e5bc82; }
    h2 { margin: 14px 0 0; font-size: 40px; font-weight: 400; color: #c5c1b1; }
    p { margin: 34px 0 0; font-size: 31px; } ul { display: flex; gap: 14px; margin: 26px 0 0; padding: 0; list-style: none; }
    li { padding: 8px 20px; border: 1px solid #65482b; border-radius: 9px; background: #22221d; color: #e5bc82; font-size: 25px; }
    small { display: block; margin-top: 34px; font-size: 25px; color: #999583; }
  </style><img src="data:image/jpeg;base64,${photo}"><div>
    <h1>${escape(profile.fullName).replace(/ (\S+)$/, " <em>$1</em>")}</h1><h2>${escape(profile.headline[locale])}</h2>
    <p>${callToAction[locale]}</p><ul>${technologies.map((t) => `<li>${t[locale] ?? t}</li>`).join("")}</ul>
    <small>${escape(new URL(siteUrl).host)}</small></div>`);
  await page.screenshot({ path: new URL(`frontend/public/assets/share-${locale}.png`, root).pathname.replace(/^\/(?=[A-Z]:)/i, "") });
}
await browser.close();
