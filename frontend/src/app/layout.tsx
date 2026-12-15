import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = {
  title: "Dr Abdallah | English Learning",
  description: "An English-learning platform for secondary-school students.",
};

export default function RootLayout({
  children,
}: Readonly<{ children: React.ReactNode }>) {
  return (
    <html lang="ar" dir="rtl">
      <body>{children}</body>
    </html>
  );
}
