"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { HlsVideoPlayer } from "@/components/student/hls-video-player";
import { StudentCommercePanel } from "@/components/student/student-commerce-panel";
import { useParams, useRouter } from "next/navigation";
import {
  CurrentUser, StudentCourse, getApiAssetUrl, getCurrentUser, getStudentCourses, markLessonComplete,
} from "@/lib/api";

const sections: Record<string, { title: string; description: string }> = {
  courses: { title: "كورساتي", description: "الكورسات التي تملك صلاحية الوصول إليها، ودروسها ومواردها التعليمية." },
  assessments: { title: "الاختبارات والنتائج", description: "الاختبارات المتاحة ومحاولاتك ونتائجك ومراجعة الإجابات حسب إعدادات الاختبار." },
  homework: { title: "الواجبات", description: "الواجبات المطلوبة وتسليماتك وحالة التصحيح وملاحظات الدكتور." },
  subscriptions: { title: "الاشتراكات والمدفوعات", description: "مشترياتك وطلبات الدفع وحالة الاشتراكات وتواريخ التفعيل والانتهاء." },
  achievements: { title: "إنجازاتي", description: "الشارات والإنجازات التي حصلت عليها خلال رحلتك التعليمية." },
  notifications: { title: "الإشعارات", description: "سجل إشعارات المنصة وحالات القراءة والإعلانات." },
  support: { title: "الدعم الفني", description: "تذاكر الدعم والمراسلات المتعلقة بطلبات المساعدة." },
  account: { title: "الملف الشخصي", description: "بياناتك الشخصية وصورتك والبريد والهاتف والصف الدراسي." },
  security: { title: "الأمان والجلسات", description: "إعدادات أمان الحساب وإدارة الجلسات والأجهزة المسجلة." },
};

export default function StudentSectionPage() {
  const params = useParams<{ section: string }>();
  const [user, setUser] = useState<CurrentUser | null>(null);
  const [courses, setCourses] = useState<StudentCourse[]>([]);
  const [loading, setLoading] = useState(true);
  const [coursesLoading, setCoursesLoading] = useState(false);
  const [error, setError] = useState("");
  const [actionId, setActionId] = useState<string | null>(null);
  const router = useRouter();
  const section = sections[params.section];

  useEffect(() => {
    let active = true;
    getCurrentUser()
      .then((current) => { if (active) setUser(current); })
      .catch(() => { if (active) router.replace("/auth/login"); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [router]);

  useEffect(() => {
    if (!user || params.section !== "courses") return;
    let active = true;
    setCoursesLoading(true);
    getStudentCourses()
      .then((items) => { if (active) setCourses(items); })
      .catch((cause: { message?: string }) => { if (active) setError(cause.message || "تعذر تحميل الكورسات."); })
      .finally(() => { if (active) setCoursesLoading(false); });
    return () => { active = false; };
  }, [user, params.section]);

  const completeLesson = async (lessonId: string) => {
    setActionId(lessonId);
    setError("");
    try {
      await markLessonComplete(lessonId);
      setCourses((current) => current.map((course) => ({
        ...course,
        lessons: course.lessons.map((lesson) =>
          lesson.id === lessonId ? { ...lesson, isCompleted: true } : lesson),
      })));
    } catch (cause) {
      setError((cause as { message?: string }).message || "تعذر تحديث تقدم الدرس.");
    } finally {
      setActionId(null);
    }
  };

  if (loading) return <main className="student-area"><div className="student-area-alert">جارٍ التحقق من الجلسة...</div></main>;
  if (!user) return null;
  if (!section) return <main className="student-area"><div className="student-area-alert"><h1>الصفحة غير موجودة</h1><Link href="/student">العودة إلى لوحة الطالب</Link></div></main>;

  return (
    <main className="student-area" dir="rtl">
      <div className="student-area-inner">
        <header className="student-area-top">
          <div><span className="student-area-kicker">STUDENT SPACE</span><h1>{section.title}</h1><p>{section.description}</p></div>
          <Link className="secondary-button" href="/student">لوحة الطالب</Link>
        </header>

        {params.section === "subscriptions" ? <StudentCommercePanel /> : null}

        {params.section === "courses" ? (
          <section className="student-courses-live" aria-live="polite">
            {coursesLoading ? <p>جارٍ تحميل كورساتك المسجلة...</p> : null}
            {error ? <p role="alert" className="student-area-alert">{error}</p> : null}
            {!coursesLoading && courses.length === 0 ? (
              <div className="student-area-alert">
                <h2>لا توجد كورسات مفعّلة في حسابك حالياً</h2>
                <p>ستظهر هنا الكورسات بعد مراجعة طلب الدفع وتفعيل صلاحية الوصول من إدارة المنصة.</p>
                <Link href="/">استكشف المنصة</Link>
              </div>
            ) : null}
            <div className="student-live-course-grid">
              {courses.map((course) => {
                const completed = course.lessons.filter((lesson) => lesson.isCompleted).length;
                return (
                  <article className="student-live-course" key={course.id}>
                    <div className="student-live-course-heading">
                      <span dir="ltr">ENGLISH COURSE</span>
                      <h2>{course.titleAr}</h2>
                      <p>{course.descriptionAr || course.titleEn}</p>
                      <small>{completed} من {course.lessons.length} دروس مكتملة</small>
                    </div>
                    <ol>
                      {course.lessons.map((lesson) => (
                        <li key={lesson.id}>
                          <div><strong>{lesson.titleAr}</strong><span>{lesson.titleEn}</span>
                            {lesson.activeVideoAssetId ? <HlsVideoPlayer lessonId={lesson.id} title={lesson.titleAr} /> : null}
                            {lesson.resources.length > 0 ? <div className="student-lesson-resources">
                              <strong>الموارد التعليمية</strong>
                              {lesson.resources.map((resource) => (
                                <details key={resource.id}>
                                  <summary>{resource.titleAr}</summary>
                                  <iframe title={resource.titleAr} src={getApiAssetUrl(`/api/v1/student/resources/${resource.id}/content`)} loading="lazy" />
                                </details>
                              ))}
                            </div> : null}
                          </div>
                          {lesson.isCompleted ? <span className="student-lesson-completed">مكتمل</span> : lesson.activeVideoAssetId ? <span className="student-lesson-completed">شاهد الدرس لاحتساب التقدم</span> : (
                            <button type="button" disabled={actionId === lesson.id} onClick={() => completeLesson(lesson.id)}>
                              {actionId === lesson.id ? "جارٍ الحفظ..." : "تحديد كمكتمل"}
                            </button>
                          )}
                        </li>
                      ))}
                    </ol>
                  </article>
                );
              })}
            </div>
          </section>
        ) : (
          <section className="student-area-alert">
            <h2>{section.title}</h2>
            <p>لم تُربط عمليات هذا القسم بالخادم بعد. سيظهر المحتوى الفعلي بعد تنفيذ وحدته الوظيفية، ولن تُعرض بيانات تجريبية على أنها بيانات حقيقية.</p>
            <Link href="/student">العودة إلى لوحة الطالب</Link>
          </section>
        )}
      </div>
    </main>
  );
}
