"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { StudentDashboardSummary, getStudentDashboard } from "@/lib/api";

export function StudentEnrolledCourses() {
  const [data, setData] = useState<StudentDashboardSummary | null>(null);
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;
    getStudentDashboard()
      .then((summary) => { if (active) setData(summary); })
      .catch((cause: { message?: string }) => { if (active) setError(cause.message || "تعذر تحميل كورساتك."); });
    return () => { active = false; };
  }, []);

  if (error) return <p className="student-data-note" role="alert">{error}</p>;
  if (!data) return <div className="student-enrolled-empty"><span className="student-empty-icon" aria-hidden="true">◌</span><div><strong>كورساتك المسجلة</strong><p>جارٍ تحميل الكورسات المفعّلة في حسابك...</p></div></div>;
  if (data.courses.length === 0) {
    return (
      <div className="student-enrolled-empty">
        <span className="student-empty-icon" aria-hidden="true">▤</span>
        <div><strong>لا توجد كورسات مفعّلة حالياً</strong><p>ستظهر هنا الكورسات بعد مراجعة طلب الدفع وتفعيل صلاحية الوصول من إدارة المنصة.</p></div>
        <Link href="/student/courses">عرض كورساتي <span aria-hidden="true">←</span></Link>
      </div>
    );
  }

  return (
    <div className="student-enrolled-live">
      {data.courses.map((course) => {
        const percent = course.lessonCount > 0 ? Math.round(course.completedLessons / course.lessonCount * 100) : 0;
        return (
          <article className="student-enrolled-live-card" key={course.id}>
            <div><span dir="ltr">YOUR COURSE</span><h3>{course.titleAr}</h3><p>{course.titleEn}</p></div>
            <div className="student-enrolled-progress"><span>{course.completedLessons} / {course.lessonCount} دروس</span><strong>{percent}%</strong><div><i style={{ width: `${percent}%` }} /></div></div>
            <Link href="/student/courses">متابعة الكورس <span aria-hidden="true">←</span></Link>
          </article>
        );
      })}
    </div>
  );
}
