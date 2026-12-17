import Link from "next/link";

const grades = [
  { number: "01", title: "الصف الأول الثانوي", description: "تأسيس متين وفهم واضح لقواعد ومهارات اللغة الإنجليزية." },
  { number: "02", title: "الصف الثاني الثانوي", description: "تطوير مهاراتك والاستعداد بثقة للاختبارات." },
  { number: "03", title: "الصف الثالث الثانوي", description: "مراجعة مركزة وتدريب يساعدك على تحقيق أفضل نتيجة." },
];

export default function HomePage() {
  return (
    <main className="landing-page">
      <header className="site-header">
        <Link href="/" className="brand-mark"><span className="brand-symbol">DA</span><span>Dr Abdallah</span></Link>
        <nav className="header-actions" aria-label="التنقل الرئيسي">
          <Link href="#grades" className="nav-link">الصفوف الدراسية</Link>
          <Link href="/auth/login" className="nav-link">تسجيل الدخول</Link>
          <Link href="/auth/register" className="small-cta">ابدأ الآن</Link>
        </nav>
      </header>
      <section className="landing-hero">
        <div className="hero-copy">
          <span className="hero-kicker"><span className="kicker-dot" /> تعلم الإنجليزية بخطوات واضحة</span>
          <h1>طوّر مستواك في الإنجليزية، <span>واصنع فرصتك القادمة.</span></h1>
          <p>منصة تعليمية متكاملة لطلاب الثانوية العامة، تجمع المحاضرات والاختبارات والواجبات ومتابعة التقدم في مكان واحد.</p>
          <div className="hero-actions">
            <Link href="/auth/register" className="primary-button link-button">أنشئ حسابك الآن</Link>
            <Link href="#grades" className="secondary-button">اكتشف الصفوف</Link>
          </div>
          <div className="hero-proof"><span>01 — 03</span><span>الصفوف الثانوية</span><i /> <span>AR / EN</span><span>منصة ثنائية اللغة</span></div>
        </div>
        <div className="hero-visual" aria-label="بطاقة تعليمية توضيحية">
          <div className="visual-orbit orbit-one" /><div className="visual-orbit orbit-two" />
          <div className="learning-card">
            <span className="card-label">YOUR LEARNING JOURNEY</span>
            <div className="card-letter">A<span>.</span></div>
            <div className="card-line" /><div className="card-line short" />
            <div className="card-bottom"><span>ENGLISH</span><span>01 / 03</span></div>
          </div>
          <span className="floating-chip chip-top">Learn · Practice · Achieve</span>
          <span className="floating-chip chip-bottom">خطوة كل يوم تصنع فرقاً</span>
        </div>
      </section>
      <section className="grades-section" id="grades">
        <div className="section-heading"><div><span className="eyebrow">مسارك الدراسي</span><h2>اختر صفك وابدأ التقدم</h2></div><p>محتوى منظم يساعدك على التعلم والمتابعة وفق مرحلتك الدراسية.</p></div>
        <div className="grade-grid">
          {grades.map((grade) => (
            <article className="grade-card" key={grade.number}>
              <span className="grade-number">{grade.number}</span>
              <div className="grade-icon">EN</div>
              <h3>{grade.title}</h3>
              <p>{grade.description}</p>
              <Link href="/auth/register" className="grade-link">ابدأ التعلم <span aria-hidden="true">←</span></Link>
            </article>
          ))}
        </div>
      </section>
      <section className="features-strip">
        <div><strong>محاضرات</strong><span>تعلم في أي وقت</span></div>
        <div><strong>اختبارات</strong><span>قِس مستواك باستمرار</span></div>
        <div><strong>متابعة التقدم</strong><span>اعرف إنجازك الدراسي</span></div>
      </section>
      <footer className="site-footer"><span>© {new Date().getFullYear()} Dr Abdallah</span><span>منصة تعليم اللغة الإنجليزية</span></footer>
    </main>
  );
}
