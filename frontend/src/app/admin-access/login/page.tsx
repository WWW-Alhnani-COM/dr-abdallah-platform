"use client";

import Link from "next/link";
import { FormEvent, useState } from "react";
import { useRouter } from "next/navigation";
import { AeBrandMark } from "@/components/brand/ae-brand-mark";
import { useLanguage } from "@/components/i18n/language-provider";
import { getCurrentUser, loginStudent } from "@/lib/api";
import { getAdminOverview } from "@/lib/admin-management";

export default function AdminAccessLoginPage() {
  const router = useRouter();
  const { language } = useLanguage();
  const en = language === "en";
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError("");
    setBusy(true);

    try {
      await loginStudent({ email, password });
      const current = await getCurrentUser();
      if (!current.roles?.includes("Doctor")) {
        throw {
          status: 403,
          message: en
            ? "These credentials do not have Doctor access. Use the existing Doctor account."
            : "هذا الحساب لا يمتلك صلاحية الدكتور. يرجى استخدام حساب الدكتور.",
        };
      }

      // Confirm the protected administration API is also available.
      await getAdminOverview();
      router.replace("/admin/dashboard");
      router.refresh();
    } catch (cause) {
      const status =
        typeof cause === "object" && cause !== null && "status" in cause
          ? Number(cause.status)
          : 0;
      const message =
        typeof cause === "object" && cause !== null && "message" in cause
          ? String(cause.message)
          : "";

      setError(
        status === 401 || status === 403
          ? en
            ? "These credentials do not have Doctor access. Use the existing Doctor account."
            : "هذا الحساب لا يمتلك صلاحية الدكتور. يرجى استخدام حساب الدكتور الحالي."
          : message ||
            (en
              ? "Unable to sign in. Please try again."
              : "تعذر تسجيل الدخول. يرجى المحاولة مرة أخرى."),
      );
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className="auth-page">
      <section className="auth-card" dir={en ? "ltr" : "rtl"} aria-labelledby="admin-auth-title">
        <Link
          href="/"
          className="brand-mark"
          aria-label={en ? "Dr Abdallah - Home" : "منصة الدكتور عبدالله - الرئيسية"}
        >
          <AeBrandMark variant="default" className="auth-brand-mark" />
        </Link>
        <p className="eyebrow">{en ? "RESTRICTED ADMINISTRATION ACCESS" : "دخول الإدارة المحمي"}</p>
        <h1 id="admin-auth-title">{en ? "Doctor sign in" : "تسجيل دخول الدكتور"}</h1>
        <p className="auth-description">
          {en
            ? "Sign in with the existing Doctor account to access the platform control center."
            : "سجّل الدخول باستخدام حساب الدكتور الحالي للوصول إلى مركز التحكم بالمنصة."}
        </p>

        <form className="auth-form" onSubmit={handleSubmit}>
          <label htmlFor="admin-email">{en ? "Email address" : "البريد الإلكتروني"}</label>
          <input
            id="admin-email"
            type="email"
            autoComplete="username"
            value={email}
            onChange={(event) => setEmail(event.target.value)}
            required
          />
          <label htmlFor="admin-password">{en ? "Password" : "كلمة المرور"}</label>
          <input
            id="admin-password"
            type="password"
            autoComplete="current-password"
            value={password}
            onChange={(event) => setPassword(event.target.value)}
            required
          />
          <Link className="text-link forgot-link" href="/auth/forgot-password">
            {en ? "Forgot password?" : "نسيت كلمة المرور؟"}
          </Link>
          <button className="primary-button" type="submit" disabled={busy}>
            {busy
              ? en
                ? "Verifying access..."
                : "جارٍ التحقق من الصلاحية..."
              : en
                ? "Sign in to dashboard"
                : "الدخول إلى لوحة التحكم"}
          </button>
        </form>

        {error && <p className="form-alert error" role="alert">{error}</p>}
        <p className="terms-note">
          {en
            ? "This page does not create accounts. Only an account with Doctor permissions can continue."
            : "هذه الصفحة لا تنشئ حسابات جديدة. يُسمح بالمتابعة فقط للحساب الذي يمتلك صلاحية الدكتور."}
        </p>
      </section>
    </main>
  );
}
