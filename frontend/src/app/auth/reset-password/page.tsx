"use client";

import Link from "next/link";\nimport { AeBrandMark } from "@/components/brand/ae-brand-mark";
import { FormEvent, useEffect, useState } from "react";
import { resetStudentPassword } from "@/lib/api";

export default function ResetPasswordPage() {
  const [userId, setUserId] = useState("");
  const [token, setToken] = useState("");
  const [password, setPassword] = useState("");
  const [confirmation, setConfirmation] = useState("");
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    const params = new URLSearchParams(window.location.search);
    setUserId(params.get("userId") ?? "");
    setToken(params.get("token") ?? "");
  }, []);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage("");
    setError("");
    if (!userId || !token) {
      setError("رابط إعادة التعيين غير مكتمل أو منتهي الصلاحية.");
      return;
    }
    if (password !== confirmation) {
      setError("كلمتا المرور غير متطابقتين.");
      return;
    }

    setBusy(true);
    try {
      const result = await resetStudentPassword(userId, token, password);
      setMessage(result.message);
      setPassword("");
      setConfirmation("");
    } catch (cause) {
      setError(
        typeof cause === "object" && cause !== null && "message" in cause
          ? String(cause.message)
          : "تعذر تغيير كلمة المرور حالياً.",
      );
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className="auth-page">
      <section className="auth-card" aria-labelledby="reset-title">
        <Link href="/" className="brand-mark" aria-label="Dr Abdallah - الرئيسية"><AeBrandMark variant="default" className="auth-brand-mark" /></Link>
        <p className="eyebrow">استعادة الوصول</p>
        <h1 id="reset-title">إنشاء كلمة مرور جديدة</h1>
        <form className="auth-form" onSubmit={handleSubmit}>
          <label htmlFor="new-password">كلمة المرور الجديدة</label>
          <input id="new-password" type="password" autoComplete="new-password" minLength={10} required value={password} onChange={(event) => setPassword(event.target.value)} />
          <label htmlFor="confirm-password">تأكيد كلمة المرور</label>
          <input id="confirm-password" type="password" autoComplete="new-password" minLength={10} required value={confirmation} onChange={(event) => setConfirmation(event.target.value)} />
          <p className="field-hint">10 أحرف على الأقل، مع حرف كبير وحرف صغير ورقم.</p>
          <button className="primary-button" type="submit" disabled={busy || !userId || !token}>{busy ? "جارٍ الحفظ..." : "تغيير كلمة المرور"}</button>
        </form>
        {error && <p className="form-alert error" role="alert">{error}</p>}
        {message && <p className="form-alert success" role="status">{message}</p>}
        <p className="auth-switch"><Link href="/auth/login" className="text-link">العودة إلى تسجيل الدخول</Link></p>
      </section>
    </main>
  );
}
