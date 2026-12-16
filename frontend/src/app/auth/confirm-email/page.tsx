"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { confirmStudentEmail } from "@/lib/api";
import {useLanguage} from "@/components/i18n/language-provider";

export default function ConfirmEmailPage() {\n  const {language}=useLanguage();const en=language==="en";
  const [status, setStatus] = useState<"loading" | "success" | "error">("loading");
  const [message, setMessage] = useState(en?"Checking verification link...":"جارٍ التحقق من رابط التفعيل...");

  useEffect(() => {
    const params = new URLSearchParams(window.location.search);
    const userId = params.get("userId");
    const token = params.get("token");
    if (!userId || !token) {
      setStatus("error");
      setMessage(en?"The verification link is incomplete.":"رابط التفعيل غير مكتمل.");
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
            : (en?"Unable to verify the email. Request a new link.":"تعذر تفعيل البريد الإلكتروني. اطلب رابطاً جديداً."),
        );
      });
  }, []);

  return (
    <main className="auth-page" dir={en?"ltr":"rtl"}>
      <section className="auth-card" dir={en?"ltr":"rtl"} aria-labelledby="confirm-title">
        <Link href="/" className="brand-mark"><span className="brand-symbol">DA</span><span>Dr Abdallah</span></Link>
        <p className="eyebrow">{en?"ACCOUNT ACTIVATION":"تفعيل الحساب"}</p>
        <h1 id="confirm-title">{en?"Confirm email address":"تأكيد البريد الإلكتروني"}</h1>
        <p className={`form-alert ${status === "error" ? "error" : "success"}`} role="status">{message}</p>
        {status === "success" && <Link className="primary-button link-button" href="/auth/login">{en?"Go to sign in":"الانتقال لتسجيل الدخول"}</Link>}
        {status === "error" && <Link className="text-link" href="/auth/register">{en?"Back to registration":"العودة لإنشاء حساب"}</Link>}
      </section>
    </main>
  );
}
