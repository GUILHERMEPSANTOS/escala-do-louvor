import { NextResponse } from "next/server";
import { createMusician } from "@/server/service";
import { errorResponse, readJsonBody } from "@/server/http";

export const runtime = "nodejs";
export const dynamic = "force-dynamic";

export async function POST(request: Request): Promise<NextResponse> {
  try {
    const musician = await createMusician(await readJsonBody(request));
    return NextResponse.json(musician, { status: 201 });
  } catch (error) {
    return errorResponse(error);
  }
}
