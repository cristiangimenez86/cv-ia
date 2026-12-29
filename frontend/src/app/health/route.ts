import { NextResponse } from "next/server";
import { getBackendBaseUrl } from "@/lib/backend-url";

export const runtime = "nodejs";

export async function GET() {
  const backend = getBackendBaseUrl();
  try {
    const res = await fetch(`${backend}/health`, { cache: "no-store", redirect: "error", signal: AbortSignal.timeout(3000) });
    const body = await res.arrayBuffer();
    const headers = new Headers();
    const ct = res.headers.get("content-type");
    if (ct) {
      headers.set("content-type", ct);
    }
    return new NextResponse(body, { status: res.status, headers });
  } catch (err) {
    console.error("[health proxy] backend unreachable:", err);
    return NextResponse.json(
      { status: "unhealthy", error: "backend_unreachable" },
      { status: 502 },
    );
  }
}
