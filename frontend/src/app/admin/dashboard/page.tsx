"use client";
import {useEffect,useState} from "react";
import Link from "next/link";
import {getAdminOverview,AdminOverview} from "@/lib/admin-management";
const cards:[keyof AdminOverview,string,string][]=[
["totalStudents","إجمالي الطلاب",""],["newStudents","تسجيلات الفترة",""],["activeStudents","طلاب نشطون",""],["activeEnrollments","الاشتراكات التعليمية",""],
["publishedCourses","الكورسات المنشورة",""],["publishedLessons","الدروس المنشورة",""],["completedLessonRecords","الدروس المكتملة",""],["averageQuizScore","متوسط الاختبارات","%"],
["pendingQuizGrading","اختبارات بانتظار التصحيح",""],["pendingHomeworkGrading","واجبات بانتظار المراجعة",""],["pendingPayments","طلبات دفع معلقة",""],["openSupportTickets","تذاكر دعم مفتوحة",""],
["activeSubscriptions","اشتراكات نشطة",""],["awardedBadges","شارات ممنوحة",""],["quizAttempts","محاولات اختبارات",""]
];
export default function DoctorDashboard(){
 const [data,setData]=useState<AdminOverview|null>(null),[days,setDays]=useState(30),[error,setError]=useState(""),[loading,setLoading]=useState(true);
 useEffect(()=>{let alive=true;setLoading(true);getAdminOverview(days).then(x=>{if(alive)setData(x)}).catch(e=>{if(alive)setError(e.message||"تعذر تحميل المؤشرات.")}).finally(()=>{if(alive)setLoading(false)});return()=>{alive=false}},[days]);
 return <main className="doctor-admin" dir="rtl"><header className="doctor-admin-header"><Link href="/" className="doctor-admin-brand"><img src="/ae-horizontal.svg" alt="منصة الدكتور عبدالله"/></Link><div><span dir="ltr">DOCTOR CONTROL CENTER</span><h1>لوحة الدكتور</h1><p>ملخص تشغيلي وتعليمي مبني على بيانات المنصة الفعلية.</p></div><nav className="doctor-admin-header-links"><Link className="secondary-button" href="/admin/students">إدارة الطلاب</Link><Link className="secondary-button" href="/admin/reports">التقارير</Link><Link className="secondary-button" href="/admin/audit">سجل التدقيق</Link><Link className="secondary-button" href="/admin">إدارة الكورسات</Link></nav></header><div className="doctor-admin-content">
 <div className="mb-5 flex flex-wrap items-center justify-between gap-3"><div><h2 className="text-xl font-bold">نظرة عامة</h2><p className="text-sm text-slate-500">تتحدث الأرقام عند إعادة تحميل الصفحة.</p></div><select aria-label="الفترة الزمنية" value={days} onChange={e=>setDays(Number(e.target.value))} className="rounded-xl border border-slate-200 bg-white px-4 py-2"><option value={7}>آخر 7 أيام</option><option value={30}>آخر 30 يوماً</option><option value={90}>آخر 90 يوماً</option></select></div>
 {error&&<p className="doctor-admin-alert" role="alert">{error}</p>}{loading&&!data?<p>جارٍ تحميل المؤشرات...</p>:null}
 <section className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">{cards.map(([key,label,suffix])=><article key={key} className="doctor-admin-panel"><p className="text-sm text-slate-500">{label}</p><strong className="mt-3 block text-3xl font-bold text-cyan-700">{data?(data[key]??0).toLocaleString("ar"):"—"}{suffix}</strong></article>)}</section>
 <section className="doctor-admin-panel mt-5"><h2 className="text-lg font-bold">مسارات الإدارة</h2><div className="mt-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-4">{[{href:"/admin/students",title:"إدارة الطلاب",desc:"بحث وفلترة وملفات الطلاب"},{href:"/admin/reports",title:"التقارير التعليمية",desc:"التقدم والمشاهدة والإكمال"},{href:"/admin/audit",title:"سجل التدقيق",desc:"تتبع أحداث وإجراءات المنصة"},{href:"/admin/achievements",title:"الإنجازات",desc:"الشارات ولوحة الشرف"}].map(x=><Link key={x.href} href={x.href} className="rounded-2xl border border-slate-200 p-4 transition hover:border-cyan-400 hover:bg-cyan-50"><strong>{x.title}</strong><p className="mt-2 text-sm text-slate-500">{x.desc}</p></Link>)}</div></section>
 </div></main>;
}
