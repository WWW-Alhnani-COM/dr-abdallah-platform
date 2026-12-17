"use client";

import { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import { useLanguage } from "@/components/i18n/language-provider";
import { getStudentNotifications, markAllStudentNotificationsRead, markStudentNotificationRead, StudentNotification, NotificationPage, savePushSubscription, revokePushSubscription } from "@/lib/api";

export default function StudentNotificationsPage() {
  const {language}=useLanguage(); const en=language==="en";
  const [data, setData] = useState<NotificationPage | null>(null);
  const [status, setStatus] = useState("all");
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [pushState, setPushState] = useState("unknown");
  const [pushBusy, setPushBusy] = useState(false);

  const load = useCallback(async () => {
    setLoading(true); setError("");
    try { setData(await getStudentNotifications(page, status)); }
    catch (cause) { setError((cause as { message?: string }).message || "تعذر تحميل الإشعارات."); }
    finally { setLoading(false); }
  }, [page, status]);

  useEffect(() => { void load(); }, [load]);

  useEffect(() => {
    if (typeof window === "undefined" || !("serviceWorker" in navigator) || !("PushManager" in window)) { setPushState("unsupported"); return; }
    navigator.serviceWorker.register("/sw.js").then(reg => reg.pushManager.getSubscription()).then(sub => setPushState(sub ? "enabled" : "disabled")).catch(() => setPushState("disabled"));
  }, []);

  const togglePush = async () => {
    setPushBusy(true); setError("");
    try {
      const registration = await navigator.serviceWorker.register("/sw.js");
      const existing = await registration.pushManager.getSubscription();
      if (existing) { await revokePushSubscription(existing.endpoint); await existing.unsubscribe(); setPushState("disabled"); }
      else {
        const publicKey = process.env.NEXT_PUBLIC_WEBPUSH_PUBLIC_KEY;
        if (!publicKey) throw new Error("إعداد مفتاح Web Push العام غير متوفر في الواجهة.");
        const decode = (value: string) => { const padded = value + "=".repeat((4 - value.length % 4) % 4); const raw = atob(padded.replace(/-/g, "+").replace(/_/g, "/")); return Uint8Array.from(raw, c => c.charCodeAt(0)); };
        const subscription = await registration.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: decode(publicKey) });
        await savePushSubscription(subscription.toJSON()); setPushState("enabled");
      }
    } catch (cause) { setError((cause as { message?: string }).message || "تعذر تغيير إعدادات الإشعارات الفورية."); }
    finally { setPushBusy(false); }
  };

  const markRead = async (item: StudentNotification) => {
    if (item.readAt) return;
    try { await markStudentNotificationRead(item.id); await load(); }
    catch (cause) { setError((cause as { message?: string }).message || "تعذر تحديث حالة الإشعار."); }
  };

  const markAll = async () => {
    setBusy(true); setError("");
    try { await markAllStudentNotificationsRead(); await load(); }
    catch (cause) { setError((cause as { message?: string }).message || (en ? "Could not mark all as read." : "تعذر تحديد الكل كمقروء.")); }
    finally { setBusy(false); }
  };

  return (
    <main className="doctor-admin" dir={en?"ltr":"rtl"}>
      <header className="doctor-admin-header">
        <Link href="/" className="doctor-admin-brand"><img src="/ae-horizontal.svg" alt="منصة الدكتور عبدالله" /></Link>
        <div><span dir="ltr">STUDENT NOTIFICATIONS</span><h1>{en?"Notification center":"مركز الإشعارات"}</h1><p>{en?"Follow updates about courses, payments, assessments and homework.":"تابع تحديثات الكورسات والمدفوعات والاختبارات والواجبات."}</p></div>
        <Link href="/student" className="secondary-button">{en?"Student dashboard":"لوحة الطالب"}</Link>
      </header>
      <div className="doctor-admin-content">
        <section className="doctor-admin-panel">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <div><h2>{en?"Your notifications":"إشعاراتك"}</h2><p>{en?"Unread:":"غير المقروء:"} {data?.unreadCount ?? "—"}</p><p className="text-sm text-slate-500">{en?"Push notifications:":"الإشعارات الفورية:"} {pushState === "enabled" ? (en?"Enabled":"مفعّلة") : pushState === "unsupported" ? (en?"Not supported in this browser":"غير مدعومة في هذا المتصفح") : (en?"Disabled":"غير مفعّلة")}</p><button type="button" disabled={pushBusy || pushState === "unsupported"} onClick={() => void togglePush()}>{pushBusy ? (en?"Updating...":"جارٍ التحديث...") : pushState === "enabled" ? (en?"Disable push notifications":"إلغاء الإشعارات الفورية") : (en?"Enable push notifications":"تفعيل الإشعارات الفورية")}</button></div>
            <div className="flex gap-2">
              <select aria-label={en?"Filter notifications":"تصفية الإشعارات"} value={status} onChange={e => { setStatus(e.target.value); setPage(1); }}>
                <option value="all">{en?"All":"الكل"}</option><option value="unread">{en?"Unread":"غير المقروء"}</option><option value="read">{en?"Read":"المقروء"}</option>
              </select>
              <button type="button" disabled={busy || !data?.unreadCount} onClick={() => void markAll()}>تحديد الكل كمقروء</button>
            </div>
          </div>
          {error ? <p className="doctor-admin-alert" role="alert">{error}</p> : null}
          {loading ? <p>{en?"Loading notifications...":"جارٍ تحميل الإشعارات..."}</p> : null}
          {!loading && data?.items.length === 0 ? <p>{en?"There are no notifications in this section.":"لا توجد إشعارات في هذا القسم."}</p> : null}
          <div className="space-y-3">
            {data?.items.map(item => (
              <article key={item.id} className="rounded-xl border border-slate-200 p-4">
                <div className="flex items-start justify-between gap-3">
                  <div><h3 className="font-semibold">{en?item.titleEn:item.titleAr}</h3><p className="mt-1">{en?item.bodyEn:item.bodyAr}</p><time className="mt-2 block text-sm text-slate-500">{new Date(item.createdAt).toLocaleString("ar")}</time></div>
                  {!item.readAt ? <span className="rounded-full bg-cyan-100 px-2 py-1 text-xs text-cyan-900">جديد</span> : <span className="text-xs text-slate-500">مقروء</span>}
                </div>
                <div className="mt-3 flex flex-wrap gap-3">
                  {!item.readAt ? <button type="button" onClick={() => void markRead(item)}>تحديد كمقروء</button> : null}
                  {item.targetUrl ? <Link href={item.targetUrl} onClick={() => void markRead(item)}>فتح التفاصيل ←</Link> : null}
                </div>
              </article>
            ))}
          </div>
          <div className="mt-5 flex items-center justify-between">
            <button type="button" disabled={page <= 1 || loading} onClick={() => setPage(x => x - 1)}>السابق</button>
            <span>صفحة {data?.page ?? page} من {data?.totalPages ?? 1}</span>
            <button type="button" disabled={!data || page >= data.totalPages || loading} onClick={() => setPage(x => x + 1)}>التالي</button>
          </div>
        </section>
      </div>
    </main>
  );
}
