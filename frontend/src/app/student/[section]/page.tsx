"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { useParams, useRouter } from "next/navigation";
import { CurrentUser, getCurrentUser } from "@/lib/api";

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
  const [loading, setLoading] = useState(true);
  const router = useRouter();
  const section = sections[params.section];

  useEffect(() => {
    getCurrentUser().then(setUser).catch(() => router.replace("/auth/login")).finally(() => setLoading(false));
  }, [router]);

  if (loading) return <main className="student-area"><div className="student-area-alert">جارٍ التحقق من الجلسة...</div></main>;
  if (!user) return null;
  if (!section) return <main className="student-area"><div className="student-area-alert"><h1>الصفحة غير موجودة</h1><Link href="/student">العودة إلى لوحة الطالب</Link></div></main>;

  return (
    <main className="student-area" dir="rtl">
      <div className="student-area-inner">
        <header className="student-area-top"><div><span className="student-area-kicker">STUDENT SPACE</span><h1>{section.title}</h1><p>{section.description}</p></div><Link className="secondary-button" href="/student">لوحة الطالب</Link></header>
        <section className="student-area-alert">
          <h2>{section.title}</h2>
          <p>تم تجهيز مسار هذه الصفحة ضمن منطقة الطالب. ربط البيانات والعمليات الخاصة بهذا القسم سيُفعّل مع تنفيذ وحدته الوظيفية في المنصة.</p>
          <Link href="/student">العودة إلى لوحة الطالب</Link>
        </section>
      </div>
    </main>
  );
}
