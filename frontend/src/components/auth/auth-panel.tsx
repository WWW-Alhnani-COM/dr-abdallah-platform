"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { FormEvent, useState } from "react";
import { beginGoogleSignIn, getCurrentUser, loginStudent, registerStudent } from "@/lib/api";
import { AeBrandMark } from "@/components/brand/ae-brand-mark";
import {useLanguage} from "@/components/i18n/language-provider";

type AuthMode = "login" | "register";

export function AuthPanel({ mode }: { mode: AuthMode }) {
  const router = useRouter();
  const {language}=useLanguage();const en=language==="en";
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
        setMessage(result.message || "Your account has been created and activated. You can sign in now.");
      } else {
        const result = await loginStudent({ email, password });
        const current = await getCurrentUser();
        if (current.roles?.includes("Doctor")) {
          setMessage(result.message || "Signed in successfully.");
          router.replace("/admin/dashboard");
          router.refresh();
        } else if (current.roles?.includes("Student")) {
          setMessage(result.message || "Signed in successfully.");
          router.replace("/student");
          router.refresh();
        } else {
          setError(en
            ? "This account does not have an enabled platform role. Contact the platform administrator."
            : "هذا الحساب لا يحمل دوراً مفعلاً في المنصة. يرجى التواصل مع إدارة المنصة.");
        }
      }
    } catch (cause) {
      setError(
        typeof cause === "object" && cause !== null && "message" in cause
          ? String(cause.message)
          : "An unexpected error occurred. Please try again.",
      );
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="auth-card" dir={en?"ltr":"rtl"} aria-labelledby="auth-title">
      <Link href="/" className="brand-mark" aria-label={en?"Dr Abdallah - Home":"Dr Abdallah - الرئيسية"}>
        <AeBrandMark variant="default" className="auth-brand-mark" />
      </Link>
      <p className="eyebrow">{en?"English learning platform":"منصة تعليم اللغة الإنجليزية"}</p>
      <h1 id="auth-title">{isRegister ? (en?"Create your student account":"أنشئ حسابك الدراسي") : (en?"Welcome back":"مرحباً بعودتك")}</h1>
      <p className="auth-description">
        {isRegister
          ? (en?"Start your learning journey and create an account to access your courses.":"ابدأ رحلتك التعليمية، وأنشئ حساباً للوصول إلى كورساتك.")
          : (en?"Sign in to continue your lessons and courses.":"سجّل الدخول لمتابعة محاضراتك وكورساتك.")}
      </p>

      <form className="auth-form" onSubmit={handleSubmit}>
        {isRegister && (
          <>
            <label htmlFor="fullName">{en?"Full name":"الاسم الكامل"}</label>
            <input id="fullName" autoComplete="name" value={fullName} onChange={(event) => setFullName(event.target.value)} required minLength={3} />
            <label htmlFor="grade">{en?"School grade":"الصف الدراسي"}</label>
            <select id="grade" value={gradeId} onChange={(event) => setGradeId(event.target.value)} required>
              <option value="grade-1">{en?"First Secondary":"الصف الأول الثانوي"}</option>
              <option value="grade-2">{en?"Second Secondary":"الصف الثاني الثانوي"}</option>
              <option value="grade-3">{en?"Third Secondary":"الصف الثالث الثانوي"}</option>
            </select>
          </>
        )}
        <label htmlFor="email">{en?"Email address":"البريد الإلكتروني"}</label>
        <input id="email" type="email" autoComplete="email" value={email} onChange={(event) => setEmail(event.target.value)} required />
        <label htmlFor="password">{en?"Password":"كلمة المرور"}</label>
        <input id="password" type="password" autoComplete={isRegister ? "new-password" : "current-password"} value={password} onChange={(event) => setPassword(event.target.value)} required minLength={10} />
        {isRegister && <p className="field-hint">{en?"Password must contain at least 10 characters.":"يجب أن تتكون كلمة المرور من 10 أحرف على الأقل."}</p>}
        {!isRegister && <Link className="text-link forgot-link" href="/auth/forgot-password">{en?"Forgot password?":"نسيت كلمة المرور؟"}</Link>}
        <button className="primary-button" type="submit" disabled={busy}>
          {busy ? (isRegister ? (en?"Creating account...":"جارٍ إنشاء الحساب...") : (en?"Signing in...":"جارٍ تسجيل الدخول...")) : isRegister ? (en?"Create account":"إنشاء الحساب") : (en?"Sign in":"تسجيل الدخول")}
        </button>
      </form>
      <div className="auth-divider"><span>{en?"OR":"أو"}</span></div>
      <button className="secondary-button google-button" type="button" onClick={beginGoogleSignIn}>
        <span className="google-mark" aria-hidden="true">G</span>
        {en?"Continue with Google":"المتابعة باستخدام Google"}
      </button>

      {error && <p className="form-alert error" role="alert">{error}</p>}
      {message && <p className="form-alert success" role="status">{message}</p>}

      <p className="auth-switch">
        {isRegister ? (en?"Already have an account?":"لديك حساب بالفعل؟") : (en?"Need an account?":"ليس لديك حساب؟")}{" "}
        <Link className="text-link" href={isRegister ? "/auth/login" : "/auth/register"}>
          {isRegister ? (en?"Sign in":"تسجيل الدخول") : (en?"Create account":"إنشاء حساب")}
        </Link>
      </p>
      <p className="terms-note">{en?"By continuing to use the platform, you agree to the Terms of Use and Privacy Policy.":"بمتابعة استخدام المنصة، فإنك توافق على شروط الاستخدام وسياسة الخصوصية."}</p>
    </section>
  );
}
