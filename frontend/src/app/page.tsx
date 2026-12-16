import Link from "next/link";
import { AeBrandMark } from "@/components/brand/ae-brand-mark";

const grades = [
 { number: "10", title: "الصف الأول الثانوي", english: "GRADE TEN", description: "ابنِ أساساً قوياً في المفردات والقواعد ومهارات اللغة الإنجليزية." },
 { number: "11", title: "الصف الثاني الثانوي", english: "GRADE ELEVEN", description: "طوّر مهاراتك اللغوية وعمّق فهمك واستعد بثقة للمرحلة التالية." },
 { number: "12", title: "الصف الثالث الثانوي", english: "GRADE TWELVE", description: "مراجعة مركزة وتدريب منظم لتحقيق أفضل استعداد للاختبارات." },
];
const benefits = [
 { number: "01", title: "شرح واضح ومنظم", detail: "محتوى مبسط بخطوات مدروسة" },
 { number: "02", title: "تعلم من أي مكان", detail: "محاضراتك متاحة عبر المنصة" },
 { number: "03", title: "اختبر تقدمك", detail: "تدريبات وأسئلة لقياس مستواك" },
 { number: "04", title: "تابع إنجازك", detail: "مسار تعلم مرتب حسب صفك" },
];

export default function HomePage() {
 return <main className="landing-page">
  <header className="site-header">
   <Link href="/" className="brand-lockup" aria-label="د. عبدالله - الصفحة الرئيسية"><img src="/ae-horizontal.svg" alt="Dr. Abdallah English Platform" className="brand-logo" /></Link>
   <nav className="header-actions" aria-label="التنقل الرئيسي">
    <Link href="#grades" className="nav-link">الصفوف الدراسية</Link><Link href="#features" className="nav-link">مميزات المنصة</Link><Link href="/auth/login" className="nav-link">تسجيل الدخول</Link><Link href="/auth/register" className="small-cta">ابدأ التعلم <span aria-hidden="true">←</span></Link>
   </nav>
  </header>
  <section className="landing-hero" aria-labelledby="hero-title">
   <div className="hero-image" aria-hidden="true" /><div className="hero-shade" aria-hidden="true" />
   <div className="hero-copy">
    <span className="hero-kicker"><span className="kicker-dot" /> منصة د. عبدالله لتعليم الإنجليزية</span>
    <h1 id="hero-title">لغتك الإنجليزية، <span>بوابتك لمستقبل أكبر.</span></h1>
    <p>رحلة تعليمية مصممة لطلاب المرحلة الثانوية؛ شرح منظم، وتدريب مستمر، ومتابعة تساعدك على التقدم بثقة في كل درس.</p>
    <div className="hero-actions"><Link href="/auth/register" className="primary-button link-button">ابدأ رحلتك التعليمية <span aria-hidden="true">←</span></Link><Link href="#grades" className="secondary-button">اكتشف صفك الدراسي</Link></div>
    <div className="hero-signature">
     <span className="signature-line" aria-hidden="true" />
     <span>معك خطوة بخطوة نحو التميز</span>
     <span className="signature-en" dir="ltr">LEARN · PRACTICE · ACHIEVE</span>
    </div>
   </div>
   <div className="hero-brand-stamp"><AeBrandMark variant="light" className="hero-mark" decorative /><span dir="ltr">ENGLISH<br/>LEARNING PLATFORM</span></div>
  </section>
  <section className="benefits-section" id="features" aria-label="مميزات المنصة"><div className="benefits-grid">{benefits.map(item => <article className="benefit-item" key={item.number}><span className="benefit-number" dir="ltr">{item.number}</span><div><h2>{item.title}</h2><p>{item.detail}</p></div></article>)}</div></section>
  <section className="grades-section" id="grades">
   <div className="section-heading"><div><span className="eyebrow" dir="ltr">YOUR LEARNING PATH</span><h2>اختر صفك وابدأ التقدم</h2></div><p>محتوى تعليمي مخصص لكل مرحلة من مراحل الثانوية، يساعدك على بناء مهاراتك وتحقيق أهدافك.</p></div>
   <div className="grade-grid">{grades.map(grade => <article className="grade-card" key={grade.number}><div className="grade-card-top"><span className="grade-number" dir="ltr">{grade.number}</span><span className="grade-label" dir="ltr">{grade.english}</span></div><div className="grade-icon" aria-hidden="true"><span dir="ltr">A</span><i /></div><h3>{grade.title}</h3><p>{grade.description}</p><Link href="/auth/register" className="grade-link">ابدأ التعلم <span aria-hidden="true">←</span></Link></article>)}</div>
  </section>
  <section className="bottom-cta" aria-label="ابدأ رحلتك التعليمية"><div className="cta-orbit" aria-hidden="true" /><div className="cta-copy"><span className="eyebrow">YOUR NEXT STEP STARTS HERE</span><h2>كل إنجاز يبدأ بخطوة.</h2><p>ابدأ اليوم، واجعل تعلم الإنجليزية عادة تقودك إلى نتائج أفضل.</p></div><Link href="/auth/register" className="cta-button">أنشئ حسابك الآن <span aria-hidden="true">←</span></Link><AeBrandMark variant="dark" className="cta-watermark" decorative /></section>
  <footer className="site-footer"><span>© {new Date().getFullYear()} Dr. Abdallah</span><span>منصة تعليم اللغة الإنجليزية لطلاب المرحلة الثانوية</span><AeBrandMark variant="mono" className="footer-mark" decorative /><span dir="ltr">AR / EN</span></footer>
 </main>;
}
