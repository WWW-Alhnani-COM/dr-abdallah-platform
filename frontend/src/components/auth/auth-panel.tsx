"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { FormEvent, useState } from "react";
import { beginGoogleSignIn, loginStudent, registerStudent } from "@/lib/api";
import { AeBrandMark } from "@/components/brand/ae-brand-mark";

type AuthMode = "login" | "register";

export function AuthPanel({ mode }: { mode: AuthMode }) {
  const router = useRouter();
  const isRegister = mode === "register";
  const [fullName, setFullName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [gradeId, setGradeId] = useState("grade-1");
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage("");
    setError("");
    setBusy(true);

    try {
      if (isRegister) {
        const result = await registerStudent({ fullName, email, password, gradeId });
        setMessage(result.message || "تم إنشاء الحساب وتفعيله بنجاح. يمكنك تسجيل الدخول الآن.");
      } else {
        const result = await loginStudent({ email, password });
        setMessage(result.message || "تم تسجيل الدخول بنجاح.");
        router.replace("/");
        router.refresh();
      }
    } catch (cause) {
      setError(
        typeof cause === "object" && cause !== null && "message" in cause
          ? String(cause.message)
          : "حدث خطأ غير متوقع. حاول مرة أخرى.",
      );
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="auth-card" aria-labelledby="auth-title">
      <Link href="/" className="brand-mark" aria-label="Dr Abdallah - الرئيسية">
        <AeBrandMark variant="default" className="auth-brand-mark" />
      </Link>
      <p className="eyebrow">منصة تعليم اللغة الإنجليزية</p>
      <h1 id="auth-title">{isRegister ? "أنشئ حسابك الدراسي" : "مرحباً بعودتك"}</h1>
      <p className="auth-description">
        {isRegister
          ? "ابدأ رحلتك التعليمية، وأنشئ حساباً للوصول إلى كورساتك."
          : "سجّل الدخول لمتابعة محاضراتك وكورساتك."}
      </p>

      <form className="auth-form" onSubmit={handleSubmit}>
        {isRegister && (
          <>
            <label htmlFor="fullName">الاسم الكامل</label>
            <input id="fullName" autoComplete="name" value={fullName} onChange={(event) => setFullName(event.target.value)} required minLength={3} />
            <label htmlFor="grade">الصف الدراسي</label>
            <select id="grade" value={gradeId} onChange={(event) => setGradeId(event.target.value)} required>
              <option value="grade-1">الصف الأول الثانوي</option>
              <option value="grade-2">الصف الثاني الثانوي</option>
              <option value="grade-3">الصف الثالث الثانوي</option>
            </select>
          </>
        )}
        <label htmlFor="email">البريد الإلكتروني</label>
        <input id="email" type="email" autoComplete="email" value={email} onChange={(event) => setEmail(event.target.value)} required />
        <label htmlFor="password">كلمة المرور</label>
        <input id="password" type="password" autoComplete={isRegister ? "new-password" : "current-password"} value={password} onChange={(event) => setPassword(event.target.value)} required minLength={10} />
        {isRegister && <p className="field-hint">يجب أن تتكون كلمة المرور من 10 أحرف على الأقل.</p>}
        {!isRegister && <Link className="text-link forgot-link" href="/auth/forgot-password">نسيت كلمة المرور؟</Link>}
        <button className="primary-button" type="submit" disabled={busy}>
          {busy ? (isRegister ? "جارٍ إنشاء الحساب..." : "جارٍ تسجيل الدخول...") : isRegister ? "إنشاء الحساب" : "تسجيل الدخول"}
        </button>
      </form>
      <div className="auth-divider"><span>أو</span></div>
      <button className="secondary-button google-button" type="button" onClick={beginGoogleSignIn}>
        <span className="google-mark" aria-hidden="true">G</span>
        المتابعة باستخدام Google
      </button>

      {error && <p className="form-alert error" role="alert">{error}</p>}
      {message && <p className="form-alert success" role="status">{message}</p>}

      <p className="auth-switch">
        {isRegister ? "لديك حساب بالفعل؟" : "ليس لديك حساب؟"}{" "}
        <Link className="text-link" href={isRegister ? "/auth/login" : "/auth/register"}>
          {isRegister ? "تسجيل الدخول" : "إنشاء حساب"}
        </Link>
      </p>
      <p className="terms-note">بمتابعة استخدام المنصة، فإنك توافق على شروط الاستخدام وسياسة الخصوصية.</p>
    </section>
  );
}
