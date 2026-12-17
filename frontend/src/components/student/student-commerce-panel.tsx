"use client";

import { FormEvent, useEffect, useState } from "react";
import {
  PaymentMethod, PlanCourseSnapshot, PurchaseOrderSummary, PurchasableCourse, StudentPlan, StudentSubscription,
  createCoursePurchaseOrder, createPaymentSubmission, createPlanPurchaseOrder,
  getStudentPaymentMethods, getStudentPlans, getStudentPurchaseOrders,
  getStudentPurchasableCourses, getStudentSubscriptions, uploadPaymentEvidence,
} from "@/lib/api";

type CheckoutOrder = {
  id: string; amount: number; currencyCode: string; itemTitle: string;
  planDurationMonths?: number; planCourses?: PlanCourseSnapshot[];
};

function readPlanCourseSnapshot(value: string | null): PlanCourseSnapshot[] {
  if (!value) return [];
  try {
    const parsed: unknown = JSON.parse(value);
    if (!Array.isArray(parsed)) return [];
    return parsed.filter((item): item is PlanCourseSnapshot =>
      typeof item === "object" && item !== null &&
      "id" in item && typeof item.id === "string" &&
      "titleAr" in item && typeof item.titleAr === "string" &&
      "titleEn" in item && typeof item.titleEn === "string");
  } catch {
    return [];
  }
}

const orderStatus: Record<string, string> = {
  pending_payment: "بانتظار الدفع",
  awaiting_evidence: "بانتظار إثبات التحويل",
  pending_review: "قيد مراجعة الدكتور",
  approved: "تم الاعتماد",
  rejected: "مرفوض — يمكنك إعادة إرسال إثبات",
  cancelled: "ملغي",
};

export function StudentCommercePanel() {
  const [courses, setCourses] = useState<PurchasableCourse[]>([]);
  const [plans, setPlans] = useState<StudentPlan[]>([]);
  const [methods, setMethods] = useState<PaymentMethod[]>([]);
  const [orders, setOrders] = useState<PurchaseOrderSummary[]>([]);
  const [subscriptions, setSubscriptions] = useState<StudentSubscription[]>([]);
  const [checkout, setCheckout] = useState<CheckoutOrder | null>(null);
  const [methodCode, setMethodCode] = useState("");
  const [transferReference, setTransferReference] = useState("");
  const [evidence, setEvidence] = useState<File | null>(null);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");

  const refresh = async () => {
    const [courseItems, planItems, methodItems, orderItems, subscriptionItems] = await Promise.all([
      getStudentPurchasableCourses(), getStudentPlans(), getStudentPaymentMethods(),
      getStudentPurchaseOrders(), getStudentSubscriptions(),
    ]);
    setCourses(courseItems); setPlans(planItems); setMethods(methodItems);
    setOrders(orderItems); setSubscriptions(subscriptionItems);
  };

  useEffect(() => {
    let active = true;
    Promise.all([
      getStudentPurchasableCourses(), getStudentPlans(), getStudentPaymentMethods(),
      getStudentPurchaseOrders(), getStudentSubscriptions(),
    ]).then(([courseItems, planItems, methodItems, orderItems, subscriptionItems]) => {
      if (!active) return;
      setCourses(courseItems); setPlans(planItems); setMethods(methodItems);
      setOrders(orderItems); setSubscriptions(subscriptionItems);
    }).catch((cause: { message?: string }) => {
      if (active) setError(cause.message || "تعذر تحميل المشتريات والاشتراكات.");
    }).finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  const startCourseOrder = async (course: PurchasableCourse) => {
    setBusy(true); setError(""); setMessage("");
    try {
      const order = await createCoursePurchaseOrder(course.id);
      setCheckout({ id: order.id, amount: order.amount, currencyCode: order.currencyCode, itemTitle: course.titleAr });
      await refresh();
    } catch (cause) { setError((cause as { message?: string }).message || "تعذر إنشاء طلب الشراء."); }
    finally { setBusy(false); }
  };

  const startPlanOrder = async (plan: StudentPlan) => {
    setBusy(true); setError(""); setMessage("");
    try {
      const order = await createPlanPurchaseOrder(plan.id);
      setCheckout({
        id: order.id, amount: order.amount, currencyCode: order.currencyCode,
        itemTitle: order.planNameArSnapshot,
        planDurationMonths: order.planDurationMonthsSnapshot,
        planCourses: readPlanCourseSnapshot(order.planCoursesSnapshot),
      });
      await refresh();
    } catch (cause) { setError((cause as { message?: string }).message || "تعذر إنشاء طلب الاشتراك."); }
    finally { setBusy(false); }
  };

  const submitEvidence = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!checkout || !methodCode || !transferReference.trim() || !evidence) {
      setError("أكمل طريقة الدفع ومرجع التحويل وارفق صورة أو PDF للإثبات.");
      return;
    }
    setBusy(true); setError(""); setMessage("");
    try {
      const submission = await createPaymentSubmission(checkout.id, methodCode, transferReference.trim());
      await uploadPaymentEvidence(submission.id, evidence);
      setCheckout(null); setMethodCode(""); setTransferReference(""); setEvidence(null);
      await refresh();
      setMessage("تم إرسال إثبات التحويل. ستظهر نتيجة المراجعة في سجل الطلبات.");
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "تعذر إرسال إثبات الدفع.");
    } finally { setBusy(false); }
  };

  const selectedMethod = methods.find((method) => method.methodCode === methodCode);

  if (loading) return <p>جارٍ تحميل خيارات الشراء...</p>;

  return (
    <div className="student-commerce">
      {error ? <p className="student-area-alert" role="alert">{error}</p> : null}
      {message ? <p className="student-commerce-success" role="status">{message}</p> : null}

      <section>
        <div className="student-commerce-heading"><div><span dir="ltr">COURSE PURCHASES</span><h2>شراء كورس منفرد</h2></div></div>
        <div className="student-commerce-grid">
          {courses.map((course) => (
            <article key={course.id}>
              <div><strong>{course.titleAr}</strong><small dir="ltr">{course.titleEn}</small><p>{course.descriptionAr || course.descriptionEn}</p></div>
              <b>{course.priceAmount} {course.currencyCode}</b>
              <button type="button" disabled={busy} onClick={() => void startCourseOrder(course)}>شراء الكورس</button>
            </article>
          ))}
          {courses.length === 0 ? <p className="student-commerce-empty">لا توجد كورسات مفعّلة للبيع حالياً.</p> : null}
        </div>
      </section>

      <section>
        <div className="student-commerce-heading"><div><span dir="ltr">SUBSCRIPTION PLANS</span><h2>الاشتراكات الشهرية والسنوية</h2></div></div>
        <div className="student-commerce-grid">
          {plans.map((plan) => (
            <article key={plan.id}>
              <div><strong>{plan.nameAr}</strong><small dir="ltr">{plan.nameEn}</small><p>{plan.courses.map((course) => course.titleAr).join("، ")}</p></div>
              <b>{plan.priceAmount} {plan.currencyCode}</b>
              <small>{plan.durationMonths === 1 ? "اشتراك شهري" : plan.durationMonths === 12 ? "اشتراك سنوي" : `${plan.durationMonths} شهر`}</small>
              <button type="button" disabled={busy} onClick={() => void startPlanOrder(plan)}>الاشتراك الآن</button>
            </article>
          ))}
          {plans.length === 0 ? <p className="student-commerce-empty">لا توجد خطط اشتراك مفعّلة حالياً.</p> : null}
        </div>
      </section>

      {checkout ? (
        <section className="student-checkout">
          <div>
            <span dir="ltr">PAYMENT CHECKOUT</span><h2>إكمال الدفع: {checkout.itemTitle}</h2>
            <strong>{checkout.amount} {checkout.currencyCode}</strong>
            {checkout.planDurationMonths ? <p>مدة الاشتراك: {checkout.planDurationMonths} شهر</p> : null}
            {checkout.planCourses?.length ? <p>الكورسات المشمولة: {checkout.planCourses.map((course) => course.titleAr).join("، ")}</p> : null}
          </div>
          {methods.length === 0 ? <p>لم يفعّل الدكتور طرق الدفع بعد.</p> : (
            <form onSubmit={submitEvidence}>
              <label>طريقة الدفع<select required value={methodCode} onChange={(event) => setMethodCode(event.target.value)}>
                <option value="">اختر طريقة الدفع</option>
                {methods.map((method) => <option key={method.methodCode} value={method.methodCode}>{method.displayNameAr}</option>)}
              </select></label>
              {selectedMethod ? <div className="student-payment-instructions">
                <strong>{selectedMethod.displayNameAr}</strong>
                {selectedMethod.accountName ? <p>اسم الحساب: {selectedMethod.accountName}</p> : null}
                <p>بيانات التحويل: <b dir="ltr">{selectedMethod.accountIdentifier}</b></p>
                {selectedMethod.instructionsAr ? <p>{selectedMethod.instructionsAr}</p> : null}
              </div> : null}
              <label>رقم أو مرجع التحويل<input required value={transferReference} onChange={(event) => setTransferReference(event.target.value)} placeholder="أدخل مرجع العملية" /></label>
              <label>إثبات التحويل (PDF / JPG / PNG)<input required type="file" accept="application/pdf,image/jpeg,image/png" onChange={(event) => setEvidence(event.target.files?.[0] ?? null)} /></label>
              <div className="student-checkout-actions"><button type="submit" disabled={busy}>{busy ? "جارٍ الإرسال..." : "إرسال إثبات الدفع للمراجعة"}</button><button type="button" className="student-checkout-cancel" disabled={busy} onClick={() => setCheckout(null)}>إلغاء</button></div>
            </form>
          )}
        </section>
      ) : null}

      <section>
        <div className="student-commerce-heading"><div><span dir="ltr">PAYMENT HISTORY</span><h2>طلبات الشراء والدفع</h2></div></div>
        <div className="student-order-list">
          {orders.map((order) => (
            <article key={order.id}>
              <div><strong>{order.itemTitle || "طلب شراء"}</strong><small>{new Date(order.createdAt).toLocaleDateString("ar")}</small></div>
              <b>{order.amount} {order.currencyCode}</b>
              <span>{orderStatus[order.status] || order.status}</span>
              {order.itemType === "plan" ? (
                <small>
                  {order.planDurationMonthsSnapshot ? `المدة: ${order.planDurationMonthsSnapshot} شهر · ` : ""}
                  الكورسات: {readPlanCourseSnapshot(order.planCoursesSnapshot).map((course) => course.titleAr).join("، ") || "تفاصيل محفوظة غير متاحة"}
                </small>
              ) : null}
              {order.status === "rejected" ? <button type="button" disabled={busy} onClick={() => setCheckout({
                id: order.id, amount: order.amount, currencyCode: order.currencyCode,
                itemTitle: order.itemTitle || "طلب شراء",
                planDurationMonths: order.planDurationMonthsSnapshot ?? undefined,
                planCourses: readPlanCourseSnapshot(order.planCoursesSnapshot),
              })}>إعادة إرسال الإثبات</button> : null}
              {order.latestSubmission?.doctorNote ? <small>ملاحظة الدكتور: {order.latestSubmission.doctorNote}</small> : null}
            </article>
          ))}
          {orders.length === 0 ? <p className="student-commerce-empty">لا توجد طلبات شراء بعد.</p> : null}
        </div>
      </section>

      <section>
        <div className="student-commerce-heading"><div><span dir="ltr">MY SUBSCRIPTIONS</span><h2>اشتراكاتي</h2></div></div>
        <div className="student-order-list">
          {subscriptions.map((subscription) => (
            <article key={subscription.id}>
              <div><strong>{subscription.planNameAr}</strong><small>{subscription.planNameEn}</small></div>
              <span>{subscription.status === "expired" ? "منتهي" : "فعال"}</span>
              <small>من {new Date(subscription.startsAt).toLocaleDateString("ar")} إلى {new Date(subscription.endsAt).toLocaleDateString("ar")}</small>
            </article>
          ))}
          {subscriptions.length === 0 ? <p className="student-commerce-empty">لا توجد اشتراكات مسجلة.</p> : null}
        </div>
      </section>
    </div>
  );
}
