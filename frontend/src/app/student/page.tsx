"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { CurrentUser, getCurrentUser } from "@/lib/api";

const cards = [
  { href: "/student/courses", title: "كورساتي", detail: "تابع الكورسات والدروس والملفات المتاحة لك.", icon: "▤" },
  { href: "/student/assessments", title: "الاختبارات والنتائج", detail: "راجع الاختبارات ومحاولاتك ودرجاتك.", icon: "✓" },
  { href: "/student/homework", title: "الواجبات", detail: "تابع المطلوب منك وتسليماتك وملاحظات التصحيح.", icon: "✎" },
  { href: "/student/subscriptions", title: "الاشتراكات والمدفوعات", detail: "تابع مشترياتك وحالة الاشتراكات.", icon: "◈" },
  { href: "/student/achievements", title: "الإنجازات", detail: "استعرض الشارات والإنجازات التعليمية.", icon: "✦" },
  { href: "/student/notifications", title: "الإشعارات", detail: "تابع التنبيهات والإعلانات الجديدة.", icon: "♧" },
  { href: "/student/support", title: "الدعم الفني", detail: "أنشئ تذكرة دعم وتابع الردود.", icon: "?", },
  { href: "/student/account", title: "الملف الشخصي", detail: "راجع بياناتك الشخصية وإعدادات الحساب.", icon: "◎" },
  { href: "/student/security", title: "الأمان والجلسات", detail: "إدارة أمان الحساب والجلسات.", icon: "⌑" },
];

export default function StudentDashboardPage() {
  const [user, setUser] = useState<CurrentUser | null>(null);
  const [loading, setLoading] = useState(true);
  const router = useRouter();

  useEffect(() => {
    getCurrentUser().then(setUser).catch(() => router.replace("/auth/login")).finally(() => setLoading(false));
  }, [router]);

  if (loading) return <main className="student-area"><div className="student-area-alert">جارٍ تحميل حسابك...</div></main>;
  if (!user) return null;

  return (
    <main className="student-area" dir="rtl">
      <div className="student-area-inner">
        <header className="student-area-top">
          <div><span className="student-area-kicker">STUDENT SPACE</span><h1>مرحباً، {user.fullName || "بك"} </h1><p>هذه مساحتك لمتابعة رحلتك التعليمية وإدارة حسابك.</p></div>
          <Link className="secondary-button" href="/">العودة إلى المنصة</Link>
        </header>
        <section className="student-area-grid" aria-label="أقسام حساب الطالب">
          {cards.map((card) => <Link className="student-area-card" href={card.href} key={card.href}><strong>{card.title}</strong><span>{card.detail}</span><i aria-hidden="true">{card.icon}</i></Link>)}
        </section>
      </div>
    </main>
  );
}
