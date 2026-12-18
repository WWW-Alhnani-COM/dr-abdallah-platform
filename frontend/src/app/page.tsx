"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { AuthPanel } from "@/components/auth/auth-panel";
import { getCurrentUser } from "@/lib/api";

export default function HomePage() {
  const router = useRouter();
  const [checkingSession, setCheckingSession] = useState(true);

  useEffect(() => {
    let active = true;

    getCurrentUser()
      .then(() => {
        if (active) router.replace("/student");
      })
      .catch(() => {
        if (active) setCheckingSession(false);
      });

    return () => {
      active = false;
    };
  }, [router]);

  if (checkingSession) {
    return (
      <main className="student-dashboard-loading" dir="rtl" aria-live="polite">
        <div className="student-loading-mark" />
        <p>جارٍ تجهيز مساحتك التعليمية...</p>
      </main>
    );
  }

  return <main className="auth-page"><AuthPanel mode="login" /></main>;
}
