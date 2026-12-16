"use client";

import { useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { CatalogCourse, Grade, getGrades, getPublicCourses } from "@/lib/api";

export default function PublicCoursesPage() {
  const [grades, setGrades] = useState<Grade[]>([]);
  const [courses, setCourses] = useState<CatalogCourse[]>([]);
  const [gradeId, setGradeId] = useState("all");
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;
    Promise.all([getGrades(), getPublicCourses()])
      .then(([gradeItems, courseItems]) => {
        if (!active) return;
        setGrades(gradeItems);
        setCourses(courseItems);
      })
      .catch((cause: { message?: string }) => {
        if (active) setError(cause.message || "تعذر تحميل الكورسات المتاحة.");
      })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  const visibleCourses = useMemo(
    () => gradeId === "all" ? courses : courses.filter((course) => course.gradeId === gradeId),
    [courses, gradeId],
  );

  return (
    <main className="public-catalog" dir="rtl">
      <header className="public-catalog-header">
        <Link href="/" aria-label="العودة إلى الرئيسية"><img src="/ae-horizontal.svg" alt="منصة الدكتور عبدالله" /></Link>
        <nav><Link href="/">الرئيسية</Link><Link href="/auth/login">تسجيل الدخول</Link><Link href="/auth/register" className="catalog-join">إنشاء حساب</Link></nav>
      </header>
      <section className="public-catalog-hero">
        <span dir="ltr">EXPLORE THE COURSES</span>
        <h1>اكتشف الكورسات التعليمية</h1>
        <p>تصفّح الكورسات المنشورة واختر ما يناسب صفك الدراسي.</p>
      </section>
      <section className="public-catalog-content">
        <div className="public-catalog-filter">
          <div><span dir="ltr">COURSE CATALOG</span><h2>الكورسات المتاحة</h2></div>
          <label>تصفية حسب الصف<select value={gradeId} onChange={(event) => setGradeId(event.target.value)}><option value="all">كل الصفوف</option>{grades.map((grade) => <option key={grade.id} value={grade.id}>{grade.nameAr}</option>)}</select></label>
        </div>
        {loading ? <p>جارٍ تحميل الكورسات...</p> : null}
        {error ? <p className="doctor-admin-alert" role="alert">{error}</p> : null}
        {!loading && !error && visibleCourses.length === 0 ? (
          <div className="public-catalog-empty"><span aria-hidden="true">▤</span><h2>لا توجد كورسات منشورة في هذا الصف حالياً</h2><p>ستظهر الكورسات هنا بعد أن يقوم الدكتور بإضافتها ونشرها.</p></div>
        ) : null}
        <div className="public-course-grid">
          {visibleCourses.map((course) => (
            <article className="public-course-card" key={course.id}>
              <div className="public-course-card-art"><span dir="ltr">DR. ABDALLAH</span><strong>EN</strong><small dir="ltr">ENGLISH LEARNING</small></div>
              <div><span dir="ltr">GRADE TRACK</span><h3>{course.titleAr}</h3><p>{course.descriptionAr || course.titleEn}</p><small>{course.lessonCount ?? 0} دروس منشورة</small></div>
              <Link href={`/courses/${course.slug}`}>تفاصيل الكورس <span aria-hidden="true">←</span></Link>
            </article>
          ))}
        </div>
      </section>
      <footer className="public-catalog-footer"><span>© {new Date().getFullYear()} Dr. Abdallah</span><Link href="/">العودة إلى المنصة</Link></footer>
    </main>
  );
}
