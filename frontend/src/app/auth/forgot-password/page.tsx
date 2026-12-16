"use client";

import Link from "next/link";\nimport { AeBrandMark } from "@/components/brand/ae-brand-mark";
import { FormEvent, useState } from "react";
import { requestPasswordReset } from "@/lib/api";

export default function ForgotPasswordPage() {
  const [email, setEmail] = useState("");
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setBusy(true);
    setMessage("");
    setError("");
    try {
      const result = await requestPasswordReset(email);
      setMessage(result.message || "إذا كان البريد مسجلاً، فستصلك تعليمات استعادة كلمة المرور.");
    } catch (cause) {
      setError(typeof cause === "object" && cause !== null && "message" in cause
        ? String(cause.message)
        : "تعذر إرسال الطلب حالياً.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className="auth-page">
      <section className="auth-card" aria-labelledby="reset-title">
        <Link href="/" className="brand-mark" aria-label="Dr Abdallah - الرئيسية"><AeBrandMark variant="default" className="auth-brand-mark" /></Link>
        <p className="eyebrow">استعادة الوصول</p>
        <h1 id="reset-title">نسيت كلمة المرور؟</h1>
        <p className="auth-description">أدخل بريدك الإلكتروني وسنرسل لك تعليمات إعادة تعيين كلمة المرور إذا كان الحساب مسجلاً.</p>
        <form className="auth-form" onSubmit={handleSubmit}>
          <label htmlFor="email">البريد الإلكتروني</label>
          <input id="email" type="email" autoComplete="email" value={email} onChange={(event) => setEmail(event.target.value)} required />
          <button className="primary-button" type="submit" disabled={busy}>{busy ? "جارٍ الإرسال..." : "إرسال التعليمات"}</button>
        </form>
        {error && <p className="form-alert error" role="alert">{error}</p>}
        {message && <p className="form-alert success" role="status">{message}</p>}
        <p className="auth-switch"><Link href="/auth/login" className="text-link">العودة إلى تسجيل الدخول</Link></p>
      </section>
    </main>
  );
}
