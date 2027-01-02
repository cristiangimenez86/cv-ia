import {
  killPortListeners,
  spawnInherited,
  spawnNpmInherited,
  waitForExit,
  waitForHttpOk
} from "./lib/process-utils.mjs";
import { access, readFile } from "node:fs/promises";
import assert from "node:assert/strict";
import { once } from "node:events";
import { createServer } from "node:http";
import path from "node:path";

const baseUrl = process.env.CV_BASE_URL ?? "http://localhost:3000";
const parsedBaseUrl = new URL(baseUrl);
const targetPort =
  Number(parsedBaseUrl.port) || (parsedBaseUrl.protocol === "https:" ? 443 : 80);
const locales = ["en", "es"];
const requiredSectionIds = [
  "about",
  "core-skills",
  "key-achievements",
  "experience",
  "projects",
  "education",
  "certifications",
  "languages",
  "contact"
];

const frontendDir = path.resolve(process.cwd(), "frontend");
const standaloneServerCandidates = [
  path.join(frontendDir, ".next", "standalone", "server.js"),
  path.join(frontendDir, ".next", "standalone", "frontend", "server.js")
];

const pdfEtag = '"cv-fixture"';
const pdfBackend = createServer((request, response) => {
  if (request.url !== "/api/v1/cv?lang=es" ||
      request.headers.range !== "bytes=0-3" ||
      request.headers["if-range"] !== pdfEtag) {
    response.writeHead(400).end();
    return;
  }

  response.writeHead(206, {
    "Accept-Ranges": "bytes",
    "Content-Range": "bytes 0-3/10",
    "Content-Type": "application/pdf",
    ETag: pdfEtag
  }).end("%PDF");
});

const fileExists = async (targetPath) => {
  try {
    await access(targetPath);
    return true;
  } catch {
    return false;
  }
};

let server = null;
let shuttingDown = false;

const shutdown = async () => {
  if (shuttingDown) return;
  shuttingDown = true;

  if (server && server.exitCode === null && !server.killed) {
    server.kill("SIGINT");
    await waitForExit(server, 5000);
  }

  if (server && server.exitCode === null && !server.killed) {
    server.kill("SIGTERM");
    await waitForExit(server, 3000);
  }

  // Fallback cleanup in case child process tree leaves listeners behind.
  await killPortListeners(targetPort, { excludePids: [process.pid] });

  if (pdfBackend.listening) {
    await new Promise((resolve, reject) => {
      pdfBackend.close(error => error ? reject(error) : resolve());
      pdfBackend.closeAllConnections();
    });
  }
};

process.on("SIGINT", () => {
  void shutdown().finally(() => process.exit(130));
});
process.on("SIGTERM", () => {
  void shutdown().finally(() => process.exit(143));
});

try {
  await killPortListeners(targetPort, { excludePids: [process.pid] });
  pdfBackend.listen(0, "127.0.0.1");
  await once(pdfBackend, "listening");
  const env = {
    ...process.env,
    PORT: String(targetPort),
    BACKEND_INTERNAL_URL: `http://127.0.0.1:${pdfBackend.address().port}`
  };
  const standaloneServerPath = (
    await Promise.all(
      standaloneServerCandidates.map(async (candidate) =>
        (await fileExists(candidate)) ? candidate : null
      )
    )
  ).find(Boolean);

  if (standaloneServerPath) {
    server = spawnInherited("node", [standaloneServerPath], {
      cwd: frontendDir,
      env
    });
  } else {
    server = spawnNpmInherited(["--prefix", "frontend", "run", "start", "--", "-p", String(targetPort)], { env });
  }
  await waitForHttpOk(`${baseUrl}/en`);

  for (const locale of locales) {
    const response = await fetch(`${baseUrl}/${locale}`);
    const html = await response.text();
    if (!new RegExp(`<html\\b[^>]*\\blang="${locale}"(?=[\\s>])`, "i").test(html)) {
      throw new Error(`Missing html lang="${locale}" on /${locale}`);
    }
    if (!html.toLowerCase().includes("<h1")) {
      throw new Error(`Missing H1 heading on /${locale}`);
    }
    for (const suffix of ["", "-ats"]) {
      const file = `cv-cristian-gimenez-${locale}${suffix}.pdf`;
      assert.ok(html.includes(`href="/cv/${file}"`), `Missing download for ${file}`);
      const pdf = await readFile(path.join(frontendDir, "public/cv", file));
      assert.equal(pdf.subarray(0, 5).toString(), "%PDF-");
      assert.deepEqual(pdf, await readFile(path.join("output/pdf", file)));
    }
    for (const id of ["experience-ust", "experience-metrocard"]) {
      assert.ok(html.includes(`href="#${id}"`) && html.includes(`id="${id}"`), `Broken metric: ${id}`);
    }
    for (const sectionId of requiredSectionIds) {
      if (!html.includes(`id="${sectionId}"`)) {
        throw new Error(`Missing section id "${sectionId}" on /${locale}`);
      }
    }
  }

  const notFound = await fetch(`${baseUrl}/missing-page.example`);
  assert.equal(notFound.status, 404);
  const nonce = notFound.headers.get("content-security-policy")?.match(/'nonce-([^']+)'/)?.[1];
  assert.ok(nonce, "The application 404 must have a nonce-based CSP");
  assert.ok((await notFound.text()).includes(`nonce="${nonce}"`), "The 404 markup must use the CSP nonce");
  const secondNotFound = await fetch(`${baseUrl}/missing-page.example`);
  assert.notEqual(secondNotFound.headers.get("content-security-policy"), notFound.headers.get("content-security-policy"));
  await secondNotFound.arrayBuffer();

  const partialPdf = await fetch(`${baseUrl}/api/v1/cv?lang=es`, {
    headers: { Range: "bytes=0-3", "If-Range": pdfEtag }
  });
  assert.equal(partialPdf.status, 206);
  assert.equal(partialPdf.headers.get("content-range"), "bytes 0-3/10");
  assert.equal(partialPdf.headers.get("accept-ranges"), "bytes");
  assert.equal(partialPdf.headers.get("etag"), pdfEtag);
  assert.equal(await partialPdf.text(), "%PDF");

  console.log("Locale pages, 404 CSP, and PDF range validation passed.");
} finally {
  await shutdown();
}
