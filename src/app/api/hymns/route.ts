import { NextResponse } from "next/server";
import { createHymn } from "@/server/service";
import { errorResponse, readJsonBody } from "@/server/http";

export const runtime = "nodejs";
export const dynamic = "force-dynamic";

export async function POST(request: Request): Promise<NextResponse> {
  try {
    const hymn = await createHymn(await readJsonBody(request));
    return NextResponse.json(hymn, { status: 201 });
  } catch (error) {
    return errorResponse(error);
  }
}
