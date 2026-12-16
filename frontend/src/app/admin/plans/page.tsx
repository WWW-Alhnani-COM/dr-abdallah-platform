"use client";

import { FormEvent, useEffect, useState } from "react";
import Link from "next/link";
import {
  AdminCourse, AdminPlan, createAdminPlan, getAdminCourses, getAdminPlans,
  setAdminPlanCourses, setAdminPlanPricing,
} from "@/lib/api";

export default function AdminPlansPage() {
  const [courses, setCourses] = useState<AdminCourse[]>([]);
  const [plans, setPlans] = useState<AdminPlan[]>([]);
  const [planCode, setPlanCode] = useState("");
  const [nameAr, setNameAr] = useState("");
  const [nameEn, setNameEn] = useState("");
  const [durationMonths, setDurationMonths] = useState("1");
  const [amount, setAmount] = useState("");
  const [currency, setCurrency] = useState("");
  const [courseIds, setCourseIds] = useState<string[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");

  const load = async () => {
    const [courseItems, planItems] = await Promise.all([getAdminCourses(), getAdminPlans()]);
    setCourses(courseItems); setPlans(planItems);
  };
  useEffect(() => {
    let active = true;
    Promise.all([getAdminCourses(), getAdminPlans()])
      .then(([courseItems, planItems]) => { if (active) { setCourses(courseItems); setPlans(planItems); } })
      .catch((cause: { message?: string }) => { if (active) setError(cause.message || "تعذر تحميل الخطط."); });
    return () => { active = false; };
  }, []);

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setBusy(true); setError(""); setMessage("");
    try {
      await createAdminPlan({
        planCode, nameAr, nameEn, durationMonths: Number(durationMonths),
        priceAmount: Number(amount), currencyCode: currency.toUpperCase(), courseIds,
      });
      setPlanCode(""); setNameAr(""); setNameEn(""); setAmount(""); setCurrency(""); setCourseIds([]);
      await load();
      setMessage("تم إنشاء خطة الاشتراك.");
    } catch (cause) { setError((cause as { message?: string }).message || "تعذر إنشاء الخطة."); }
    finally { setBusy(false); }
  };

  const toggleActive = async (plan: AdminPlan) => {
    setBusy(true); setError(""); setMessage("");
    try {
      await setAdminPlanPricing(plan.id, {
        isActive: !plan.isActive,
        priceAmount: plan.isActive ? null : plan.priceAmount,
        currencyCode: plan.isActive ? null : plan.currencyCode,
      });
      await load();
      setMessage(plan.isActive ? "تم إيقاف الخطة عن البيع." : "تم تفعيل الخطة.");
    } catch (cause) { setError((cause as { message?: string }).message || "تعذر تحديث الخطة."); }
    finally { setBusy(false); }
  };

  const updateCourses = async (plan: AdminPlan) => {
    setBusy(true); setError(""); setMessage("");
    try {
      await setAdminPlanCourses(plan.id, plan.courseIds);
      await load();
      setMessage("تم تحديث كورسات الخطة.");
    } catch (cause) { setError((cause as { message?: string }).message || "تعذر تحديث كورسات الخطة."); }
    finally { setBusy(false); }
  };

  return (
    <main className="doctor-admin" dir="rtl">
      <header className="doctor-admin-header">
        <Link href="/" className="doctor-admin-brand"><img src="/ae-horizontal.svg" alt="منصة الدكتور عبدالله" /></Link>
        <div><span dir="ltr">SUBSCRIPTION PLANS</span><h1>خطط الاشتراك</h1><p>إعداد الخطط الشهرية والسنوية وأسعارها والكورسات المشمولة.</p></div>
        <Link href="/admin" className="secondary-button">لوحة الدكتور</Link>
      </header>
      <div className="doctor-admin-content">
        {error ? <p className="doctor-admin-alert" role="alert">{error}</p> : null}
        {message ? <p className="doctor-admin-success" role="status">{message}</p> : null}
        <section className="doctor-admin-panel">
          <div><span dir="ltr">NEW SUBSCRIPTION PLAN</span><h2>إنشاء خطة</h2><p>لا توجد أسعار أو عملات افتراضية؛ أدخل بيانات الخطة الفعلية.</p></div>
          <form onSubmit={submit} className="doctor-plan-form">
            <label>رمز الخطة<input required value={planCode} onChange={(event) => setPlanCode(event.target.value)} dir="ltr" /></label>
            <label>اسم الخطة بالعربية<input required value={nameAr} onChange={(event) => setNameAr(event.target.value)} /></label>
            <label>Plan name<input required value={nameEn} onChange={(event) => setNameEn(event.target.value)} dir="ltr" /></label>
            <label>المدة<select value={durationMonths} onChange={(event) => setDurationMonths(event.target.value)}><option value="1">شهر واحد</option><option value="12">12 شهراً</option></select></label>
            <label>السعر<input required type="number" min="0.01" step="0.01" value={amount} onChange={(event) => setAmount(event.target.value)} /></label>
            <label>رمز العملة (3 أحرف)<input required minLength={3} maxLength={3} dir="ltr" value={currency} onChange={(event) => setCurrency(event.target.value.toUpperCase())} /></label>
            <label className="doctor-plan-course-picker">الكورسات المشمولة<select multiple required value={courseIds} onChange={(event) => setCourseIds(Array.from(event.target.selectedOptions, (option) => option.value))}>{courses.filter((course) => course.status === "published").map((course) => <option key={course.id} value={course.id}>{course.titleAr}</option>)}</select></label>
            <button type="submit" disabled={busy || courseIds.length === 0}>{busy ? "جارٍ الحفظ..." : "إنشاء الخطة"}</button>
          </form>
        </section>
        <section className="doctor-admin-panel">
          <div><span dir="ltr">CURRENT PLANS</span><h2>الخطط الحالية</h2></div>
          <div className="doctor-plan-list">
            {plans.map((plan) => (
              <article key={plan.id}>
                <div><strong>{plan.nameAr}</strong><small dir="ltr">{plan.planCode} · {plan.nameEn}</small></div>
                <b>{plan.priceAmount ?? "—"} {plan.currencyCode || ""}</b>
                <span>{plan.durationMonths === 1 ? "شهري" : "سنوي"} · {plan.isActive ? "مفعّل" : "متوقف"}</span>
                <small>{plan.courseIds.map((id) => courses.find((course) => course.id === id)?.titleAr || id).join("، ")}</small>
                <button type="button" disabled={busy} onClick={() => void toggleActive(plan)}>{plan.isActive ? "إيقاف البيع" : "إعادة التفعيل"}</button>
              </article>
            ))}
            {plans.length === 0 ? <p>لا توجد خطط اشتراك.</p> : null}
          </div>
        </section>
      </div>
    </main>
  );
}
