import { NextResponse } from "next/server";
import { setUnavailable } from "@/server/service";
import { errorResponse, readJsonBody } from "@/server/http";

export const runtime = "nodejs";
export const dynamic = "force-dynamic";

export async function PUT(request: Request): Promise<NextResponse> {
  try {
    return NextResponse.json(await setUnavailable(await readJsonBody(request)));
  } catch (error) {
    return errorResponse(error);
  }
}
