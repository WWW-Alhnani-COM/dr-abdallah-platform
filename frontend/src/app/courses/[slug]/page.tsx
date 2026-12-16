"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import {useLanguage} from "@/components/i18n/language-provider";
import { useParams } from "next/navigation";
import { PublicCourseDetail, getPublicCourse } from "@/lib/api";

export default function PublicCourseDetailsPage() {\n  const {language}=useLanguage();const en=language==="en";
  const params = useParams<{ slug: string }>();
  const [course, setCourse] = useState<PublicCourseDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;
    getPublicCourse(params.slug)
      .then((item) => { if (active) setCourse(item); })
      .catch((cause: { message?: string }) => { if (active) setError(cause.message || "الكورس غير متاح."); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [params.slug]);

  return (
    <main className="public-course-detail" dir={en?"ltr":"rtl"}>
      <header><Link href="/"><img src="/ae-horizontal.svg" alt="منصة الدكتور عبدالله" /></Link><Link href="/courses">{en?"All courses":"كل الكورسات"}</Link></header>
      {loading ? <p className="public-course-detail-state">{en?"Loading course details...":"جارٍ تحميل تفاصيل الكورس..."}</p> : null}
      {error ? <div className="public-course-detail-state" role="alert"><h1>{en?"Unable to display this course":"تعذر عرض الكورس"}</h1><p>{error}</p><Link href="/courses">{en?"Back to courses":"العودة إلى الكورسات"}</Link></div> : null}
      {course ? (
        <>
          <section className="public-course-detail-hero">
            <span dir="ltr">DR. ABDALLAH · ENGLISH COURSE</span>
            <h1>{en?course.titleEn:course.titleAr}</h1>
            <p>{en?(course.descriptionEn||course.titleEn):(course.descriptionAr||course.titleEn)}</p>
            <div><Link href="/auth/register">{en?"Create an account to continue":"إنشاء حساب للمتابعة"}</Link><Link href="/auth/login">{en?"I already have an account":"لدي حساب بالفعل"}</Link></div>
          </section>
          <section className="public-course-detail-content">
            <div><span dir="ltr">COURSE OVERVIEW</span><h2>{en?"Course content":"محتوى الكورس"}</h2><p>{en?"This is the list of published lessons. Viewing lesson content requires active access on your account.":"هذه قائمة الدروس المنشورة في الكورس. مشاهدة محتوى الدروس تتطلب تفعيل صلاحية الوصول إلى حسابك."}</p></div>
            {course.lessons.length === 0 ? <p className="public-course-detail-state">{en?"No lessons have been published for this course yet.":"لم تُنشر دروس في هذا الكورس بعد."}</p> : (
              <ol>{course.lessons.map((lesson, index) => <li key={lesson.id}><span dir="ltr">{String(index + 1).padStart(2, "0")}</span><div><strong>{en?lesson.titleEn:lesson.titleAr}</strong><small>{lesson.titleEn}</small></div></li>)}</ol>
            )}
          </section>
        </>
      ) : null}
      <footer><span>© {new Date().getFullYear()} Dr. Abdallah</span><Link href="/courses">{en?"Explore more courses":"استكشف باقي الكورسات"}</Link></footer>
    </main>
  );
}
