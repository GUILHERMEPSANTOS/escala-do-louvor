import { NextResponse } from "next/server";
import { generatePlans, parseGenerateRequest } from "@/server/service";
import { errorResponse, readJsonBody } from "@/server/http";

export const runtime = "nodejs";
export const dynamic = "force-dynamic";

export async function POST(request: Request): Promise<NextResponse> {
  try {
    const generated = await generatePlans(
      parseGenerateRequest(await readJsonBody(request)),
    );
    return NextResponse.json({ plans: generated });
  } catch (error) {
    return errorResponse(error);
  }
}
