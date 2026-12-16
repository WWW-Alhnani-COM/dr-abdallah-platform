"use client";

import Link from "next/link";
import { FormEvent, useState } from "react";
import { completeGoogleRegistration } from "@/lib/api";
import { AeLogo } from "@/components/brand/ae-logo";

export default function CompleteGoogleRegistrationPage() {
  const [gradeCode, setGradeCode] = useState("grade-1");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setBusy(true);
    setError("");
    try {
      await completeGoogleRegistration(gradeCode);
      window.location.assign("/");
    } catch (cause) {
      setError(
        typeof cause === "object" && cause !== null && "message" in cause
          ? String(cause.message)
          : "تعذر إكمال إنشاء الحساب باستخدام Google.",
      );
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className="auth-page">
      <section className="auth-card" aria-labelledby="google-complete-title">
        <Link href="/" className="brand-mark"><AeLogo className="auth-brand-logo" variant="horizontal" /></Link>
        <p className="eyebrow">خطوة أخيرة</p>
        <h1 id="google-complete-title">حدد صفك الدراسي</h1>
        <p className="auth-description">تم التحقق من حساب Google. اختر صفك لإكمال إنشاء حساب الطالب.</p>
        <form className="auth-form" onSubmit={handleSubmit}>
          <label htmlFor="google-grade">الصف الدراسي</label>
          <select id="google-grade" value={gradeCode} onChange={(event) => setGradeCode(event.target.value)}>
            <option value="grade-1">الصف الأول الثانوي</option>
            <option value="grade-2">الصف الثاني الثانوي</option>
            <option value="grade-3">الصف الثالث الثانوي</option>
          </select>
          <button className="primary-button" type="submit" disabled={busy}>{busy ? "جارٍ إنشاء الحساب..." : "إكمال إنشاء الحساب"}</button>
        </form>
        {error && <p className="form-alert error" role="alert">{error}</p>}
      </section>
    </main>
  );
}
