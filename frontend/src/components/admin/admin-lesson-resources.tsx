"use client";

import { FormEvent, useEffect, useState } from "react";
import {
  AdminLearningResource, archiveAdminLessonResource, createAdminLessonResource,
  getAdminLessonResources, publishAdminLessonResource, uploadLearningResourcePdf,
} from "@/lib/api";

export function AdminLessonResources({ lessonId }: { lessonId: string }) {
  const [resources, setResources] = useState<AdminLearningResource[]>([]);
  const [titleAr, setTitleAr] = useState("");
  const [titleEn, setTitleEn] = useState("");
  const [file, setFile] = useState<File | null>(null);
  const [pendingResourceId, setPendingResourceId] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");

  const load = async () => setResources(await getAdminLessonResources(lessonId));
  useEffect(() => {
    let active = true;
    getAdminLessonResources(lessonId)
      .then((items) => { if (active) setResources(items); })
      .catch((cause: { message?: string }) => { if (active) setError(cause.message || "تعذر تحميل الموارد."); });
    return () => { active = false; };
  }, [lessonId]);

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!file) { setError("اختر ملف PDF أولاً."); return; }
    setBusy(true); setError(""); setMessage("");
    try {
      let resourceId = pendingResourceId;
      if (!resourceId) {
        const created = await createAdminLessonResource(lessonId, {
          titleAr, titleEn, sortOrder: resources.length,
        });
        resourceId = created.id;
        setPendingResourceId(resourceId);
      }
      await uploadLearningResourcePdf(resourceId, file);
      await publishAdminLessonResource(resourceId);
      setPendingResourceId(""); setTitleAr(""); setTitleEn(""); setFile(null);
      await load();
      setMessage("تم رفع المورد ونشره للطلاب المشتركين في الكورس.");
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "تعذر رفع المورد.");
    } finally { setBusy(false); }
  };

  const archive = async (resourceId: string) => {
    setBusy(true); setError(""); setMessage("");
    try {
      await archiveAdminLessonResource(resourceId);
      await load();
      setMessage("تم إخفاء المورد عن الطلاب مع الاحتفاظ بالملف.");
    } catch (cause) {
      setError((cause as { message?: string }).message || "تعذر أرشفة المورد.");
    } finally { setBusy(false); }
  };

  return (
    <section className="doctor-resource-manager">
      <div className="doctor-resource-heading"><strong>ملفات PDF والموارد</strong><span>{resources.length} موارد</span></div>
      <form onSubmit={submit}>
        <input required placeholder="اسم المورد بالعربية" value={titleAr} onChange={(event) => setTitleAr(event.target.value)} />
        <input required placeholder="Resource title in English" dir="ltr" value={titleEn} onChange={(event) => setTitleEn(event.target.value)} />
        <input required type="file" accept="application/pdf,.pdf" onChange={(event) => setFile(event.target.files?.[0] ?? null)} />
        <button type="submit" disabled={busy}>{busy ? "جارٍ الرفع..." : pendingResourceId ? "استكمال رفع PDF" : "رفع ونشر المورد"}</button>
      </form>
      {error ? <p className="doctor-admin-alert" role="alert">{error}</p> : null}
      {message ? <p className="doctor-admin-success" role="status">{message}</p> : null}
      <div className="doctor-resource-list">
        {resources.map((resource) => (
          <article key={resource.id}>
            <div><strong>{resource.titleAr}</strong><small dir="ltr">{resource.titleEn}</small></div>
            <span>{resource.isPublished ? "منشور" : "مسودة/مؤرشف"}{resource.version ? ` · v${resource.version}` : ""}</span>
            {resource.isPublished ? <button type="button" disabled={busy} onClick={() => void archive(resource.id)}>أرشفة</button> : null}
          </article>
        ))}
        {resources.length === 0 ? <p>لا توجد موارد مضافة لهذا الدرس.</p> : null}
      </div>
      <small>تُخزن الملفات بشكل خاص، ولا يستطيع الطالب فتحها إلا عند امتلاكه صلاحية وصول سارية للكورس.</small>
    </section>
  );
}
