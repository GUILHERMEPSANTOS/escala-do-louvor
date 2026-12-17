import { NextResponse } from "next/server";
import { setResponse } from "@/server/service";
import { errorResponse, readJsonBody } from "@/server/http";

export const runtime = "nodejs";
export const dynamic = "force-dynamic";

/** Registra "Posso"/"Não posso" e devolve o substituto sugerido. */
export async function POST(request: Request): Promise<NextResponse> {
  try {
    const result = await setResponse(await readJsonBody(request));
    return NextResponse.json(result);
  } catch (error) {
    return errorResponse(error);
  }
}
