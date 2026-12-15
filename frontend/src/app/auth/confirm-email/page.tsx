"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { confirmStudentEmail } from "@/lib/api";

export default function ConfirmEmailPage() {
  const [status, setStatus] = useState<"loading" | "success" | "error">("loading");
  const [message, setMessage] = useState("جارٍ التحقق من رابط التفعيل...");

  useEffect(() => {
    const params = new URLSearchParams(window.location.search);
    const userId = params.get("userId");
    const token = params.get("token");
    if (!userId || !token) {
      setStatus("error");
      setMessage("رابط التفعيل غير مكتمل.");
      return;
    }

    confirmStudentEmail(userId, token)
      .then((result) => {
        setStatus("success");
        setMessage(result.message);
      })
      .catch((error: unknown) => {
        setStatus("error");
        setMessage(
          typeof error === "object" && error !== null && "message" in error
            ? String(error.message)
            : "تعذر تفعيل البريد الإلكتروني. اطلب رابطاً جديداً.",
        );
      });
  }, []);

  return (
    <main className="auth-page">
      <section className="auth-card" aria-labelledby="confirm-title">
        <Link href="/" className="brand-mark"><span className="brand-symbol">DA</span><span>Dr Abdallah</span></Link>
        <p className="eyebrow">تفعيل الحساب</p>
        <h1 id="confirm-title">تأكيد البريد الإلكتروني</h1>
        <p className={`form-alert ${status === "error" ? "error" : "success"}`} role="status">{message}</p>
        {status === "success" && <Link className="primary-button link-button" href="/auth/login">الانتقال لتسجيل الدخول</Link>}
        {status === "error" && <Link className="text-link" href="/auth/register">العودة لإنشاء حساب</Link>}
      </section>
    </main>
  );
}
