import type { Metadata } from "next";
import type { ReactNode } from "react";
import "@fontsource-variable/inter";
import "./globals.css";
import { QueryProvider } from "@/shared/context/QueryProvider";
import { UiProvider } from "@/shared/context/UiContext";
import { AppLayout } from "@/shared/components/AppLayout";

export const metadata: Metadata = {
  title: "Hinos de Domingo da Igreja",
  description:
    "Escalas de hinos de domingo: montagem guiada, rodízio de músicos, assistente e exportação em Excel.",
};

export default function RootLayout({ children }: { children: ReactNode }) {
  return (
    <html lang="pt-BR">
      <body>
        <QueryProvider>
          <UiProvider>
            <AppLayout>{children}</AppLayout>
          </UiProvider>
        </QueryProvider>
      </body>
    </html>
  );
}
