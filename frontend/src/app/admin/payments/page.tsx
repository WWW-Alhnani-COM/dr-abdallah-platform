"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import {useLanguage} from "@/components/i18n/language-provider";
import {
  AdminPaymentMethod, PendingPayment, approvePaymentSubmission,
  configureAdminPaymentMethod, getAdminPaymentMethods,
  getPaymentEvidenceUrl, getPendingPayments, rejectPaymentSubmission,
} from "@/lib/api";

const defaults: AdminPaymentMethod[] = [
  { id: "instapay", methodCode: "instapay", displayNameAr: "InstaPay", displayNameEn: "InstaPay", accountName: null, accountIdentifier: null, instructionsAr: null, instructionsEn: null, isEnabled: false, updatedAt: "" },
  { id: "vodafone_cash", methodCode: "vodafone_cash", displayNameAr: "فودافون كاش", displayNameEn: "Vodafone Cash", accountName: null, accountIdentifier: null, instructionsAr: null, instructionsEn: null, isEnabled: false, updatedAt: "" },
];

export default function AdminPaymentsPage() {\n  const {language}=useLanguage();const en=language==="en";
  const [methods, setMethods] = useState<AdminPaymentMethod[]>(defaults);
  const [pending, setPending] = useState<PendingPayment[]>([]);
  const [notes, setNotes] = useState<Record<string, string>>({});
  const [loading, setLoading] = useState(true);
  const [busyId, setBusyId] = useState("");
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");

  const refresh = async () => {
    const [savedMethods, payments] = await Promise.all([getAdminPaymentMethods(), getPendingPayments()]);
    setMethods(defaults.map((fallback) => savedMethods.find((item) => item.methodCode === fallback.methodCode) || fallback));
    setPending(payments);
  };

  useEffect(() => {
    let active = true;
    Promise.all([getAdminPaymentMethods(), getPendingPayments()])
      .then(([savedMethods, payments]) => {
        if (!active) return;
        setMethods(defaults.map((fallback) => savedMethods.find((item) => item.methodCode === fallback.methodCode) || fallback));
        setPending(payments);
      })
      .catch((cause: { message?: string }) => { if (active) setError(cause.message || "تعذر تحميل المدفوعات."); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  const updateMethod = (methodCode: string, patch: Partial<AdminPaymentMethod>) => {
    setMethods((current) => current.map((method) => method.methodCode === methodCode ? { ...method, ...patch } : method));
  };

  const saveMethod = async (method: AdminPaymentMethod) => {
    setBusyId(method.methodCode); setError(""); setMessage("");
    try {
      await configureAdminPaymentMethod(method.methodCode, method);
      await refresh();
      setMessage(`تم حفظ إعدادات ${method.displayNameAr}.`);
    } catch (cause) { setError((cause as { message?: string }).message || "تعذر حفظ طريقة الدفع."); }
    finally { setBusyId(""); }
  };

  const review = async (payment: PendingPayment, decision: "approve" | "reject") => {
    const note = notes[payment.id] || "";
    if (decision === "reject" && !note.trim()) { setError("اكتب سبب الرفض قبل إرجاع الطلب للطالب."); return; }
    setBusyId(payment.id); setError(""); setMessage("");
    try {
      if (decision === "approve") await approvePaymentSubmission(payment.id, note);
      else await rejectPaymentSubmission(payment.id, note);
      await refresh();
      setMessage(decision === "approve" ? "تم اعتماد الدفع وتفعيل صلاحيات الوصول." : "تم رفض الإثبات وإشعار الطالب بحالة الطلب.");
    } catch (cause) { setError((cause as { message?: string }).message || "تعذرت مراجعة الدفع."); }
    finally { setBusyId(""); }
  };

  return (
    <main className="doctor-admin doctor-payments" dir={en?"ltr":"rtl"}>
      <header className="doctor-admin-header">
        <Link href="/" className="doctor-admin-brand"><img src="/ae-horizontal.svg" alt="منصة الدكتور عبدالله" /></Link>
        <div><span dir="ltr">PAYMENT CONTROL</span><h1>{en?"Payment management":"إدارة المدفوعات"}</h1><p>{en?"Configure transfer methods and review proofs before granting access.":"إعداد طرق التحويل ومراجعة الإثباتات قبل تفعيل الوصول."}</p></div>
        <Link href="/admin" className="secondary-button">{en?"Doctor dashboard":"لوحة الدكتور"}</Link>
      </header>
      <div className="doctor-admin-content">
        {loading ? <p>{en?"Loading data...":"جارٍ تحميل البيانات..."}</p> : null}
        {error ? <p className="doctor-admin-alert" role="alert">{error}</p> : null}
        {message ? <p className="doctor-admin-success" role="status">{message}</p> : null}

        <section className="doctor-admin-panel">
          <div><span dir="ltr">MANUAL PAYMENT METHODS</span><h2>{en?"Configured payment methods":"طرق التحويل المعتمدة"}</h2><p>{en?"Enter real account details before enabling a method. Only enabled methods are visible to students.":"أدخل بيانات الحساب الفعلية قبل تفعيل الطريقة. لا تظهر للطلاب إلا الطرق المفعّلة."}</p></div>
          <div className="doctor-payment-method-grid">
            {methods.map((method) => (
              <article key={method.methodCode}>
                <label className="doctor-payment-enabled"><input type="checkbox" checked={method.isEnabled} onChange={(event) => updateMethod(method.methodCode, { isEnabled: event.target.checked })} /> تفعيل الطريقة</label>
                <label>الاسم بالعربية<input value={method.displayNameAr} onChange={(event) => updateMethod(method.methodCode, { displayNameAr: event.target.value })} /></label>
                <label>Display name<input dir="ltr" value={method.displayNameEn} onChange={(event) => updateMethod(method.methodCode, { displayNameEn: event.target.value })} /></label>
                <label>اسم صاحب الحساب<input value={method.accountName || ""} onChange={(event) => updateMethod(method.methodCode, { accountName: event.target.value })} /></label>
                <label>رقم الحساب أو معرف التحويل<input dir="ltr" value={method.accountIdentifier || ""} onChange={(event) => updateMethod(method.methodCode, { accountIdentifier: event.target.value })} /></label>
                <label>تعليمات الطالب بالعربية<textarea value={method.instructionsAr || ""} onChange={(event) => updateMethod(method.methodCode, { instructionsAr: event.target.value })} /></label>
                <label>Instructions in English<textarea dir="ltr" value={method.instructionsEn || ""} onChange={(event) => updateMethod(method.methodCode, { instructionsEn: event.target.value })} /></label>
                <button type="button" disabled={busyId === method.methodCode} onClick={() => void saveMethod(method)}>{busyId === method.methodCode ? "جارٍ الحفظ..." : "حفظ الإعدادات"}</button>
              </article>
            ))}
          </div>
        </section>

        <section className="doctor-admin-panel">
          <div><span dir="ltr">PENDING REVIEWS</span><h2>طلبات الدفع قيد المراجعة</h2><p>{pending.length} طلب بانتظار قرار الدكتور.</p></div>
          <div className="doctor-pending-payment-list">
            {pending.map((payment) => (
              <article key={payment.id}>
                <div className="doctor-pending-payment-heading">
                  <div><strong>{payment.studentName || "طالب"}</strong><small>{payment.itemTitle || "طلب شراء"} · {payment.amount} {payment.currencyCode}</small></div>
                  <span>{payment.methodCode === "instapay" ? "InstaPay" : "Vodafone Cash"}</span>
                </div>
                <p>مرجع التحويل: <b dir="ltr">{payment.transferReference}</b></p>
                <iframe title={`إثبات الدفع ${payment.id}`} src={getPaymentEvidenceUrl(payment.id)} loading="lazy" />
                <label>ملاحظة المراجعة<textarea value={notes[payment.id] || ""} onChange={(event) => setNotes((current) => ({ ...current, [payment.id]: event.target.value }))} placeholder="اكتب ملاحظة اختيارية أو سبب الرفض" /></label>
                <div className="doctor-payment-review-actions">
                  <button type="button" disabled={busyId === payment.id} onClick={() => void review(payment, "approve")}>اعتماد الدفع وتفعيل الوصول</button>
                  <button type="button" className="doctor-payment-reject" disabled={busyId === payment.id || !(notes[payment.id] || "").trim()} onClick={() => void review(payment, "reject")}>{en?"Reject proof":"رفض الإثبات"}</button>
                </div>
              </article>
            ))}
            {pending.length === 0 && !loading ? <p>لا توجد طلبات دفع معلّقة حالياً.</p> : null}
          </div>
        </section>
      </div>
    </main>
  );
}
