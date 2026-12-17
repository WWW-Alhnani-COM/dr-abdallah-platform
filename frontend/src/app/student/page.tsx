"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { CurrentUser, getCurrentUser } from "@/lib/api";
import { StudentAccountMenu } from "@/components/student/student-account-menu";
import { StudentEnrolledCourses } from "@/components/student/student-enrolled-courses";
import { useLanguage } from "@/components/i18n/language-provider";

const studyTracks = [
  {
    grade: "10",
    label: "GRADE TEN",
    title: "الصف الأول الثانوي", titleEn: "First Secondary",
    description: "ابدأ رحلتك في المرحلة الثانوية، واستكشف الكورسات التعليمية المناسبة لصفك.", descriptionEn: "Start your secondary school journey and explore courses designed for your grade.",
    tone: "student-track-sky",
  },
  {
    grade: "11",
    label: "GRADE ELEVEN",
    title: "الصف الثاني الثانوي", titleEn: "Second Secondary",
    description: "واصل بناء مهاراتك اللغوية وتابع المحتوى المخصص للصف الثاني الثانوي.", descriptionEn: "Build your language skills with learning content designed for the second secondary grade.",
    tone: "student-track-blue",
  },
  {
    grade: "12",
    label: "GRADE TWELVE",
    title: "الصف الثالث الثانوي", titleEn: "Third Secondary",
    description: "نظّم استعدادك للمرحلة النهائية واستكشف مسارات الصف الثالث الثانوي.", descriptionEn: "Organize your final-year preparation and explore the third secondary learning path.",
    tone: "student-track-navy",
  },
];

const studentSections = [
  { href: "/student/courses", title: "كورساتي", titleEn: "My courses", detail: "الكورسات والدروس والموارد التعليمية", detailEn: "Courses, lessons and learning resources", icon: "▤", tag: "LEARNING" },
  { href: "/student/assessments", title: "الاختبارات والنتائج", titleEn: "Assessments & results", detail: "محاولاتك ودرجاتك ومراجعة الإجابات", detailEn: "Attempts, grades and answer reviews", icon: "✓", tag: "ASSESSMENTS" },
  { href: "/student/homework", title: "الواجبات", titleEn: "Homework", detail: "التسليمات وملاحظات التصحيح", detailEn: "Submissions and review feedback", icon: "✎", tag: "HOMEWORK" },
  { href: "/student/subscriptions", title: "الاشتراكات والمدفوعات", titleEn: "Subscriptions & payments", detail: "المشتريات وطلبات الدفع وحالة الاشتراك", detailEn: "Purchases, payment requests and subscription status", icon: "◈", tag: "PAYMENTS" },
  { href: "/student/achievements", title: "إنجازاتي", titleEn: "Achievements", detail: "الشارات والإنجازات التعليمية", detailEn: "Badges and learning milestones", icon: "✦", tag: "ACHIEVEMENTS" },
  { href: "/leaderboard", title: "لوحة الشرف", titleEn: "Honor roll", detail: "سياسة الخصوصية والنشر العام", detailEn: "Privacy and public publishing settings", icon: "☆", tag: "LEADERBOARD" },
  { href: "/student/notifications", title: "الإشعارات", titleEn: "Notifications", detail: "التنبيهات والإعلانات وتحديثات المنصة", detailEn: "Alerts, announcements and platform updates", icon: "♧", tag: "UPDATES" },
  { href: "/student/support", title: "الدعم الفني", titleEn: "Support", detail: "طلبات المساعدة ومتابعة الردود", detailEn: "Help requests and replies", icon: "?", tag: "SUPPORT" },
  { href: "/student/account", title: "الملف الشخصي", titleEn: "Profile", detail: "بياناتك الشخصية وإعدادات الحساب", detailEn: "Personal details and account settings", icon: "◎", tag: "PROFILE" },
  { href: "/student/security", title: "الأمان والجلسات", titleEn: "Security & sessions", detail: "إعدادات أمان الحساب والأجهزة", detailEn: "Account security and signed-in devices", icon: "⌑", tag: "SECURITY" },
];

const learningSteps = [
  { number: "01", title: "اختر كورسك", titleEn: "Choose your course", detail: "استكشف المحتوى المتاح لصفك الدراسي.", detailEn: "Explore the content available for your grade." },
  { number: "02", title: "تابع الدروس", titleEn: "Follow your lessons", detail: "شاهد الدروس والمواد التعليمية داخل المنصة.", detailEn: "Watch lessons and learning materials on the platform." },
  { number: "03", title: "اختبر تقدمك", titleEn: "Measure your progress", detail: "تابع الاختبارات والواجبات والنتائج.", detailEn: "Track assessments, homework and results." },
];

export default function StudentDashboardPage() {
  const { language } = useLanguage();
  const en = language === "en";
  const [user, setUser] = useState<CurrentUser | null>(null);
  const [loading, setLoading] = useState(true);
  const [activeTrack, setActiveTrack] = useState(0);
  const [pointerStart, setPointerStart] = useState<number | null>(null);
  const router = useRouter();

  useEffect(() => {
    let active = true;
    getCurrentUser()
      .then((current) => { if (active) setUser(current); })
      .catch(() => { if (active) router.replace("/auth/login"); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [router]);

  const previousTrack = () => setActiveTrack((index) => (index - 1 + studyTracks.length) % studyTracks.length);
  const nextTrack = () => setActiveTrack((index) => (index + 1) % studyTracks.length);

  if (loading) {
    return <main className="student-dashboard-loading" dir={en ? "ltr" : "rtl"}><div className="student-loading-mark" /><p>{en ? "Preparing your learning space..." : "جارٍ تجهيز مساحتك التعليمية..."}</p></main>;
  }
  if (!user) return null;


  return (
    <main className="student-dashboard" dir={en ? "ltr" : "rtl"}>
      <header className="site-header student-site-header">
        <Link href="/" className="brand-lockup" aria-label="منصة الدكتور عبدالله - الرئيسية">
          <img src="/ae-horizontal.svg" alt="منصة الدكتور عبدالله لتعليم الإنجليزية" className="brand-logo" />
        </Link>
        <nav className="header-actions student-header-actions" aria-label="التنقل الرئيسي">
          <Link href="/" className="nav-link">{en ? "Home" : "الرئيسية"}</Link>
          <a href="#student-courses" className="nav-link">{en ? "Courses" : "الكورسات"}</a>
          <a href="#student-sections" className="nav-link">{en ? "My learning space" : "مساحتي التعليمية"}</a>
          <StudentAccountMenu />
        </nav>
      </header>

      <section className="student-welcome" aria-labelledby="student-welcome-title">
        <div className="student-welcome-glow" aria-hidden="true" />
        <div className="student-welcome-inner">
          <div className="student-welcome-copy">
            <span className="student-dashboard-eyebrow" dir="ltr">YOUR LEARNING SPACE</span>
            <h1 id="student-welcome-title">{en ? "Welcome, " : "مرحباً، "}<span>{user.fullName || (en ? "there" : "بك")}</span></h1>
            <p>{en ? "Your learning space to follow courses, organize your studies and keep progressing in English." : "مساحتك التعليمية لمتابعة كورساتك، وتنظيم دراستك، ومواصلة التقدم في تعلم اللغة الإنجليزية."}</p>
            <div className="student-welcome-actions">
              <a href="#student-courses" className="student-primary-action">{en ? "Explore paths" : "استكشف المسارات"} <span aria-hidden="true">←</span></a>
              <a href="#student-sections" className="student-ghost-action">{en ? "Go to my sections" : "انتقل إلى أقسامي"}</a>
            </div>
          </div>
          <div className="student-welcome-art" aria-hidden="true">
            <div className="student-art-orbit student-art-orbit-one" />
            <div className="student-art-orbit student-art-orbit-two" />
            <div className="student-art-core"><span>EN</span><strong>LEARN</strong><small>· PRACTICE · ACHIEVE ·</small></div>
            <span className="student-art-index">01 / STUDENT</span>
          </div>
        </div>
      </section>

      <section className="student-courses-section" id="student-courses" aria-labelledby="student-courses-title">
        <div className="student-section-heading">
          <div>
            <span className="student-dashboard-eyebrow" dir="ltr">EXPLORE YOUR LEARNING PATH</span>
            <h2 id="student-courses-title">{en ? "Study paths" : "المسارات الدراسية"}</h2>
          </div>
          <p>{en ? "Choose your school grade to explore the right learning path." : "اختر صفك الدراسي لاستكشاف المسار التعليمي المناسب لك."}</p>
        </div>

        <div
          className="student-coverflow"
          aria-label="عارض المسارات الدراسية"
          onPointerDown={(event) => setPointerStart(event.clientX)}
          onPointerUp={(event) => {
            if (pointerStart === null) return;
            const distance = event.clientX - pointerStart;
            if (Math.abs(distance) > 45) (distance > 0 ? previousTrack : nextTrack)();
            setPointerStart(null);
          }}
          onPointerCancel={() => setPointerStart(null)}
          onKeyDown={(event) => {
            if (event.key === "ArrowLeft") { event.preventDefault(); nextTrack(); }
            if (event.key === "ArrowRight") { event.preventDefault(); previousTrack(); }
          }}
          tabIndex={0}
        >
          <div className="student-coverflow-track">
            {studyTracks.map((track, index) => {
              const distance = (index - activeTrack + studyTracks.length) % studyTracks.length;
              const position = distance === 0 ? "active" : distance === 1 ? "next" : "previous";
              return (
                <article className={`student-track-slide student-track-${position} ${track.tone}`} key={track.grade} aria-hidden={distance !== 0}>
                  <div className="student-track-cover">
                    <div className="student-track-cover-lines" aria-hidden="true" />
                    <div className="student-track-cover-top"><span dir="ltr">DR. ABDALLAH</span><span dir="ltr">{track.label}</span></div>
                    <div className="student-track-cover-main">
                      <span className="student-track-grade" dir="ltr">{track.grade}</span>
                      <div><span className="student-track-mini-label">{en ? "YOUR LEARNING PATH" : "مسارك التعليمي"}</span><h3>{track.title}</h3><p>{en ? "English · Secondary school" : "اللغة الإنجليزية · المرحلة الثانوية"}</p></div>
                    </div>
                    <div className="student-track-cover-bottom"><span dir="ltr">LEARN · PRACTICE · ACHIEVE</span><span className="student-track-cover-seal">EN</span></div>
                  </div>
                  <div className="student-track-caption">
                    <div><span className="student-track-caption-label">{en ? "STUDY PATH" : "المسار الدراسي"}</span><h3>{en ? track.titleEn : track.title}</h3><p>{en ? track.descriptionEn : track.description}</p></div>
                    <Link href="/student/courses" aria-label={en ? `Explore ${track.title} courses` : `استكشف كورسات ${track.title}`} tabIndex={distance === 0 ? 0 : -1}>{en ? "Explore courses" : "استكشف الكورسات"} <span aria-hidden="true">{en ? "→" : "←"}</span></Link>
                  </div>
                </article>
              );
            })}
          </div>
          <div className="student-coverflow-controls">
            <button type="button" onClick={previousTrack} aria-label="المسار السابق">←</button>
            <span aria-live="polite"><strong>{String(activeTrack + 1).padStart(2, "0")}</strong><i />{String(studyTracks.length).padStart(2, "0")}</span>
            <button type="button" onClick={nextTrack} aria-label="المسار التالي">→</button>
          </div>
          <div className="student-coverflow-dots" aria-label="اختيار المسار">
            {studyTracks.map((track, index) => (
              <button key={track.grade} type="button" className={index === activeTrack ? "is-active" : ""} aria-label={`عرض ${track.title}`} aria-pressed={index === activeTrack} onClick={() => setActiveTrack(index)} />
            ))}
          </div>
        </div>

        <StudentEnrolledCourses />
      </section>

      <section className="student-sections-section" id="student-sections" aria-labelledby="student-sections-title">
        <div className="student-section-heading">
          <div><span className="student-dashboard-eyebrow" dir="ltr">YOUR STUDENT TOOLS</span><h2 id="student-sections-title">{en ? "Your learning space" : "مساحتك التعليمية"}</h2></div>
          <p>{en ? "All your learning tools and account settings in one place." : "كل أدواتك التعليمية وإعدادات حسابك في مكان واحد."}</p>
        </div>
        <div className="student-sections-grid">
          {studentSections.map((section) => (
            <Link href={section.href} className="student-section-card" key={section.href}>
              <div className="student-section-card-top"><span className="student-section-icon" aria-hidden="true">{section.icon}</span><span dir="ltr">{section.tag}</span></div>
              <div><h3>{en ? section.titleEn : section.title}</h3><p>{en ? section.detailEn : section.detail}</p></div>
              <span className="student-section-arrow" aria-hidden="true">↙</span>
            </Link>
          ))}
        </div>
      </section>

      <section className="student-journey-section" aria-labelledby="student-journey-title">
        <div className="student-section-heading">
          <div><span className="student-dashboard-eyebrow" dir="ltr">A CLEAR WAY FORWARD</span><h2 id="student-journey-title">{en ? "Your learning journey" : "خطوات رحلتك التعليمية"}</h2></div>
          <p>{en ? "Start with the right path, then follow lessons and practice step by step." : "ابدأ من المسار المناسب، ثم تابع الدروس والتطبيق خطوة بخطوة."}</p>
        </div>
        <div className="student-journey-grid">
          {learningSteps.map((step) => <article className="student-journey-step" key={step.number}><span dir="ltr">{step.number}</span><div><h3>{en ? step.titleEn : step.title}</h3><p>{en ? step.detailEn : step.detail}</p></div></article>)}
        </div>
      </section>

      <section className="student-bottom-cta">
        <div><span dir="ltr">KEEP MOVING FORWARD</span><h2>كل خطوة في تعلمك تصنع فرقاً.</h2><p>تابع مسارك التعليمي واجعل التعلم عادة مستمرة.</p></div>
        <Link href="/student/courses">تابع إلى كورساتي <span aria-hidden="true">←</span></Link>
      </section>

      <footer className="student-footer">
        <div className="student-footer-brand"><img src="/ae-mark-mono.svg" alt="" /><strong>منصة الدكتور عبدالله</strong><span>لتعليم اللغة الإنجليزية</span></div>
        <nav aria-label="روابط تذييل الصفحة"><Link href="/">الرئيسية</Link><a href="#student-courses">المسارات الدراسية</a><a href="#student-sections">مساحتي التعليمية</a><Link href="/student/account">إعدادات الحساب</Link></nav>
        <span className="student-footer-copy">© {new Date().getFullYear()} Dr. Abdallah · جميع الحقوق محفوظة</span>
      </footer>
    </main>
  );
}
