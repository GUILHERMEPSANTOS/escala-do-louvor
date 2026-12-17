import { NextResponse } from "next/server";
import { getState } from "@/server/service";
import { errorResponse } from "@/server/http";

export const runtime = "nodejs";
export const dynamic = "force-dynamic";

export async function GET(): Promise<NextResponse> {
  try {
    return NextResponse.json(await getState());
  } catch (error) {
    return errorResponse(error);
  }
}
