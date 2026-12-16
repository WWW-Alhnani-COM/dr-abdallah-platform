"use client";

import { useState } from "react";
import Link from "next/link";
import Image from "next/image";
import { AeBrandMark } from "@/components/brand/ae-brand-mark";

const courses = [
 { number: "10", title: "الصف الأول الثانوي", english: "GRADE TEN", description: "ابدأ ببناء أساسك في المفردات والقواعد ومهارات اللغة الإنجليزية." },
 { number: "11", title: "الصف الثاني الثانوي", english: "GRADE ELEVEN", description: "طوّر مهاراتك اللغوية وعمّق فهمك خطوة بعد أخرى." },
 { number: "12", title: "الصف الثالث الثانوي", english: "GRADE TWELVE", description: "نظّم مراجعتك واستعد للمرحلة النهائية بثقة." },
];

const features = [
 { number: "01", title: "شرح واضح ومنظم", detail: "محتوى تعليمي مرتب يساعدك على فهم الدروس ومتابعتها." },
 { number: "02", title: "تعلم يناسب صفك", detail: "مسارات مخصصة للصفوف الأول والثاني والثالث الثانوي." },
 { number: "03", title: "تدريب وممارسة", detail: "اجعل الممارسة جزءاً من رحلتك في تعلم اللغة الإنجليزية." },
 { number: "04", title: "رحلة تعلم مترابطة", detail: "انتقل بين مراحل التعلم بخطوات واضحة وأهداف محددة." },
];

const learningSteps = [
 { number: "01", title: "اختر صفك الدراسي", detail: "ابدأ بالمسار المناسب لمرحلتك الدراسية." },
 { number: "02", title: "تعرّف على الكورس", detail: "استكشف المحتوى التعليمي وخطتك للدراسة." },
 { number: "03", title: "تعلّم وطبّق", detail: "تابع الدروس وخصص وقتاً منتظماً للممارسة." },
 { number: "04", title: "واصل التقدم", detail: "حافظ على الاستمرارية واجعل كل خطوة تقرّبك من هدفك." },
];

const sectionLinks = [
 { href: "#about", label: "عن الدكتور والمنصة" },
 { href: "#courses", label: "الكورسات" },
 { href: "#features", label: "مميزات المنصة" },
 { href: "#learning-path", label: "المسار التعليمي" },
 { href: "#honor-roll", label: "لوحة الشرف" },
];

export default function HomePage() {
 const [menuOpen, setMenuOpen] = useState(false);

 const closeMenu = () => setMenuOpen(false);

 return (
  <main className="landing-page">
   <header className="site-header">
    <button
     className="mobile-menu-toggle"
     type="button"
     aria-label={menuOpen ? "إغلاق القائمة" : "فتح القائمة"}
     aria-expanded={menuOpen}
     aria-controls="mobile-navigation"
     onClick={() => setMenuOpen((open) => !open)}
    >
     <span /><span /><span />
    </button>
    <Link href="/" className="brand-lockup" aria-label="د. عبدالله - الصفحة الرئيسية" onClick={closeMenu}>
     <img src="/ae-horizontal.svg" alt="منصة الدكتور عبدالله لتعليم الإنجليزية" className="brand-logo" />
    </Link>
    <nav className="header-actions" aria-label="التنقل الرئيسي">
     <Link href="#about" className="nav-link">عن المنصة</Link>
     <Link href="#courses" className="nav-link">الكورسات</Link>
     <Link href="#features" className="nav-link">المميزات</Link>
     <Link href="#learning-path" className="nav-link">المسار التعليمي</Link>
     <Link href="#honor-roll" className="nav-link">لوحة الشرف</Link>
     <Link href="/auth/login" className="nav-link">تسجيل الدخول</Link>
     <Link href="/auth/register" className="small-cta">ابدأ التعلم <span aria-hidden="true">←</span></Link>
    </nav>
    {menuOpen && (
     <nav className="mobile-navigation" id="mobile-navigation" aria-label="قائمة الهاتف">
      {sectionLinks.map((item) => (
       <Link href={item.href} key={item.href} onClick={closeMenu}>{item.label}</Link>
      ))}
      <Link href="/auth/login" onClick={closeMenu}>تسجيل الدخول</Link>
      <Link href="/auth/register" className="mobile-navigation-cta" onClick={closeMenu}>إنشاء حساب والبدء</Link>
     </nav>
    )}
   </header>

   <section className="landing-hero" id="about" aria-labelledby="hero-title">
    <div className="hero-image" aria-hidden="true" />
    <div className="hero-shade" aria-hidden="true" />
    <div className="hero-copy">
     <span className="hero-kicker"><span className="kicker-dot" /> منصة الدكتور عبدالله لتعليم اللغة الإنجليزية</span>
     <h1 id="hero-title">تعلّم الإنجليزية <span>بخطوات واضحة نحو التميّز.</span></h1>
     <p>مع الدكتور عبدالله، تبدأ رحلتك التعليمية من مسارك الدراسي، وتجد محتوى منظماً يساعدك على التعلم والممارسة والتقدم بثقة.</p>
     <div className="hero-actions">
      <Link href="/auth/register" className="primary-button link-button">ابدأ رحلتك التعليمية <span aria-hidden="true">←</span></Link>
      <Link href="#courses" className="secondary-button">استكشف الكورسات</Link>
     </div>
     <div className="hero-signature">
      <span className="signature-line" aria-hidden="true" />
      <span>معك خطوة بخطوة نحو التميز</span>
      <span className="signature-en" dir="ltr">LEARN · PRACTICE · ACHIEVE</span>
     </div>
    </div>
    <div className="hero-brand-stamp"><AeBrandMark variant="light" className="hero-mark" decorative /><span dir="ltr">ENGLISH<br />LEARNING PLATFORM</span></div>
   </section>

   <section className="teacher-section" id="teacher" aria-labelledby="teacher-title">
    <div className="teacher-section-inner">
     <div className="teacher-visual" aria-label="الهوية البصرية لمنصة الدكتور عبدالله">
      <div className="teacher-visual-orbit teacher-visual-orbit-one" aria-hidden="true" />
      <div className="teacher-visual-orbit teacher-visual-orbit-two" aria-hidden="true" />
      <div className="teacher-visual-topline"><span>MEET YOUR TEACHER</span><span className="teacher-live-dot" /></div>
      <div className="teacher-portrait-frame"><Image src="/images/teacher-portrait.jpg" alt="الدكتور عبدالله" width={520} height={650} sizes="(max-width: 640px) 150px, (max-width: 1024px) 200px, 260px" className="teacher-portrait-image" /></div>
      <div className="teacher-visual-caption">
       <span className="teacher-caption-label">ENGLISH EDUCATION</span>
       <strong>د. عبدالله</strong>
       <span>منصة تعليم اللغة الإنجليزية</span>
      </div>
      <span className="teacher-visual-index" aria-hidden="true">01 / 03</span>
     </div>

     <div className="teacher-content">
      <span className="eyebrow teacher-eyebrow" dir="ltr">MEET YOUR TEACHER</span>
      <h2 id="teacher-title">تعلّم الإنجليزية مع <span>الدكتور عبدالله</span></h2>
      <p className="teacher-lead">رحلتك في تعلّم اللغة الإنجليزية تحتاج إلى شرح واضح وخطوات منظمة. هنا تجد مساحة تعليمية تجمع الدروس والمسارات المخصصة لطلاب المرحلة الثانوية في تجربة واحدة.</p>
      <div className="teacher-principles" aria-label="مرتكزات التجربة التعليمية">
       <div className="teacher-principle"><span className="teacher-principle-number">01</span><div><strong>تعلم يناسب مرحلتك</strong><p>مسارات تعليمية للصفوف الأول والثاني والثالث الثانوي.</p></div></div>
       <div className="teacher-principle"><span className="teacher-principle-number">02</span><div><strong>افهم ثم مارس</strong><p>اجمع بين متابعة الدروس وتخصيص وقت للتطبيق والممارسة.</p></div></div>
       <div className="teacher-principle"><span className="teacher-principle-number">03</span><div><strong>تقدم بخطوات واضحة</strong><p>ابدأ من صفك الدراسي وتابع رحلتك التعليمية مرحلة بعد أخرى.</p></div></div>
      </div>
      <div className="teacher-footer">
       <div className="teacher-signature"><span>رحلتك تبدأ بخطوة</span><strong dir="ltr">LEARN · PRACTICE · ACHIEVE</strong></div>
       <Link href="#courses" className="teacher-courses-link">اكتشف الكورسات <span aria-hidden="true">←</span></Link>
      </div>
     </div>
    </div>
   </section>

   <section className="courses-section" id="courses" aria-labelledby="courses-title">
    <div className="section-heading">
     <div><span className="eyebrow" dir="ltr">EXPLORE YOUR COURSES</span><h2 id="courses-title">الكورسات حسب صفك الدراسي</h2></div>
     <p>اختر المرحلة الدراسية المناسبة لك واستكشف المسار التعليمي المخصص لها.</p>
    </div>
    <div className="grade-grid">
     {courses.map((course) => (
      <article className="grade-card course-card" key={course.number}>
       <div className="grade-card-top"><span className="grade-number" dir="ltr">{course.number}</span><span className="grade-label" dir="ltr">{course.english}</span></div>
       <div className="grade-icon" aria-hidden="true"><span dir="ltr">A</span><i /></div>
       <h3>{course.title}</h3>
       <p>{course.description}</p>
       <Link href="/auth/register" className="grade-link">استكشف الكورس <span aria-hidden="true">←</span></Link>
      </article>
     ))}
    </div>
   </section>

   <section className="benefits-section" id="features" aria-labelledby="features-title">
    <div className="features-heading"><span className="eyebrow" dir="ltr">WHY THIS PLATFORM</span><h2 id="features-title">تجربة تعليمية تساعدك على التقدم</h2><p>كل ما تحتاجه لتكون رحلتك في تعلم الإنجليزية أكثر وضوحاً وتنظيماً.</p></div>
    <div className="benefits-grid">
     {features.map((item) => (
      <article className="benefit-item feature-card" key={item.number}>
       <span className="benefit-number" dir="ltr">{item.number}</span>
       <div><h3>{item.title}</h3><p>{item.detail}</p></div>
      </article>
     ))}
    </div>
   </section>

   <section className="learning-path-section" id="learning-path" aria-labelledby="learning-path-title">
    <div className="section-heading">
     <div><span className="eyebrow" dir="ltr">YOUR LEARNING JOURNEY</span><h2 id="learning-path-title">المسار التعليمي</h2></div>
     <p>رحلة واضحة تبدأ باختيار صفك، ثم التعلم والممارسة، وصولاً إلى مواصلة التقدم.</p>
    </div>
    <ol className="learning-steps">
     {learningSteps.map((step) => (
      <li className="learning-step" key={step.number}>
       <span className="learning-step-number" dir="ltr">{step.number}</span>
       <div><h3>{step.title}</h3><p>{step.detail}</p></div>
      </li>
     ))}
    </ol>
   </section>

   <section className="honor-roll-section" id="honor-roll" aria-labelledby="honor-roll-title">
    <div className="honor-roll-heading">
     <span className="eyebrow" dir="ltr">STUDENT ACHIEVEMENTS</span>
     <h2 id="honor-roll-title">لوحة الشرف والمتفوقين</h2>
     <p>نحتفي بالاجتهاد والاستمرارية، ونخصص هذه المساحة لإبراز إنجازات طلاب المنصة.</p>
    </div>
    <div className="honor-roll-empty">
     <span className="honor-roll-star" aria-hidden="true">✦</span>
     <h3>إنجازات طلابنا تستحق أن تُرى</h3>
     <p>ستظهر هنا أسماء الطلاب المتفوقين وترتيبهم عند توفر بيانات الإنجاز المعتمدة.</p>
    </div>
   </section>

   <section className="bottom-cta" id="next-step" aria-label="الخطوة التالية في رحلتك التعليمية">
    <div className="cta-orbit" aria-hidden="true" />
    <div className="cta-copy">
     <span className="eyebrow">YOUR NEXT STEP STARTS HERE</span>
     <h2>بطاقتك الحالية، خطوتك التالية تبدأ من هنا.</h2>
     <p>تابع رحلتك التعليمية، واختر الخطوة القادمة نحو إتقان اللغة الإنجليزية.</p>
    </div>
    <Link href="/auth/register" className="cta-button">تابع رحلتك الآن <span aria-hidden="true">←</span></Link>
    <AeBrandMark variant="dark" className="cta-watermark" decorative />
   </section>

   <footer className="site-footer">
    <div className="footer-brand"><AeBrandMark variant="mono" className="footer-mark" decorative /><strong>منصة الدكتور عبدالله</strong><span>لتعليم اللغة الإنجليزية</span></div>
    <nav className="footer-links" aria-label="روابط الفوتر">
     <Link href="#about">عن المنصة</Link><Link href="#courses">الكورسات</Link><Link href="#features">المميزات</Link><Link href="/auth/login">تسجيل الدخول</Link>
    </nav>
    <div className="footer-bottom"><span>© {new Date().getFullYear()} Dr. Abdallah</span><span>جميع الحقوق محفوظة</span><span dir="ltr">AR / EN</span></div>
   </footer>
  </main>
 );
}
