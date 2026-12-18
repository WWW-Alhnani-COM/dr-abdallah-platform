import type { Metadata } from "next";
import "./globals.css";
import "./responsive-overrides.css";
import { LanguageProvider } from "@/components/i18n/language-provider";
import { PlatformNavigationShell } from "@/components/navigation/platform-navigation-shell";

export const metadata: Metadata = {
 title: "د. عبدالله | منصة تعليم اللغة الإنجليزية",
 description: "منصة تعليمية متخصصة في اللغة الإنجليزية لطلاب الصفوف الأول والثاني والثالث الثانوي.",
 applicationName: "Dr. Abdallah English Platform",
 icons: { icon: "/ae-mark.svg" },
};

export default function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
 return <html lang="ar" dir="rtl"><body><LanguageProvider><PlatformNavigationShell>{children}</PlatformNavigationShell></LanguageProvider></body></html>;
}
