import { NextResponse } from "next/server";
import {
  assistantAsk,
  assistantExplain,
  assistantProblems,
  assistantWhatsApp,
} from "@/server/service";
import { errorResponse, readJsonBody } from "@/server/http";
import { badRequest, requireString } from "@/server/validation";

export const runtime = "nodejs";
export const dynamic = "force-dynamic";

/**
 * Assistente: { kind: "problems" } | { kind: "explain", date } |
 * { kind: "ask", question } | { kind: "whatsapp", date }.
 */
export async function POST(request: Request): Promise<NextResponse> {
  try {
    const body = await readJsonBody(request);
    const kind = body["kind"];
    if (kind === "problems") {
      return NextResponse.json({ problems: await assistantProblems() });
    }
    if (kind === "explain") {
      const date = requireString(body, "date", 10);
      return NextResponse.json({ lines: await assistantExplain(date) });
    }
    if (kind === "ask") {
      const question = requireString(body, "question", 500);
      return NextResponse.json({ answer: await assistantAsk(question) });
    }
    if (kind === "whatsapp") {
      const date = requireString(body, "date", 10);
      return NextResponse.json({ text: await assistantWhatsApp(date) });
    }
    throw badRequest(
      'O campo "kind" deve ser "problems", "explain", "ask" ou "whatsapp".',
    );
  } catch (error) {
    return errorResponse(error);
  }
}
