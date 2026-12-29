import { NextRequest, NextResponse } from "next/server";
import { getBackendBaseUrl } from "@/lib/backend-url";
import { backendProxyAuthHeaders } from "@/lib/backend-proxy-auth";

export const runtime = "nodejs";

const MAX_BODY_BYTES = 128 * 1024;
const UPSTREAM_TIMEOUT_MS = 80_000;
const RESPONSE_HEADERS = [
  "content-type",
  "content-disposition",
  "retry-after",
] as const;
const PDF_REQUEST_HEADERS = ["range", "if-range"] as const;
const PDF_RESPONSE_HEADERS = ["accept-ranges", "content-range", "etag", "last-modified"] as const;

type RouteContext = { params: Promise<{ path?: string[] }> };
class BodyTooLarge extends Error {}

async function readJsonBody(request: NextRequest, signal: AbortSignal) {
  if (Number(request.headers.get("content-length")) > MAX_BODY_BYTES) {
    throw new BodyTooLarge();
  }
  if (!request.body) return undefined;

  const body = new Uint8Array(MAX_BODY_BYTES);
  let length = 0;
  await request.body.pipeTo(new WritableStream<Uint8Array>({
    write(chunk) {
      if (length + chunk.byteLength > body.byteLength) throw new BodyTooLarge();
      body.set(chunk, length);
      length += chunk.byteLength;
    },
  }), { signal });
  return body.slice(0, length).buffer;
}

async function proxy(request: NextRequest, context: RouteContext) {
  const { path: segments = [] } = await context.params;
  const path = segments.join("/");
  const isCv = request.method === "GET" && path === "v1/cv";
  const isChat = request.method === "POST" && path === "v1/chat/completions";
  const isVoice = path === "v1/voice/sessions";
  const isContact = path === "v1/interview-contacts";
  if (!isCv && !isChat && !isVoice && !isContact) {
    return NextResponse.json({ code: "not_found" }, { status: 404 });
  }

  const headers = new Headers(backendProxyAuthHeaders());
  if (request.method === "POST") {
    const contentType = request.headers.get("content-type") ?? "";
    if (contentType.split(";")[0].trim().toLowerCase() !== "application/json") {
      return NextResponse.json({ code: "unsupported_media_type" }, { status: 415 });
    }
    if (request.headers.get("sec-fetch-site") === "cross-site") {
      return NextResponse.json({ code: "forbidden" }, { status: 403 });
    }
    headers.set("content-type", contentType);
    // Nginx overwrites x-real-ip, so a visitor cannot choose it. The API uses it for daily limits.
    const visitorAddress = isVoice || isContact ? request.headers.get("x-real-ip") : null;
    if (visitorAddress) headers.set("x-visitor-address", visitorAddress);
  } else if (isCv) {
    for (const name of PDF_REQUEST_HEADERS) {
      const value = request.headers.get(name);
      if (value !== null) headers.set(name, value);
    }
  }

  const target = new URL(`/api/${path}`, getBackendBaseUrl());
  if (isCv) target.search = request.nextUrl.search;
  const timeout = AbortSignal.timeout(UPSTREAM_TIMEOUT_MS);
  const signal = AbortSignal.any([request.signal, timeout]);

  try {
    const body = request.method === "POST" ? await readJsonBody(request, signal) : undefined;
    const response = await fetch(target, {
      method: request.method,
      headers,
      body,
      signal,
      cache: "no-store",
      redirect: "error",
    });

    const outHeaders = new Headers({ "Cache-Control": "no-store" });
    const allowedHeaders = isCv ? [...RESPONSE_HEADERS, ...PDF_RESPONSE_HEADERS] : RESPONSE_HEADERS;
    for (const name of allowedHeaders) {
      const value = response.headers.get(name);
      if (value !== null) outHeaders.set(name, value);
    }
    return new NextResponse(response.body, { status: response.status, headers: outHeaders });
  } catch (error) {
    if (error instanceof BodyTooLarge) {
      return NextResponse.json({ code: "request_too_large" }, { status: 413 });
    }
    if (timeout.aborted) {
      return NextResponse.json({ code: "backend_timeout" }, { status: 504 });
    }
    return NextResponse.json({ code: "backend_unreachable" }, { status: 502 });
  }
}

export { proxy as GET, proxy as POST };
