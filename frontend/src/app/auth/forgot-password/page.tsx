"use client";

import Link from "next/link";
import { AeBrandMark } from "@/components/brand/ae-brand-mark";
import { FormEvent, useState } from "react";
import { requestPasswordReset } from "@/lib/api";
import {useLanguage} from "@/components/i18n/language-provider";

export default function ForgotPasswordPage() {\n  const {language}=useLanguage();const en=language==="en";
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
      setMessage(result.message || "{en?"If the email is registered, password recovery instructions will be sent.":"إذا كان البريد مسجلاً، فستصلك تعليمات استعادة كلمة المرور."}");
    } catch (cause) {
      setError(typeof cause === "object" && cause !== null && "message" in cause
        ? String(cause.message)
        : "تعذر إرسال الطلب حالياً.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className="auth-page" dir={en?"ltr":"rtl"}>
      <section className="auth-card" dir={en?"ltr":"rtl"} aria-labelledby="reset-title">
        <Link href="/" className="brand-mark" aria-label={en?"Dr Abdallah - Home":"Dr Abdallah - الرئيسية"}><AeBrandMark variant="default" className="auth-brand-mark" /></Link>
        <p className="eyebrow">{en?"ACCOUNT RECOVERY":"استعادة الوصول"}</p>
        <h1 id="reset-title">{en?"Forgot your password?":"نسيت كلمة المرور؟"}</h1>
        <p className="auth-description">{en?"Enter your email and we will send password reset instructions if the account exists.":"أدخل بريدك الإلكتروني وسنرسل لك تعليمات إعادة تعيين كلمة المرور إذا كان الحساب مسجلاً."}</p>
        <form className="auth-form" onSubmit={handleSubmit}>
          <label htmlFor="email">{en?"Email address":"البريد الإلكتروني"}</label>
          <input id="email" type="email" autoComplete="email" value={email} onChange={(event) => setEmail(event.target.value)} required />
          <button className="primary-button" type="submit" disabled={busy}>{busy ? (en?"Sending...":"جارٍ الإرسال...") : (en?"Send instructions":"إرسال التعليمات")}</button>
        </form>
        {error && <p className="form-alert error" role="alert">{error}</p>}
        {message && <p className="form-alert success" role="status">{message}</p>}
        <p className="auth-switch"><Link href="/auth/login" className="text-link">{en?"Back to sign in":"العودة إلى تسجيل الدخول"}</Link></p>
      </section>
    </main>
  );
}
