"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { AuthPanel } from "@/components/auth/auth-panel";
import { getCurrentUser } from "@/lib/api";

export default function HomePage() {
  const router = useRouter();
  const [checkingSession, setCheckingSession] = useState(true);
  const [sessionError, setSessionError] = useState("");

  useEffect(() => {
    let active = true;

    getCurrentUser()
      .then((current) => {
        if (!active) return;
        if (current.roles?.includes("Doctor")) {
          router.replace("/admin/dashboard");
        } else if (current.roles?.includes("Student")) {
          router.replace("/student");
        } else {
          setSessionError("هذا الحساب لا يمتلك دوراً مفعلاً للوصول إلى المنصة.");
          setCheckingSession(false);
        }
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

  return (
    <main className="auth-page">
      {sessionError ? <p className="form-alert error" role="alert">{sessionError}</p> : null}
      <AuthPanel mode="login" />
    </main>
  );
}
