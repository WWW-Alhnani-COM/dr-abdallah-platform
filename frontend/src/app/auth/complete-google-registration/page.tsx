"use client";

import Link from "next/link";
import { FormEvent, useState } from "react";
import { completeGoogleRegistration } from "@/lib/api";
import { AeLogo } from "@/components/brand/ae-logo";
import {useLanguage} from "@/components/i18n/language-provider";

export default function CompleteGoogleRegistrationPage() {\n  const {language}=useLanguage();const en=language==="en";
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
    <main className="auth-page" dir={en?"ltr":"rtl"}>
      <section className="auth-card" dir={en?"ltr":"rtl"} aria-labelledby="google-complete-title">
        <Link href="/" className="brand-mark"><AeLogo className="auth-brand-logo" variant="horizontal" /></Link>
        <p className="eyebrow">{en?"ONE LAST STEP":"خطوة أخيرة"}</p>
        <h1 id="google-complete-title">{en?"Choose your school grade":"حدد صفك الدراسي"}</h1>
        <p className="auth-description">{en?"Your Google account is verified. Choose your grade to complete your student account.":"تم التحقق من حساب Google. اختر صفك لإكمال إنشاء حساب الطالب."}</p>
        <form className="auth-form" onSubmit={handleSubmit}>
          <label htmlFor="google-grade">{en?"School grade":"الصف الدراسي"}</label>
          <select id="google-grade" value={gradeCode} onChange={(event) => setGradeCode(event.target.value)}>
            <option value="grade-1">{en?"First Secondary":"الصف الأول الثانوي"}</option>
            <option value="grade-2">{en?"Second Secondary":"الصف الثاني الثانوي"}</option>
            <option value="grade-3">{en?"Third Secondary":"الصف الثالث الثانوي"}</option>
          </select>
          <button className="primary-button" type="submit" disabled={busy}>{busy ? (en?"Creating account...":"جارٍ إنشاء الحساب...") : (en?"Complete registration":"إكمال إنشاء الحساب")}</button>
        </form>
        {error && <p className="form-alert error" role="alert">{error}</p>}
      </section>
    </main>
  );
}
