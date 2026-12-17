import { NextResponse } from "next/server";
import { exportWorkbook } from "@/server/service";
import { errorResponse, readJsonBody } from "@/server/http";
import { requireIsoDate, stringArray } from "@/server/validation";

export const runtime = "nodejs";
export const dynamic = "force-dynamic";

function xlsxResponse(buffer: Buffer): NextResponse {
  return new NextResponse(new Uint8Array(buffer), {
    headers: {
      "Content-Type":
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
      "Content-Disposition":
        'attachment; filename="escala-hinos-de-domingo.xlsx"',
    },
  });
}

export async function GET(): Promise<NextResponse> {
  try {
    return xlsxResponse(await exportWorkbook());
  } catch (error) {
    return errorResponse(error);
  }
}

export async function POST(request: Request): Promise<NextResponse> {
  try {
    const body = await readJsonBody(request);
    const dates = stringArray(body, "dates").map((date) =>
      requireIsoDate(date, "dates"),
    );
    return xlsxResponse(await exportWorkbook(dates));
  } catch (error) {
    return errorResponse(error);
  }
}
