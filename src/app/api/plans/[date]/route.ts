import { NextResponse } from "next/server";
import { updatePlan } from "@/server/service";
import { errorResponse, readJsonBody } from "@/server/http";

export const runtime = "nodejs";
export const dynamic = "force-dynamic";

export async function PATCH(
  request: Request,
  context: { params: Promise<{ date: string }> },
): Promise<NextResponse> {
  try {
    const { date } = await context.params;
    const plan = await updatePlan(date, await readJsonBody(request));
    return NextResponse.json(plan);
  } catch (error) {
    return errorResponse(error);
  }
}
