import { NextResponse } from "next/server";
import { deleteHymn, updateHymn } from "@/server/service";
import { errorResponse, readJsonBody } from "@/server/http";
import { badRequest } from "@/server/validation";

export const runtime = "nodejs";
export const dynamic = "force-dynamic";

function parseId(id: string): number {
  const parsed = Number(id);
  if (!Number.isInteger(parsed) || parsed <= 0) {
    throw badRequest("Identificador de hino inválido.");
  }
  return parsed;
}

export async function PUT(
  request: Request,
  context: { params: Promise<{ id: string }> },
): Promise<NextResponse> {
  try {
    const { id } = await context.params;
    const hymn = await updateHymn(parseId(id), await readJsonBody(request));
    return NextResponse.json(hymn);
  } catch (error) {
    return errorResponse(error);
  }
}

export async function DELETE(
  _request: Request,
  context: { params: Promise<{ id: string }> },
): Promise<NextResponse> {
  try {
    const { id } = await context.params;
    await deleteHymn(parseId(id));
    return NextResponse.json({ ok: true });
  } catch (error) {
    return errorResponse(error);
  }
}
