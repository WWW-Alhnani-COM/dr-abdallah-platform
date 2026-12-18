"use client";

import { FormEvent, useEffect, useState } from "react";
import {
  AdminLesson, createAdminLesson, getAdminLessons, publishAdminLesson, setAdminLessonScreenPalVideo,
} from "@/lib/api";
import { VideoUploadPanel } from "@/components/admin/video-upload-panel";
import { AdminLessonResources } from "@/components/admin/admin-lesson-resources";

export function AdminCourseLessons({ courseId }: { courseId: string }) {
  const [lessons, setLessons] = useState<AdminLesson[]>([]);
  const [titleAr, setTitleAr] = useState("");
  const [titleEn, setTitleEn] = useState("");
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [screenPalIds, setScreenPalIds] = useState<Record<string, string>>({});
  const [screenPalSavingId, setScreenPalSavingId] = useState<string | null>(null);

  const load = async () => {
    const items = await getAdminLessons(courseId);
    setLessons(items);
    setScreenPalIds(Object.fromEntries(items.map((lesson) => [lesson.id, lesson.screenPalVideoId || ""])));
  };

  const saveScreenPal = async (lessonId: string) => {
    setScreenPalSavingId(lessonId); setError(""); setMessage("");
    try {
      await setAdminLessonScreenPalVideo(lessonId, screenPalIds[lessonId]?.trim() || null);
      await load();
      setMessage("تم حفظ مصدر ScreenPal للمحاضرة.");
    } catch (cause) {
      setError((cause as { message?: string }).message || "تعذر حفظ معرّف ScreenPal.");
    } finally {
      setScreenPalSavingId(null);
    }
  };
  useEffect(() => {
    let active = true;
    getAdminLessons(courseId)
      .then((items) => { if (active) { setLessons(items); setScreenPalIds(Object.fromEntries(items.map((lesson) => [lesson.id, lesson.screenPalVideoId || ""]))); } })
      .catch((cause: { message?: string }) => { if (active) setError(cause.message || "تعذر تحميل الدروس."); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [courseId]);

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setSaving(true); setError(""); setMessage("");
    try {
      await createAdminLesson(courseId, { titleAr, titleEn, sortOrder: lessons.length });
      setTitleAr(""); setTitleEn("");
      await load();
      setMessage("تم إنشاء الدرس كمسودة.");
    } catch (cause) {
      setError((cause as { message?: string }).message || "تعذر إنشاء الدرس.");
    } finally { setSaving(false); }
  };

  const publish = async (lessonId: string) => {
    setError(""); setMessage("");
    try {
      await publishAdminLesson(lessonId);
      await load();
      setMessage("تم نشر الدرس.");
    } catch (cause) {
      setError((cause as { message?: string }).message || "تعذر نشر الدرس.");
    }
  };

  return (
    <div className="doctor-course-lessons">
      <form className="doctor-lesson-create" onSubmit={submit}>
        <strong>إضافة درس</strong>
        <input required placeholder="عنوان الدرس بالعربية" value={titleAr} onChange={(event) => setTitleAr(event.target.value)} />
        <input required placeholder="Lesson title in English" dir="ltr" value={titleEn} onChange={(event) => setTitleEn(event.target.value)} />
        <button type="submit" disabled={saving}>{saving ? "جارٍ الحفظ..." : "إضافة الدرس"}</button>
      </form>
      {error ? <p className="doctor-admin-alert" role="alert">{error}</p> : null}
      {message ? <p className="doctor-admin-success" role="status">{message}</p> : null}
      {loading ? <p>جارٍ تحميل الدروس...</p> : null}
      {lessons.length === 0 && !loading ? <p>لا توجد دروس في هذا الكورس بعد.</p> : null}
      <div className="doctor-lesson-list">
        {lessons.map((lesson) => (
          <article key={lesson.id} className="doctor-lesson-item">
            <div className="doctor-lesson-title">
              <strong>{lesson.sortOrder + 1}. {lesson.titleAr}</strong>
              <span dir="ltr">{lesson.titleEn}</span>
              <small>{lesson.isPublished ? "منشور" : "مسودة"} · {lesson.videoStatus || "لا يوجد فيديو"}{lesson.videoVersion ? ` · إصدار ${lesson.videoVersion}` : ""}</small>
            </div>
            {!lesson.isPublished ? <button type="button" className="doctor-video-secondary" onClick={() => void publish(lesson.id)}>نشر الدرس</button> : null}
            <div style={{ display: "grid", gridTemplateColumns: "minmax(0, 1fr) auto", gap: 8, alignItems: "end", marginBlock: 12 }}>
              <label style={{ display: "grid", gap: 6 }}>
                <span>معرّف فيديو ScreenPal (اختياري)</span>
                <input
                  dir="ltr"
                  value={screenPalIds[lesson.id] || ""}
                  onChange={(event) => setScreenPalIds((current) => ({ ...current, [lesson.id]: event.target.value }))}
                  placeholder="cOlFVMnaHL0"
                  maxLength={32}
                  autoComplete="off"
                />
              </label>
              <button type="button" className="doctor-video-secondary" disabled={screenPalSavingId === lesson.id || !!lesson.activeVideoAssetId} onClick={() => void saveScreenPal(lesson.id)}>
                {screenPalSavingId === lesson.id ? "جارٍ الحفظ..." : "حفظ ScreenPal"}
              </button>
            </div>
            {lesson.activeVideoAssetId ? <small>هذا الدرس يستخدم HLS حالياً؛ أوقف فيديو HLS أولاً لاستخدام ScreenPal.</small> : null}
            <VideoUploadPanel lessonId={lesson.id} activeVideoAssetId={lesson.activeVideoAssetId} videoStatus={lesson.videoStatus} videoVersion={lesson.videoVersion} />
            <AdminLessonResources lessonId={lesson.id} />
          </article>
        ))}
      </div>
    </div>
  );
}
