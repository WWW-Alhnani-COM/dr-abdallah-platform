"use client";

import { FormEvent, useEffect, useState } from "react";
import Link from "next/link";
import { AdminCourseLessons } from "@/components/admin/admin-course-lessons";
import { AdminCoursePricing } from "@/components/admin/admin-course-pricing";
import {
  AdminCourse, Grade, createAdminCourse, getAdminCourses, getGrades, publishAdminCourse,
} from "@/lib/api";
import { useLanguage } from "@/components/i18n/language-provider";

export default function DoctorAdminPage() {
  const { language } = useLanguage();
  const en = language === "en";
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
    <main className="doctor-admin" dir={en ? "ltr" : "rtl"}>
      <header className="doctor-admin-header">
        <Link href="/" className="doctor-admin-brand"><img src="/ae-horizontal.svg" alt="منصة الدكتور عبدالله" /></Link>
        <div><span dir="ltr">DOCTOR CONTROL CENTER</span><h1>{en ? "Learning content management" : "إدارة المحتوى التعليمي"}</h1><p>{en ? "Create courses and manage publication status." : "إنشاء الكورسات وإدارة حالة النشر."}</p></div>
        <nav className="doctor-admin-header-links"><Link href="/admin/dashboard" className="secondary-button">{en ? "Dashboard" : "لوحة الدكتور"}</Link><Link href="/admin/students" className="secondary-button">{en ? "Students" : "إدارة الطلاب"}</Link><Link href="/admin/reports" className="secondary-button">{en ? "Reports" : "التقارير"}</Link><Link href="/admin/audit" className="secondary-button">{en ? "Audit log" : "سجل التدقيق"}</Link><Link href="/admin/payments" className="secondary-button">{en ? "Payments" : "مراجعة المدفوعات"}</Link><Link href="/admin/plans" className="secondary-button">{en ? "Subscription plans" : "خطط الاشتراك"}</Link><Link href="/admin/notifications" className="secondary-button">{en ? "Notifications" : "الإشعارات"}</Link><Link href="/admin/support" className="secondary-button">{en ? "Support" : "الدعم الفني"}</Link><Link href="/admin/achievements" className="secondary-button">{en ? "Achievements & honor roll" : "الإنجازات ولوحة الشرف"}</Link><Link href="/student" className="secondary-button">{en ? "Student area" : "منطقة الطالب"}</Link></nav>
      </header>
      <div className="doctor-admin-content">
        {loading ? <p>{en ? "Loading administration data..." : "جارٍ تحميل بيانات الإدارة..."}</p> : null}
        {error ? <p className="doctor-admin-alert" role="alert">{error}</p> : null}
        {message ? <p className="doctor-admin-success" role="status">{message}</p> : null}
        <section className="doctor-admin-panel">
          <div><span dir="ltr">NEW COURSE</span><h2>{en ? "Create a course" : "إنشاء كورس"}</h2><p>{en ? "Courses are saved as drafts and remain hidden from students until published." : "يُحفظ الكورس كمسودة ولا يظهر للطلاب حتى نشره."}</p></div>
          <form onSubmit={submit}>
            <label>{en ? "Grade" : "الصف الدراسي"}<select required value={gradeId} onChange={(event) => setGradeId(event.target.value)}><option value="">{en ? "Choose grade" : "اختر الصف"}</option>{grades.map((grade) => <option key={grade.id} value={grade.id}>{grade.nameAr}</option>)}</select></label>
            <label>{en ? "Slug" : "المعرّف المختصر (Slug)"}<input required value={slug} onChange={(event) => setSlug(event.target.value)} dir="ltr" pattern="[a-z0-9-]+" /></label>
            <label>{en ? "Course title (Arabic)" : "اسم الكورس بالعربية"}<input required value={titleAr} onChange={(event) => setTitleAr(event.target.value)} /></label>
            <label>{en ? "Course title (English)" : "اسم الكورس بالإنجليزية"}<input required value={titleEn} onChange={(event) => setTitleEn(event.target.value)} dir="ltr" /></label>
            <label>{en ? "Description (Arabic)" : "الوصف بالعربية"}<textarea value={descriptionAr} onChange={(event) => setDescriptionAr(event.target.value)} /></label>
            <label>{en ? "Description (English)" : "الوصف بالإنجليزية"}<textarea value={descriptionEn} onChange={(event) => setDescriptionEn(event.target.value)} dir="ltr" /></label>
            <button type="submit" disabled={saving || !gradeId}>{saving ? (en ? "Saving..." : "جارٍ الحفظ...") : (en ? "Save draft" : "حفظ كمسودة")}</button>
          </form>
        </section>
        <section className="doctor-admin-panel">
          <div><span dir="ltr">COURSE CATALOG</span><h2>{en ? "Courses" : "الكورسات"}</h2><p>{courses.length} {en ? "courses in the database." : "كورس في قاعدة البيانات."}</p></div>
          <div className="doctor-admin-course-list">
            {courses.length === 0 ? <p>{en ? "There are no courses yet. Add the first course using the form." : "لا توجد كورسات بعد. أضف أول كورس من النموذج."}</p> : courses.map((course) => (
              <article key={course.id}>
                <div><h3>{course.titleAr}</h3><p dir="ltr">{course.slug} · {course.lessonCount ?? 0} دروس</p></div>
                <span className={course.status === "published" ? "is-published" : "is-draft"}>{course.status === "published" ? (en ? "Published" : "منشور") : course.status === "archived" ? (en ? "Archived" : "مؤرشف") : (en ? "Draft" : "مسودة")}</span>
                {course.status === "draft" ? <button type="button" onClick={() => publish(course.id)}>{en ? "Publish" : "نشر"}</button> : null}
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
