"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { HlsVideoPlayer } from "@/components/student/hls-video-player";
import { ScreenPalVideoPlayer } from "@/components/student/screenpal-video-player";
import { StudentCommercePanel } from "@/components/student/student-commerce-panel";
import { useParams, useRouter } from "next/navigation";
import {
  CurrentUser, StudentCourse, getApiAssetUrl, getCurrentUser, getStudentCourses, markLessonComplete,
} from "@/lib/api";
import { useLanguage } from "@/components/i18n/language-provider";

const sections: Record<string, { title: string; titleEn:string; description: string; descriptionEn:string }> = {
  courses: { title: "كورساتي", titleEn:"My courses", description: "الكورسات التي تملك صلاحية الوصول إليها، ودروسها ومواردها التعليمية.", descriptionEn:"Courses you are entitled to access, including lessons and learning resources." },
  assessments: { title: "الاختبارات والنتائج", titleEn:"Assessments & results", description: "الاختبارات المتاحة ومحاولاتك ونتائجك ومراجعة الإجابات حسب إعدادات الاختبار.", descriptionEn:"Available assessments, attempts, results and answer reviews according to each test configuration." },
  homework: { title: "الواجبات", titleEn:"Homework", description: "الواجبات المطلوبة وتسليماتك وحالة التصحيح وملاحظات الدكتور.", descriptionEn:"Assigned work, your submissions, grading status and teacher feedback." },
  subscriptions: { title: "الاشتراكات والمدفوعات", titleEn:"Subscriptions & payments", description: "مشترياتك وطلبات الدفع وحالة الاشتراكات وتواريخ التفعيل والانتهاء.", descriptionEn:"Purchases, payment requests, subscription status and activation or expiry dates." },
  achievements: { title: "إنجازاتي", titleEn:"Achievements", description: "الشارات والإنجازات التي حصلت عليها خلال رحلتك التعليمية.", descriptionEn:"Badges and milestones earned throughout your learning journey." },
  notifications: { title: "الإشعارات", titleEn:"Notifications", description: "سجل إشعارات المنصة وحالات القراءة والإعلانات.", descriptionEn:"Platform notifications, read status and announcements." },
  support: { title: "الدعم الفني", titleEn:"Support", description: "تذاكر الدعم والمراسلات المتعلقة بطلبات المساعدة.", descriptionEn:"Support tickets and conversations related to your help requests." },
  account: { title: "الملف الشخصي", titleEn:"Profile", description: "بياناتك الشخصية وصورتك والبريد والهاتف والصف الدراسي.", descriptionEn:"Your personal details, picture, email, phone and school grade." },
  security: { title: "الأمان والجلسات", titleEn:"Security & sessions", description: "إعدادات أمان الحساب وإدارة الجلسات والأجهزة المسجلة.", descriptionEn:"Account security and management of signed-in sessions and devices." },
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
  const { language } = useLanguage();
  const en = language === "en";
  const sectionData = sections[params.section];
  const section = sectionData ? { title: en ? sectionData.titleEn : sectionData.title, description: en ? sectionData.descriptionEn : sectionData.description } : undefined;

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
      .catch((cause: { message?: string }) => { if (active) setError(cause.message || (en ? "Unable to load courses." : "تعذر تحميل الكورسات.")); })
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
      setError((cause as { message?: string }).message || (en ? "Unable to update lesson progress." : "تعذر تحديث تقدم الدرس."));
    } finally {
      setActionId(null);
    }
  };

  if (loading) return <main className="student-area" dir={en?"ltr":"rtl"}><div className="student-area-alert">{en?"Checking your session...":"جارٍ التحقق من الجلسة..."}</div></main>;
  if (!user) return null;
  if (!section) return <main className="student-area" dir={en?"ltr":"rtl"}><div className="student-area-alert"><h1>{en?"Page not found":"الصفحة غير موجودة"}</h1><Link href="/student">{en?"Return to dashboard":"العودة إلى لوحة الطالب"}</Link></div></main>;

  return (
    <main className="student-area" dir={en?"ltr":"rtl"}>
      <div className="student-area-inner">
        <header className="student-area-top">
          <div><span className="student-area-kicker">STUDENT SPACE</span><h1>{section.title}</h1><p>{section.description}</p></div>
          <Link className="secondary-button" href="/student">{en?"Student dashboard":"لوحة الطالب"}</Link>
        </header>

        {params.section === "subscriptions" ? <StudentCommercePanel /> : null}

        {params.section === "courses" ? (
          <section className="student-courses-live" aria-live="polite">
            {coursesLoading ? <p>{en?"Loading your enrolled courses...":"جارٍ تحميل كورساتك المسجلة..."}</p> : null}
            {error ? <p role="alert" className="student-area-alert">{error}</p> : null}
            {!coursesLoading && courses.length === 0 ? (
              <div className="student-area-alert">
                <h2>{en?"No active courses are available in your account yet":"لا توجد كورسات مفعّلة في حسابك حالياً"}</h2>
                <p>{en?"Courses will appear here after payment review and access activation by the platform administrator.":"ستظهر هنا الكورسات بعد مراجعة طلب الدفع وتفعيل صلاحية الوصول من إدارة المنصة."}</p>
                <Link href="/">{en?"Explore the platform":"استكشف المنصة"}</Link>
              </div>
            ) : null}
            <div className="student-live-course-grid">
              {courses.map((course) => {
                const completed = course.lessons.filter((lesson) => lesson.isCompleted).length;
                return (
                  <article className="student-live-course" key={course.id}>
                    <div className="student-live-course-heading">
                      <span dir="ltr">ENGLISH COURSE</span>
                      <h2>{en?course.titleEn:course.titleAr}</h2>
                      <p>{en?(course.descriptionEn||course.titleEn):(course.descriptionAr||course.titleEn)}</p>
                      <small>{en?`${completed} of ${course.lessons.length} lessons completed`:`${completed} من ${course.lessons.length} دروس مكتملة`}</small>
                    </div>
                    <ol>
                      {course.lessons.map((lesson) => (
                        <li key={lesson.id}>
                          <div><strong>{en?lesson.titleEn:lesson.titleAr}</strong><span>{lesson.titleEn}</span>
                            {lesson.activeVideoAssetId ? <HlsVideoPlayer lessonId={lesson.id} title={lesson.titleAr} /> : lesson.hasScreenPalVideo ? <ScreenPalVideoPlayer lessonId={lesson.id} title={lesson.titleAr} /> : null}
                            {lesson.resources.length > 0 ? <div className="student-lesson-resources">
                              <strong>{en?"Learning resources":"الموارد التعليمية"}</strong>
                              {lesson.resources.map((resource) => (
                                <details key={resource.id}>
                                  <summary>{en?resource.titleEn:resource.titleAr}</summary>
                                  <iframe title={resource.titleAr} src={getApiAssetUrl(`/api/v1/student/resources/${resource.id}/content`)} loading="lazy" />
                                </details>
                              ))}
                            </div> : null}
                          </div>
                          {lesson.isCompleted ? <span className="student-lesson-completed">{en?"Completed":"مكتمل"}</span> : lesson.activeVideoAssetId ? <span className="student-lesson-completed">{en?"Progress is tracked automatically":"يُسجّل التقدم تلقائياً أثناء المشاهدة"}</span> : (
                            <button type="button" disabled={actionId === lesson.id} onClick={() => completeLesson(lesson.id)}>
                              {actionId === lesson.id ? (en ? "Saving..." : "جارٍ الحفظ...") : lesson.hasScreenPalVideo ? (en ? "Mark lesson as completed" : "تحديد المحاضرة كمكتملة") : (en ? "Mark as completed" : "تحديد كمكتمل")}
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
