"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { CurrentUser, getCurrentUser } from "@/lib/api";
import { StudentAccountMenu } from "@/components/student/student-account-menu";

const studyTracks = [
  {
    grade: "10",
    label: "GRADE TEN",
    title: "الصف الأول الثانوي",
    description: "ابدأ رحلتك في المرحلة الثانوية، واستكشف الكورسات التعليمية المناسبة لصفك.",
    tone: "student-track-sky",
  },
  {
    grade: "11",
    label: "GRADE ELEVEN",
    title: "الصف الثاني الثانوي",
    description: "واصل بناء مهاراتك اللغوية وتابع المحتوى المخصص للصف الثاني الثانوي.",
    tone: "student-track-blue",
  },
  {
    grade: "12",
    label: "GRADE TWELVE",
    title: "الصف الثالث الثانوي",
    description: "نظّم استعدادك للمرحلة النهائية واستكشف مسارات الصف الثالث الثانوي.",
    tone: "student-track-navy",
  },
];

const studentSections = [
  { href: "/student/courses", title: "كورساتي", detail: "الكورسات والدروس والموارد التعليمية", icon: "▤", tag: "LEARNING" },
  { href: "/student/assessments", title: "الاختبارات والنتائج", detail: "محاولاتك ودرجاتك ومراجعة الإجابات", icon: "✓", tag: "ASSESSMENTS" },
  { href: "/student/homework", title: "الواجبات", detail: "التسليمات وملاحظات التصحيح", icon: "✎", tag: "HOMEWORK" },
  { href: "/student/subscriptions", title: "الاشتراكات والمدفوعات", detail: "المشتريات وطلبات الدفع وحالة الاشتراك", icon: "◈", tag: "PAYMENTS" },
  { href: "/student/achievements", title: "إنجازاتي", detail: "الشارات والإنجازات التعليمية", icon: "✦", tag: "ACHIEVEMENTS" },
  { href: "/student/notifications", title: "الإشعارات", detail: "التنبيهات والإعلانات وتحديثات المنصة", icon: "♧", tag: "UPDATES" },
  { href: "/student/support", title: "الدعم الفني", detail: "طلبات المساعدة ومتابعة الردود", icon: "?", tag: "SUPPORT" },
  { href: "/student/account", title: "الملف الشخصي", detail: "بياناتك الشخصية وإعدادات الحساب", icon: "◎", tag: "PROFILE" },
  { href: "/student/security", title: "الأمان والجلسات", detail: "إعدادات أمان الحساب والأجهزة", icon: "⌑", tag: "SECURITY" },
];

const learningSteps = [
  { number: "01", title: "اختر كورسك", detail: "استكشف المحتوى المتاح لصفك الدراسي." },
  { number: "02", title: "تابع الدروس", detail: "شاهد الدروس والمواد التعليمية داخل المنصة." },
  { number: "03", title: "اختبر تقدمك", detail: "تابع الاختبارات والواجبات والنتائج." },
];

export default function StudentDashboardPage() {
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
    return <main className="student-dashboard-loading" dir="rtl"><div className="student-loading-mark" /><p>جارٍ تجهيز مساحتك التعليمية...</p></main>;
  }
  if (!user) return null;

  const active = studyTracks[activeTrack];

  return (
    <main className="student-dashboard" dir="rtl">
      <header className="site-header student-site-header">
        <Link href="/" className="brand-lockup" aria-label="منصة الدكتور عبدالله - الرئيسية">
          <img src="/ae-horizontal.svg" alt="منصة الدكتور عبدالله لتعليم الإنجليزية" className="brand-logo" />
        </Link>
        <nav className="header-actions student-header-actions" aria-label="التنقل الرئيسي">
          <Link href="/" className="nav-link">الرئيسية</Link>
          <a href="#student-courses" className="nav-link">الكورسات</a>
          <a href="#student-sections" className="nav-link">مساحتي التعليمية</a>
          <StudentAccountMenu />
        </nav>
      </header>

      <section className="student-welcome" aria-labelledby="student-welcome-title">
        <div className="student-welcome-glow" aria-hidden="true" />
        <div className="student-welcome-inner">
          <div className="student-welcome-copy">
            <span className="student-dashboard-eyebrow" dir="ltr">YOUR LEARNING SPACE</span>
            <h1 id="student-welcome-title">مرحباً، <span>{user.fullName || "بك"}</span></h1>
            <p>مساحتك التعليمية لمتابعة كورساتك، وتنظيم دراستك، ومواصلة التقدم في تعلم اللغة الإنجليزية.</p>
            <div className="student-welcome-actions">
              <a href="#student-courses" className="student-primary-action">استكشف المسارات <span aria-hidden="true">←</span></a>
              <a href="#student-sections" className="student-ghost-action">انتقل إلى أقسامي</a>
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
            <h2 id="student-courses-title">المسارات الدراسية</h2>
          </div>
          <p>اختر صفك الدراسي لاستكشاف المسار التعليمي المناسب لك.</p>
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
                      <div><span className="student-track-mini-label">مسارك التعليمي</span><h3>{track.title}</h3><p>اللغة الإنجليزية · المرحلة الثانوية</p></div>
                    </div>
                    <div className="student-track-cover-bottom"><span dir="ltr">LEARN · PRACTICE · ACHIEVE</span><span className="student-track-cover-seal">EN</span></div>
                  </div>
                  <div className="student-track-caption">
                    <div><span className="student-track-caption-label">المسار الدراسي</span><h3>{track.title}</h3><p>{track.description}</p></div>
                    <Link href="/student/courses" aria-label={`استكشف كورسات ${track.title}`}>استكشف الكورسات <span aria-hidden="true">←</span></Link>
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

        <div className="student-enrolled-empty">
          <span className="student-empty-icon" aria-hidden="true">▤</span>
          <div><strong>كورساتك المسجلة</strong><p>ستظهر هنا الكورسات التي تم تفعيل وصولك إليها بعد إتمام التسجيل أو الاشتراك.</p></div>
          <Link href="/student/courses">عرض كورساتي <span aria-hidden="true">←</span></Link>
        </div>
        <p className="student-data-note">عرض الكورسات الفعلية وحالة اشتراكك يحتاج إلى ربط قائمة الكورسات وصلاحيات الوصول ببيانات الخادم.</p>
      </section>

      <section className="student-sections-section" id="student-sections" aria-labelledby="student-sections-title">
        <div className="student-section-heading">
          <div><span className="student-dashboard-eyebrow" dir="ltr">YOUR STUDENT TOOLS</span><h2 id="student-sections-title">مساحتك التعليمية</h2></div>
          <p>كل أدواتك التعليمية وإعدادات حسابك في مكان واحد.</p>
        </div>
        <div className="student-sections-grid">
          {studentSections.map((section) => (
            <Link href={section.href} className="student-section-card" key={section.href}>
              <div className="student-section-card-top"><span className="student-section-icon" aria-hidden="true">{section.icon}</span><span dir="ltr">{section.tag}</span></div>
              <div><h3>{section.title}</h3><p>{section.detail}</p></div>
              <span className="student-section-arrow" aria-hidden="true">↙</span>
            </Link>
          ))}
        </div>
      </section>

      <section className="student-journey-section" aria-labelledby="student-journey-title">
        <div className="student-section-heading">
          <div><span className="student-dashboard-eyebrow" dir="ltr">A CLEAR WAY FORWARD</span><h2 id="student-journey-title">خطوات رحلتك التعليمية</h2></div>
          <p>ابدأ من المسار المناسب، ثم تابع الدروس والتطبيق خطوة بخطوة.</p>
        </div>
        <div className="student-journey-grid">
          {learningSteps.map((step) => <article className="student-journey-step" key={step.number}><span dir="ltr">{step.number}</span><div><h3>{step.title}</h3><p>{step.detail}</p></div></article>)}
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
