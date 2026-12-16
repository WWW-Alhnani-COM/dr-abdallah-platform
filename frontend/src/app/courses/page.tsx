"use client";

import { useEffect, useMemo, useState } from "react";
import Link from "next/link";
import {useLanguage} from "@/components/i18n/language-provider";
import { CatalogCourse, Grade, getGrades, getPublicCourses } from "@/lib/api";

export default function PublicCoursesPage() {\n  const {language}=useLanguage();const en=language==="en";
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
    <main className="public-catalog" dir={en?"ltr":"rtl"}>
      <header className="public-catalog-header">
        <Link href="/" aria-label={en?"Back to home":"العودة إلى الرئيسية"}><img src="/ae-horizontal.svg" alt="منصة الدكتور عبدالله" /></Link>
        <nav><Link href="/">{en?"Home":"الرئيسية"}</Link><Link href="/auth/login">{en?"Sign in":"تسجيل الدخول"}</Link><Link href="/auth/register" className="catalog-join">{en?"Create account":"إنشاء حساب"}</Link></nav>
      </header>
      <section className="public-catalog-hero">
        <span dir="ltr">EXPLORE THE COURSES</span>
        <h1>{en?"Explore learning courses":"اكتشف الكورسات التعليمية"}</h1>
        <p>{en?"Browse published courses and choose the path that matches your school grade.":"تصفّح الكورسات المنشورة واختر ما يناسب صفك الدراسي."}</p>
      </section>
      <section className="public-catalog-content">
        <div className="public-catalog-filter">
          <div><span dir="ltr">COURSE CATALOG</span><h2>{en?"Available courses":"الكورسات المتاحة"}</h2></div>
          <label>{en?"Filter by grade":"تصفية حسب الصف"}<select value={gradeId} onChange={(event) => setGradeId(event.target.value)}><option value="all">{en?"All grades":"كل الصفوف"}</option>{grades.map((grade) => <option key={grade.id} value={grade.id}>{grade.nameAr}</option>)}</select></label>
        </div>
        {loading ? <p>{en?"Loading courses...":"جارٍ تحميل الكورسات..."}</p> : null}
        {error ? <p className="doctor-admin-alert" role="alert">{error}</p> : null}
        {!loading && !error && visibleCourses.length === 0 ? (
          <div className="public-catalog-empty"><span aria-hidden="true">▤</span><h2>{en?"No published courses for this grade yet":"لا توجد كورسات منشورة في هذا الصف حالياً"}</h2><p>{en?"Courses will appear here after the teacher adds and publishes them.":"ستظهر الكورسات هنا بعد أن يقوم الدكتور بإضافتها ونشرها."}</p></div>
        ) : null}
        <div className="public-course-grid">
          {visibleCourses.map((course) => (
            <article className="public-course-card" key={course.id}>
              <div className="public-course-card-art"><span dir="ltr">DR. ABDALLAH</span><strong>EN</strong><small dir="ltr">ENGLISH LEARNING</small></div>
              <div><span dir="ltr">GRADE TRACK</span><h3>{en?course.titleEn:course.titleAr}</h3><p>{en?(course.descriptionEn||course.titleEn):(course.descriptionAr||course.titleEn)}</p><small>{course.lessonCount ?? 0}{en?" published lessons":" دروس منشورة"}</small></div>
              <Link href={`/courses/${course.slug}`}>{en?"Course details":"تفاصيل الكورس"} <span aria-hidden="true">{en?"→":"←"}</span></Link>
            </article>
          ))}
        </div>
      </section>
      <footer className="public-catalog-footer"><span>© {new Date().getFullYear()} Dr. Abdallah</span><Link href="/">{en?"Back to platform":"العودة إلى المنصة"}</Link></footer>
    </main>
  );
}
