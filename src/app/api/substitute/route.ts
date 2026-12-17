import { NextResponse } from "next/server";
import { applySubstitute } from "@/server/service";
import { errorResponse, readJsonBody } from "@/server/http";

export const runtime = "nodejs";
export const dynamic = "force-dynamic";

/** Aplica a troca de substituto em uma função de um domingo. */
export async function POST(request: Request): Promise<NextResponse> {
  try {
    const plan = await applySubstitute(await readJsonBody(request));
    return NextResponse.json(plan);
  } catch (error) {
    return errorResponse(error);
  }
}
