"use client";

import { FormEvent, useEffect, useState } from "react";
import Link from "next/link";
import {useLanguage} from "@/components/i18n/language-provider";
import { getAdminNotificationTargets, sendAdminNotificationBroadcast } from "@/lib/api";

export default function AdminNotificationsPage() {\n  const {language}=useLanguage();const en=language==="en";
  const [targets, setTargets] = useState<{ totalStudents: number; grades: Array<{ id: string; nameAr: string; studentCount: number }> } | null>(null);
  const [titleAr, setTitleAr] = useState(""); const [titleEn, setTitleEn] = useState("");
  const [bodyAr, setBodyAr] = useState(""); const [bodyEn, setBodyEn] = useState("");
  const [gradeId, setGradeId] = useState(""); const [targetUrl, setTargetUrl] = useState("");
  const [busy, setBusy] = useState(false); const [error, setError] = useState(""); const [message, setMessage] = useState("");

  useEffect(() => { getAdminNotificationTargets().then(setTargets).catch(e => setError(e.message || "تعذر تحميل شرائح الطلاب.")); }, []);

  const submit = async (event: FormEvent) => {
    event.preventDefault(); setBusy(true); setError(""); setMessage("");
    try {
      const result = await sendAdminNotificationBroadcast({ titleAr, titleEn, bodyAr, bodyEn, gradeId: gradeId || null, targetUrl: targetUrl || null });
      setMessage(`تم إنشاء الإشعار وإضافته إلى ${result.recipientCount} حساب طالب. يجري إرسال Web Push في الخلفية للحسابات المشتركة.`);
      setTitleAr(""); setTitleEn(""); setBodyAr(""); setBodyEn(""); setTargetUrl("");
    } catch (cause) { setError((cause as { message?: string }).message || "تعذر {en?"Send broadcast":"إرسال الإشعار الجماعي"}."); }
    finally { setBusy(false); }
  };

  return (
    <main className="doctor-admin" dir={en?"ltr":"rtl"}>
      <header className="doctor-admin-header">
        <Link href="/" className="doctor-admin-brand"><img src="/ae-horizontal.svg" alt="منصة الدكتور عبدالله" /></Link>
        <div><span dir="ltr">NOTIFICATION CONTROL</span><h1>{en?"Notification management":"إدارة الإشعارات"}</h1><p>{en?"Send an announcement to all students or a selected grade.":"إرسال إعلان إلى {en?"All students":"جميع الطلاب"} أو إلى صف دراسي محدد."}</p></div>
        <Link href="/admin" className="secondary-button">{en?"Doctor dashboard":"لوحة الدكتور"}</Link>
      </header>
      <div className="doctor-admin-content">
        <section className="doctor-admin-panel">
          <h2>{en?"Audience":"الجمهور المستهدف"}</h2>
          <p>{en?"Total students:":"إجمالي الطلاب:"} {targets?.totalStudents ?? "{en?"Loading...":"جارٍ التحميل..."}"}</p>
          <form onSubmit={submit} className="grid gap-4">
            <label>{en?"Target audience":"الفئة المستهدفة"}
              <select value={gradeId} onChange={e => setGradeId(e.target.value)}>
                <option value="">جميع الطلاب</option>
                {targets?.grades.map(g => <option key={g.id} value={g.id}>{g.nameAr} ({g.studentCount})</option>)}
              </select>
            </label>
            <div className="grid gap-3 md:grid-cols-2">
              <label>{en?"Arabic title":"العنوان بالعربية"}<input required maxLength={180} value={titleAr} onChange={e => setTitleAr(e.target.value)} /></label>
              <label>Title in English<input required maxLength={180} dir="ltr" value={titleEn} onChange={e => setTitleEn(e.target.value)} /></label>
              <label>{en?"Arabic notification body":"نص الإشعار بالعربية"}<textarea required maxLength={2000} rows={4} value={bodyAr} onChange={e => setBodyAr(e.target.value)} /></label>
              <label>Notification body<textarea required maxLength={2000} rows={4} dir="ltr" value={bodyEn} onChange={e => setBodyEn(e.target.value)} /></label>
            </div>
            <label>{en?"Optional internal link":"رابط داخلي اختياري"}<input dir="ltr" placeholder="/student/courses" value={targetUrl} onChange={e => setTargetUrl(e.target.value)} /></label>
            <p className="text-sm text-slate-500">{en?"Only internal platform links are allowed. The notification remains in the student center even if Web Push is disabled.":"يسمح بروابط المنصة الداخلية فقط. يُحفظ الإشعار في مركز الطالب حتى إذا لم يكن Web Push مفعّلاً."}</p>
            {error ? <p className="doctor-admin-alert" role="alert">{error}</p> : null}
            {message ? <p className="doctor-admin-success" role="status">{message}</p> : null}
            <button type="submit" disabled={busy || !targets}>{busy ? "{en?"Sending...":"جارٍ الإرسال..."}" : "إرسال الإشعار الجماعي"}</button>
          </form>
        </section>
      </div>
    </main>
  );
}
