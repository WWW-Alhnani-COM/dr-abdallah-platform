"use client";

import { FormEvent, useEffect, useState } from "react";
import Link from "next/link";
import { AdminCourseLessons } from "@/components/admin/admin-course-lessons";
import { AdminCoursePricing } from "@/components/admin/admin-course-pricing";
import {
  AdminCourse, Grade, createAdminCourse, getAdminCourses, getGrades, publishAdminCourse,
} from "@/lib/api";

export default function DoctorAdminPage() {
  const [grades, setGrades] = useState<Grade[]>([]);
  const [courses, setCourses] = useState<AdminCourse[]>([]);
  const [gradeId, setGradeId] = useState("");
  const [slug, setSlug] = useState("");
  const [titleAr, setTitleAr] = useState("");
  const [titleEn, setTitleEn] = useState("");
  const [descriptionAr, setDescriptionAr] = useState("");
  const [descriptionEn, setDescriptionEn] = useState("");
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");

  const load = async () => {
    const [gradeItems, courseItems] = await Promise.all([getGrades(), getAdminCourses()]);
    setGrades(gradeItems);
    setCourses(courseItems);
    setGradeId((current) => current || gradeItems[0]?.id || "");
  };

  useEffect(() => {
    let active = true;
    Promise.all([getGrades(), getAdminCourses()])
      .then(([gradeItems, courseItems]) => {
        if (!active) return;
        setGrades(gradeItems);
        setCourses(courseItems);
        setGradeId(gradeItems[0]?.id || "");
      })
      .catch((cause: { message?: string }) => {
        if (active) setError(cause.message || "تعذر تحميل لوحة الإدارة. تأكد من تسجيل الدخول بحساب الدكتور.");
      })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setSaving(true); setError(""); setMessage("");
    try {
      await createAdminCourse({ gradeId, slug, titleAr, titleEn, descriptionAr, descriptionEn });
      setSlug(""); setTitleAr(""); setTitleEn(""); setDescriptionAr(""); setDescriptionEn("");
      await load();
      setMessage("تم إنشاء الكورس كمسودة. انشره بعد استكمال بياناته.");
    } catch (cause) {
      setError((cause as { message?: string }).message || "تعذر إنشاء الكورس.");
    } finally { setSaving(false); }
  };

  const publish = async (courseId: string) => {
    setError(""); setMessage("");
    try {
      await publishAdminCourse(courseId);
      await load();
      setMessage("تم نشر الكورس.");
    } catch (cause) {
      setError((cause as { message?: string }).message || "تعذر نشر الكورس.");
    }
  };

  return (
    <main className="doctor-admin" dir="rtl">
      <header className="doctor-admin-header">
        <Link href="/" className="doctor-admin-brand"><img src="/ae-horizontal.svg" alt="منصة الدكتور عبدالله" /></Link>
        <div><span dir="ltr">DOCTOR CONTROL CENTER</span><h1>إدارة المحتوى التعليمي</h1><p>إنشاء الكورسات وإدارة حالة النشر.</p></div>
        <nav className="doctor-admin-header-links"><Link href="/admin/dashboard" className="secondary-button">لوحة الدكتور</Link><Link href="/admin/students" className="secondary-button">إدارة الطلاب</Link><Link href="/admin/reports" className="secondary-button">التقارير</Link><Link href="/admin/audit" className="secondary-button">سجل التدقيق</Link><Link href="/admin/payments" className="secondary-button">مراجعة المدفوعات</Link><Link href="/admin/plans" className="secondary-button">خطط الاشتراك</Link><Link href="/admin/notifications" className="secondary-button">الإشعارات</Link><Link href="/admin/support" className="secondary-button">الدعم الفني</Link><Link href="/admin/achievements" className="secondary-button">الإنجازات ولوحة الشرف</Link><Link href="/student" className="secondary-button">منطقة الطالب</Link></nav>
      </header>
      <div className="doctor-admin-content">
        {loading ? <p>جارٍ تحميل بيانات الإدارة...</p> : null}
        {error ? <p className="doctor-admin-alert" role="alert">{error}</p> : null}
        {message ? <p className="doctor-admin-success" role="status">{message}</p> : null}
        <section className="doctor-admin-panel">
          <div><span dir="ltr">NEW COURSE</span><h2>إنشاء كورس</h2><p>يُحفظ الكورس كمسودة ولا يظهر للطلاب حتى نشره.</p></div>
          <form onSubmit={submit}>
            <label>الصف الدراسي<select required value={gradeId} onChange={(event) => setGradeId(event.target.value)}><option value="">اختر الصف</option>{grades.map((grade) => <option key={grade.id} value={grade.id}>{grade.nameAr}</option>)}</select></label>
            <label>المعرّف المختصر (Slug)<input required value={slug} onChange={(event) => setSlug(event.target.value)} dir="ltr" pattern="[a-z0-9-]+" /></label>
            <label>اسم الكورس بالعربية<input required value={titleAr} onChange={(event) => setTitleAr(event.target.value)} /></label>
            <label>اسم الكورس بالإنجليزية<input required value={titleEn} onChange={(event) => setTitleEn(event.target.value)} dir="ltr" /></label>
            <label>الوصف بالعربية<textarea value={descriptionAr} onChange={(event) => setDescriptionAr(event.target.value)} /></label>
            <label>الوصف بالإنجليزية<textarea value={descriptionEn} onChange={(event) => setDescriptionEn(event.target.value)} dir="ltr" /></label>
            <button type="submit" disabled={saving || !gradeId}>{saving ? "جارٍ الحفظ..." : "حفظ كمسودة"}</button>
          </form>
        </section>
        <section className="doctor-admin-panel">
          <div><span dir="ltr">COURSE CATALOG</span><h2>الكورسات</h2><p>{courses.length} كورس في قاعدة البيانات.</p></div>
          <div className="doctor-admin-course-list">
            {courses.length === 0 ? <p>لا توجد كورسات بعد. أضف أول كورس من النموذج.</p> : courses.map((course) => (
              <article key={course.id}>
                <div><h3>{course.titleAr}</h3><p dir="ltr">{course.slug} · {course.lessonCount ?? 0} دروس</p></div>
                <span className={course.status === "published" ? "is-published" : "is-draft"}>{course.status === "published" ? "منشور" : course.status === "archived" ? "مؤرشف" : "مسودة"}</span>
                {course.status === "draft" ? <button type="button" onClick={() => publish(course.id)}>نشر</button> : null}
                <AdminCoursePricing courseId={course.id} isPurchasable={course.isPurchasable} priceAmount={course.priceAmount} currencyCode={course.currencyCode} onSaved={() => void load()} />
                <AdminCourseLessons courseId={course.id} />
              </article>
            ))}
          </div>
        </section>
      </div>
    </main>
  );
}
