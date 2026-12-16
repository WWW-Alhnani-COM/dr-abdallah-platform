"use client";

import { useState } from "react";
import Link from "next/link";
import Image from "next/image";
import { AeBrandMark } from "@/components/brand/ae-brand-mark";
import { StudentAccountMenu } from "@/components/student/student-account-menu";
import { useLanguage } from "@/components/i18n/language-provider";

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
 const { language } = useLanguage();
 const en = language === "en";
 const localizedCourses = en ? [
  {number:"10",title:"First Secondary",english:"GRADE TEN",description:"Build a strong foundation in English vocabulary, grammar and language skills."},
  {number:"11",title:"Second Secondary",english:"GRADE ELEVEN",description:"Develop your language skills and deepen your understanding step by step."},
  {number:"12",title:"Third Secondary",english:"GRADE TWELVE",description:"Organize your revision and prepare confidently for your final school year."}
 ] : courses;
 const localizedFeatures = en ? [
  {number:"01",title:"Clear, structured lessons",detail:"Organized learning content that helps you understand and follow each lesson."},
  {number:"02",title:"Learning for your grade",detail:"Dedicated learning paths for the first, second and third secondary grades."},
  {number:"03",title:"Practice and apply",detail:"Make regular practice part of your English learning journey."},
  {number:"04",title:"A connected learning journey",detail:"Move through each learning stage with clear steps and goals."}
 ] : features;
 const localizedSectionLinks = en ? [
  {href:"#about",label:"About the teacher and platform"},{href:"#courses",label:"Courses"},{href:"#features",label:"Platform features"},{href:"#learning-path",label:"Learning path"},{href:"#honor-roll",label:"Honor roll"}
 ] : sectionLinks;
 const localizedSteps = en ? [
  {number:"01",title:"Choose your grade",detail:"Start with the learning path for your school year."},
  {number:"02",title:"Explore the course",detail:"Review the learning content and your study plan."},
  {number:"03",title:"Learn and practice",detail:"Follow lessons and set aside time for regular practice."},
  {number:"04",title:"Keep progressing",detail:"Stay consistent and let every step bring you closer to your goal."}
 ] : learningSteps;

 const closeMenu = () => setMenuOpen(false);

 return (
  <main className="landing-page" dir={en ? "ltr" : "rtl"}>
   <header className="site-header">
    <button
     className="mobile-menu-toggle"
     type="button"
     aria-label={menuOpen ? (en ? "Close menu" : "إغلاق القائمة") : (en ? "Open menu" : "فتح القائمة")}
     aria-expanded={menuOpen}
     aria-controls="mobile-navigation"
     onClick={() => setMenuOpen((open) => !open)}
    >
     <span /><span /><span />
    </button>
    <Link href="/" className="brand-lockup" aria-label="د. عبدالله - الصفحة الرئيسية" onClick={closeMenu}>
     <img src="/ae-horizontal.svg" alt="منصة الدكتور عبدالله لتعليم الإنجليزية" className="brand-logo" />
    </Link>
    <nav className="header-actions" aria-label={en ? "Main navigation" : "التنقل الرئيسي"}>
     <Link href="#about" className="nav-link">{en ? "About" : "عن المنصة"}</Link>
     <Link href="#courses" className="nav-link">{en ? "Courses" : "الكورسات"}</Link>
     <Link href="#features" className="nav-link">{en ? "Features" : "المميزات"}</Link>
     <Link href="#learning-path" className="nav-link">{en ? "Learning path" : "المسار التعليمي"}</Link>
     <Link href="#honor-roll" className="nav-link">{en ? "Honor roll" : "لوحة الشرف"}</Link>
     <StudentAccountMenu />
    </nav>
    {menuOpen && (
     <nav className="mobile-navigation" id="mobile-navigation" aria-label="قائمة الهاتف">
      {localizedSectionLinks.map((item) => (
       <Link href={item.href} key={item.href} onClick={closeMenu}>{item.label}</Link>
      ))}
      <StudentAccountMenu />
     </nav>
    )}
   </header>

   <section className="landing-hero" id="about" aria-labelledby="hero-title">
    <div className="hero-image" aria-hidden="true" />
    <div className="hero-shade" aria-hidden="true" />
    <div className="hero-copy">
     <span className="hero-kicker"><span className="kicker-dot" /> {en ? "Dr. Abdallah English Learning Platform" : "منصة الدكتور عبدالله لتعليم اللغة الإنجليزية"}</span>
     <h1 id="hero-title">{en ? "Learn English" : "تعلّم الإنجليزية"} <span>{en ? "with clear steps towards excellence." : "بخطوات واضحة نحو التميّز."}</span></h1>
     <p>{en ? "With Dr. Abdallah, your learning journey starts with your school grade and a structured experience that supports learning, practice and confident progress." : "مع الدكتور عبدالله، تبدأ رحلتك التعليمية من مسارك الدراسي، وتجد محتوى منظماً يساعدك على التعلم والممارسة والتقدم بثقة."}</p>
     <div className="hero-actions">
      <Link href="/auth/register" className="primary-button link-button">{en ? "Start learning" : "ابدأ رحلتك التعليمية"} <span aria-hidden="true">←</span></Link>
      <Link href="#courses" className="secondary-button">{en ? "Explore courses" : "استكشف الكورسات"}</Link>
     </div>
     <div className="hero-signature">
      <span className="signature-line" aria-hidden="true" />
      <span>{en ? "One step at a time towards excellence" : "معك خطوة بخطوة نحو التميز"}</span>
      <span className="signature-en" dir="ltr">LEARN · PRACTICE · ACHIEVE</span>
     </div>
    </div>
    <div className="hero-brand-stamp"><AeBrandMark variant="light" className="hero-mark" decorative /><span dir="ltr">ENGLISH<br />LEARNING PLATFORM</span></div>
   </section>

   <section className="teacher-section" id="teacher" aria-labelledby="teacher-title">
    <div className="teacher-section-inner">
     <div className="teacher-visual" aria-label={en ? "Dr. Abdallah platform visual identity" : "الهوية البصرية لمنصة الدكتور عبدالله"}>
      <div className="teacher-visual-orbit teacher-visual-orbit-one" aria-hidden="true" />
      <div className="teacher-visual-orbit teacher-visual-orbit-two" aria-hidden="true" />
      <div className="teacher-visual-topline"><span>MEET YOUR TEACHER</span><span className="teacher-live-dot" /></div>
      <div className="teacher-portrait-frame"><Image src="/images/teacher-portrait.jpg" alt={en ? "Dr. Abdallah" : "الدكتور عبدالله"} width={520} height={650} sizes="(max-width: 640px) 150px, (max-width: 1024px) 200px, 260px" className="teacher-portrait-image" /></div>
      <div className="teacher-visual-caption">
       <span className="teacher-caption-label">ENGLISH EDUCATION</span>
       <strong>{en ? "Dr. Abdallah" : "د. عبدالله"}</strong>
       <span>{en ? "English learning platform" : "منصة تعليم اللغة الإنجليزية"}</span>
      </div>
      <span className="teacher-visual-index" aria-hidden="true">01 / 03</span>
     </div>

     <div className="teacher-content">
      <span className="eyebrow teacher-eyebrow" dir="ltr">MEET YOUR TEACHER</span>
      <h2 id="teacher-title">{en ? "Learn English with " : "تعلّم الإنجليزية مع "}<span>{en ? "Dr. Abdallah" : "الدكتور عبدالله"}</span></h2>
      <p className="teacher-lead">{en ? "Your English learning journey needs clear explanations and organized steps. This learning space brings together lessons and paths designed for secondary school students." : "رحلتك في تعلّم اللغة الإنجليزية تحتاج إلى شرح واضح وخطوات منظمة. هنا تجد مساحة تعليمية تجمع الدروس والمسارات المخصصة لطلاب المرحلة الثانوية في تجربة واحدة."}</p>
      <div className="teacher-principles" aria-label={en ? "Learning experience principles" : "مرتكزات التجربة التعليمية"}>
       <div className="teacher-principle"><span className="teacher-principle-number">01</span><div><strong>{en ? "Learning for your grade" : "تعلم يناسب مرحلتك"}</strong><p>{en ? "Dedicated paths for the first, second and third secondary grades." : "مسارات تعليمية للصفوف الأول والثاني والثالث الثانوي."}</p></div></div>
       <div className="teacher-principle"><span className="teacher-principle-number">02</span><div><strong>{en ? "Understand, then practice" : "افهم ثم مارس"}</strong><p>{en ? "Combine lesson viewing with time for practice and application." : "اجمع بين متابعة الدروس وتخصيص وقت للتطبيق والممارسة."}</p></div></div>
       <div className="teacher-principle"><span className="teacher-principle-number">03</span><div><strong>{en ? "Progress with clear steps" : "تقدم بخطوات واضحة"}</strong><p>{en ? "Start with your grade and follow your learning journey one stage at a time." : "ابدأ من صفك الدراسي وتابع رحلتك التعليمية مرحلة بعد أخرى."}</p></div></div>
      </div>
      <div className="teacher-footer">
       <div className="teacher-signature"><span>{en ? "Your journey starts with one step" : "رحلتك تبدأ بخطوة"}</span><strong dir="ltr">LEARN · PRACTICE · ACHIEVE</strong></div>
       <Link href="#courses" className="teacher-courses-link">{en ? "Explore courses" : "اكتشف الكورسات"} <span aria-hidden="true">{en ? "→" : "←"}</span></Link>
      </div>
     </div>
    </div>
   </section>

   <section className="courses-section" id="courses" aria-labelledby="courses-title">
    <div className="section-heading">
     <div><span className="eyebrow" dir="ltr">EXPLORE YOUR COURSES</span><h2 id="courses-title">{en ? "Courses by school grade" : "الكورسات حسب صفك الدراسي"}</h2></div>
     <p>{en ? "Choose your school grade and explore its dedicated learning path." : "اختر المرحلة الدراسية المناسبة لك واستكشف المسار التعليمي المخصص لها."}</p>
    </div>
    <div className="grade-grid">
     {localizedCourses.map((course) => (
      <article className="grade-card course-card" key={course.number}>
       <div className="grade-card-top"><span className="grade-number" dir="ltr">{course.number}</span><span className="grade-label" dir="ltr">{course.english}</span></div>
       <div className="grade-icon" aria-hidden="true"><span dir="ltr">A</span><i /></div>
       <h3>{course.title}</h3>
       <p>{course.description}</p>
       <Link href="/courses" className="grade-link">{en ? "Explore course" : "استكشف الكورس"} <span aria-hidden="true">{en ? "→" : "←"}</span></Link>
      </article>
     ))}
    </div>
   </section>

   <section className="benefits-section" id="features" aria-labelledby="features-title">
    <div className="features-heading"><span className="eyebrow" dir="ltr">WHY THIS PLATFORM</span><h2 id="features-title">{en ? "A learning experience built for progress" : "تجربة تعليمية تساعدك على التقدم"}</h2><p>{en ? "Everything you need to make your English learning journey clearer and more organized." : "كل ما تحتاجه لتكون رحلتك في تعلم الإنجليزية أكثر وضوحاً وتنظيماً."}</p></div>
    <div className="benefits-grid">
     {localizedFeatures.map((item) => (
      <article className="benefit-item feature-card" key={item.number}>
       <span className="benefit-number" dir="ltr">{item.number}</span>
       <div><h3>{item.title}</h3><p>{item.detail}</p></div>
      </article>
     ))}
    </div>
   </section>

   <section className="learning-path-section" id="learning-path" aria-labelledby="learning-path-title">
    <div className="section-heading">
     <div><span className="eyebrow" dir="ltr">YOUR LEARNING JOURNEY</span><h2 id="learning-path-title">{en ? "Your learning path" : "المسار التعليمي"}</h2></div>
     <p>{en ? "A clear journey that starts with your grade, then learning and practice, and continues with steady progress." : "رحلة واضحة تبدأ باختيار صفك، ثم التعلم والممارسة، وصولاً إلى مواصلة التقدم."}</p>
    </div>
    <ol className="learning-steps">
     {localizedSteps.map((step) => (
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
     <h2 id="honor-roll-title">{en ? "Honor roll and top students" : "لوحة الشرف والمتفوقين"}</h2>
     <p>{en ? "We celebrate dedication and consistency, and highlight the achievements of our students here." : "نحتفي بالاجتهاد والاستمرارية، ونخصص هذه المساحة لإبراز إنجازات طلاب المنصة."}</p>
    </div>
    <div className="honor-roll-empty">
     <span className="honor-roll-star" aria-hidden="true">✦</span>
     <h3>{en ? "Our students’ achievements deserve to be seen" : "إنجازات طلابنا تستحق أن تُرى"}</h3>
     <p>{en ? "Top students and their rankings will appear here when verified achievement data is available." : "ستظهر هنا أسماء الطلاب المتفوقين وترتيبهم عند توفر بيانات الإنجاز المعتمدة."}</p>
    </div>
   </section>

   <section className="bottom-cta" id="next-step" aria-label={en ? "The next step in your learning journey" : "الخطوة التالية في رحلتك التعليمية"}>
    <div className="cta-orbit" aria-hidden="true" />
    <div className="cta-copy">
     <span className="eyebrow">YOUR NEXT STEP STARTS HERE</span>
     <h2>{en ? "Your next step starts here." : "بطاقتك الحالية، خطوتك التالية تبدأ من هنا."}</h2>
     <p>{en ? "Continue your learning journey and choose your next step towards English proficiency." : "تابع رحلتك التعليمية، واختر الخطوة القادمة نحو إتقان اللغة الإنجليزية."}</p>
    </div>
    <Link href="/auth/register" className="cta-button">{en ? "Continue learning" : "تابع رحلتك الآن"} <span aria-hidden="true">{en ? "→" : "←"}</span></Link>
    <AeBrandMark variant="dark" className="cta-watermark" decorative />
   </section>

   <footer className="site-footer">
    <div className="footer-brand"><AeBrandMark variant="mono" className="footer-mark" decorative /><strong>{en ? "Dr. Abdallah Platform" : "منصة الدكتور عبدالله"}</strong><span>{en ? "English learning" : "لتعليم اللغة الإنجليزية"}</span></div>
    <nav className="footer-links" aria-label={en ? "Footer links" : "روابط الفوتر"}>
     <Link href="#about">{en ? "About" : "عن المنصة"}</Link><Link href="#courses">{en ? "Courses" : "الكورسات"}</Link><Link href="#features">{en ? "Features" : "المميزات"}</Link><Link href="/auth/login">{en ? "Sign in" : "تسجيل الدخول"}</Link>
    </nav>
    <div className="footer-bottom"><span>© {new Date().getFullYear()} Dr. Abdallah</span><span>{en ? "All rights reserved" : "جميع الحقوق محفوظة"}</span><span dir="ltr">AR / EN</span></div>
   </footer>
  </main>
 );
}
