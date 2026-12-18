"use client";

import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useEffect, useMemo, useState } from "react";
import { getCurrentUser, logoutStudent, type CurrentUser } from "@/lib/api";
import { useLanguage } from "@/components/i18n/language-provider";
import { LanguageSwitcher } from "@/components/i18n/language-switcher";

type NavItem = { href: string; ar: string; en: string; icon: string };

function getStudentInitials(name: string | null | undefined, fallback: string) {
  const parts = (name ?? "").trim().split(/\s+/).filter(Boolean);
  if (!parts.length) return fallback;
  return parts.length === 1 ? parts[0].slice(0, 1) : `${parts[0].slice(0, 1)}${parts[parts.length - 1].slice(0, 1)}`;
}
const studentLinks: NavItem[] = [
  { href: "/student", ar: "لوحة الطالب", en: "Student dashboard", icon: "⌂" },
  { href: "/student/courses", ar: "كورساتي", en: "My courses", icon: "▤" },
  { href: "/student/assessments", ar: "الاختبارات والنتائج", en: "Assessments & results", icon: "✓" },
  { href: "/student/homework", ar: "الواجبات", en: "Homework", icon: "✎" },
  { href: "/student/subscriptions", ar: "الاشتراكات والمدفوعات", en: "Subscriptions & payments", icon: "◈" },
  { href: "/student/achievements", ar: "إنجازاتي", en: "Achievements", icon: "✦" },
  { href: "/leaderboard", ar: "لوحة الشرف", en: "Honor roll", icon: "☆" },
  { href: "/student/notifications", ar: "الإشعارات", en: "Notifications", icon: "♧" },
  { href: "/student/support", ar: "الدعم الفني", en: "Support", icon: "?" },
  { href: "/student/account", ar: "الملف الشخصي", en: "Profile", icon: "◎" },
  { href: "/student/security", ar: "الأمان والجلسات", en: "Security & sessions", icon: "⌑" },
];
const adminLinks: NavItem[] = [
  { href: "/admin/dashboard", ar: "لوحة التحكم", en: "Overview", icon: "⌂" },
  { href: "/admin", ar: "إدارة الكورسات", en: "Course management", icon: "▤" },
  { href: "/admin/students", ar: "إدارة الطلاب", en: "Students", icon: "♙" },
  { href: "/admin/plans", ar: "الخطط التعليمية", en: "Plans", icon: "◈" },
  { href: "/admin/payments", ar: "المدفوعات", en: "Payments", icon: "＄" },
  { href: "/admin/reports", ar: "التقارير", en: "Reports", icon: "▥" },
  { href: "/admin/achievements", ar: "الإنجازات والشارات", en: "Achievements", icon: "✦" },
  { href: "/admin/notifications", ar: "الإشعارات", en: "Notifications", icon: "♧" },
  { href: "/admin/support", ar: "الدعم الفني", en: "Support", icon: "?" },
  { href: "/admin/audit", ar: "سجل التدقيق", en: "Audit log", icon: "≡" },
  { href: "/admin/account", ar: "حساب الدكتور", en: "Account", icon: "◎" },
  { href: "/admin/security", ar: "الأمان والأجهزة", en: "Security", icon: "⌑" },
];
const publicLinks: NavItem[] = [
  { href: "/", ar: "الرئيسية", en: "Home", icon: "⌂" },
  { href: "/courses", ar: "الكورسات", en: "Courses", icon: "▤" },
  { href: "/#about", ar: "عن الدكتور والمنصة", en: "About", icon: "ⓘ" },
  { href: "/#features", ar: "مميزات المنصة", en: "Features", icon: "✦" },
  { href: "/#learning-path", ar: "المسار التعليمي", en: "Learning path", icon: "⇢" },
  { href: "/leaderboard", ar: "لوحة الشرف", en: "Honor roll", icon: "☆" },
];

function isActive(pathname: string, href: string) {
  if (href === "/") return pathname === "/";
  if (href.startsWith("/#")) return false;
  return pathname === href || pathname.startsWith(href + "/");
}

export function PlatformNavigationShell({ children }: { children: React.ReactNode }) {
  const pathname = usePathname();
  const router = useRouter();
  const { language } = useLanguage();
  const en = language === "en";
  const [user, setUser] = useState<CurrentUser | null>(null);
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [signingOut, setSigningOut] = useState(false);
  const [authChecking, setAuthChecking] = useState(true);
  const [authCheckedPath, setAuthCheckedPath] = useState<string | null>(null);
  const [authError, setAuthError] = useState("");
  const isDoctorLogin = pathname === "/admin-access/login";
  const isAdmin = pathname === "/admin" || pathname.startsWith("/admin/");
  const isStudentWorkspace = pathname.startsWith("/student");
  const workspace = isAdmin || isStudentWorkspace;
  const links = useMemo(() => isAdmin ? adminLinks : isStudentWorkspace ? studentLinks : publicLinks, [isAdmin, isStudentWorkspace]);

  useEffect(() => {
    let mounted = true;
    setAuthError("");
    setAuthChecking(workspace);
    getCurrentUser()
      .then((current) => {
        if (!mounted) return;
        setUser(current);
        const hasDoctorRole = current.roles?.includes("Doctor") ?? false;
        const hasStudentRole = current.roles?.includes("Student") ?? false;

        if (isAdmin && !hasDoctorRole) {
          router.replace(hasStudentRole ? "/student" : "/auth/login");
          return;
        }
        if (isStudentWorkspace && (!hasStudentRole || hasDoctorRole)) {
          router.replace(hasDoctorRole ? "/admin/dashboard" : "/auth/login");
          return;
        }
        setAuthCheckedPath(pathname);
        setAuthChecking(false);
      })
      .catch((cause: { status?: number; message?: string }) => {
        if (!mounted) return;
        setUser(null);
        if (workspace && cause.status === 401) {
          router.replace(isAdmin ? "/admin-access/login" : "/auth/login");
          return;
        }
        if (workspace) {
          setAuthError(cause.message || (en
            ? "Unable to verify your account. Reload to try again."
            : "تعذر التحقق من الحساب. أعد تحميل الصفحة للمحاولة مجدداً."));
          setAuthCheckedPath(pathname);
        }
        setAuthChecking(false);
      });
    return () => { mounted = false; };
  }, [pathname, isAdmin, isStudentWorkspace, workspace, router, en]);

  useEffect(() => {
    setDrawerOpen(false);
  }, [pathname]);

  useEffect(() => {
    if (!drawerOpen) return;
    const onKeyDown = (event: KeyboardEvent) => { if (event.key === "Escape") setDrawerOpen(false); };
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = "hidden";
    document.addEventListener("keydown", onKeyDown);
    return () => {
      document.body.style.overflow = previousOverflow;
      document.removeEventListener("keydown", onKeyDown);
    };
  }, [drawerOpen]);

  async function signOut() {
    setSigningOut(true);
    try {
      await logoutStudent();
      setUser(null);
      setDrawerOpen(false);
      window.location.assign("/");
    } catch {
      setSigningOut(false);
    }
  }

  const brand = <Link href="/" className="platform-shell-brand" aria-label={en ? "Dr. Abdallah platform home" : "العودة إلى منصة الدكتور عبدالله"}>
    <img src="/ae-horizontal.svg" alt={en ? "Dr. Abdallah English Platform" : "منصة الدكتور عبدالله لتعليم اللغة الإنجليزية"} />
  </Link>;

  const navigation = <div className="platform-drawer-inner">
    <div className="platform-drawer-brand">{brand}<span>{isAdmin ? (en ? "DOCTOR WORKSPACE" : "مساحة إدارة الدكتور") : isStudentWorkspace ? (en ? "LEARNING SPACE" : "مساحتك التعليمية") : (en ? "EXPLORE THE PLATFORM" : "استكشف المنصة")}</span></div>
    <nav className="platform-side-links" aria-label={en ? "Main navigation" : "روابط التنقل"}>
      {links.map((item) => <Link key={item.href} href={item.href} aria-current={isActive(pathname, item.href) ? "page" : undefined} className={isActive(pathname, item.href) ? "is-active" : ""}>
        <span className="platform-nav-icon" aria-hidden="true">{item.icon}</span><span>{en ? item.en : item.ar}</span>
      </Link>)}
    </nav>
    <div className="platform-drawer-footer">
      {user ? <div className="platform-user-card"><span className="platform-user-avatar">{getStudentInitials(user.fullName, en ? "S" : "ط")}</span><span className="platform-user-copy"><strong>{user.fullName || (en ? "Account" : "الحساب")}</strong><small>{user.email}</small></span></div> : null}
      {user ? <button type="button" className="platform-signout" onClick={signOut} disabled={signingOut}>{signingOut ? (en ? "Signing out…" : "جارٍ تسجيل الخروج…") : (en ? "Sign out" : "تسجيل الخروج")} <span aria-hidden="true">↪</span></button> : <Link className="platform-signin-link" href="/auth/login">{en ? "Sign in" : "تسجيل الدخول"}</Link>}
    </div>
  </div>;

  if (isDoctorLogin || pathname === "/") return <>{children}</>;

  if (workspace && (authChecking || authCheckedPath !== pathname)) {
    return <main className="student-dashboard-loading" dir={en ? "ltr" : "rtl"} aria-live="polite">
      <div className="student-loading-mark" />
      <p>{en ? "Verifying your access..." : "جارٍ التحقق من صلاحية الوصول..."}</p>
    </main>;
  }

  if (workspace && authError) {
    return <main className="student-area" dir={en ? "ltr" : "rtl"}>
      <div className="student-area-alert" role="alert">
        <p>{authError}</p>
        <button type="button" className="primary-button" onClick={() => window.location.reload()}>
          {en ? "Retry" : "إعادة المحاولة"}
        </button>
      </div>
    </main>;
  }

  return <div className={`platform-shell ${workspace ? "platform-shell-workspace" : "platform-shell-public"} ${isAdmin ? "platform-shell-admin" : ""}`} dir={en ? "ltr" : "rtl"}>
    <header className="platform-global-header">
      <div className="platform-header-start">
        {workspace ? <button type="button" className="platform-menu-trigger" aria-label={drawerOpen ? (en ? "Close menu" : "إغلاق القائمة") : (en ? "Open menu" : "فتح القائمة")} aria-expanded={drawerOpen} aria-controls="platform-navigation-drawer" onClick={() => setDrawerOpen((open) => !open)}><span/><span/><span/></button> : null}
        {brand}
      </div>
      {!workspace ? <nav className="platform-public-desktop-nav" aria-label={en ? "Main navigation" : "التنقل الرئيسي"}>{publicLinks.map((item) => <Link key={item.href} href={item.href}>{en ? item.en : item.ar}</Link>)}</nav> : null}
      <div className="platform-header-end">
        {workspace && user ? <span className="platform-header-greeting">{en ? "Welcome" : "مرحباً"}، {user.fullName || (en ? "Student" : "بك")}</span> : null}
        <LanguageSwitcher />
        {!workspace && !user ? <Link href="/auth/login" className="platform-header-login">{en ? "Sign in" : "تسجيل الدخول"}</Link> : null}
        {!workspace && !user ? <Link href="/auth/register" className="platform-header-cta">{en ? "Start learning" : "ابدأ التعلم"}</Link> : null}
      </div>
    </header>
    {workspace ? <aside className="platform-desktop-sidebar">{navigation}</aside> : null}
    {workspace && drawerOpen ? <div className="platform-drawer-layer" id="platform-navigation-drawer">
      <button type="button" className="platform-drawer-backdrop" aria-label={en ? "Close navigation" : "إغلاق القائمة"} onClick={() => setDrawerOpen(false)} />
      <aside className="platform-mobile-drawer">{navigation}</aside>
    </div> : null}
    <div className="platform-shell-content">{children}</div>
  </div>;
}
