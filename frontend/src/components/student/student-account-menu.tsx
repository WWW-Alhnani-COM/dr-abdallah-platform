"use client";

import { useEffect, useRef, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { CurrentUser, getCurrentUser, logoutStudent, getApiAssetUrl } from "@/lib/api";
import { useLanguage } from "@/components/i18n/language-provider";


function initials(name: string | null | undefined) {
  const parts = (name ?? "").trim().split(/\s+/).filter(Boolean);
  if (!parts.length) return "ط";
  return parts.length === 1 ? parts[0].slice(0, 1) : `${parts[0].slice(0, 1)}${parts[parts.length - 1].slice(0, 1)}`;
}

export function StudentAccountMenu() {
  const { language } = useLanguage();
  const en = language === "en";
  const links = (en: boolean) => [
    { href: "/student", label: en ? "Dashboard" : "لوحة الطالب", icon: "⌂" },
    { href: "/student/courses", label: en ? "My courses" : "كورساتي", icon: "▤" },
    { href: "/student/assessments", label: en ? "Assessments & results" : "الاختبارات والنتائج", icon: "✓" },
    { href: "/student/homework", label: en ? "Homework" : "الواجبات", icon: "✎" },
    { href: "/student/subscriptions", label: en ? "Subscriptions & payments" : "الاشتراكات والمدفوعات", icon: "◈" },
    { href: "/student/achievements", label: en ? "Achievements" : "إنجازاتي", icon: "✦" },
    { href: "/student/notifications", label: en ? "Notifications" : "الإشعارات", icon: "♧" },
    { href: "/student/support", label: en ? "Support" : "الدعم الفني", icon: "?" },
    { href: "/student/account", label: en ? "Profile" : "الملف الشخصي", icon: "◎" },
    { href: "/student/security", label: en ? "Security & sessions" : "الأمان والجلسات", icon: "⌑" },
  ];
  const [user, setUser] = useState<CurrentUser | null>(null);
  const [checked, setChecked] = useState(false);
  const [open, setOpen] = useState(false);
  const [busy, setBusy] = useState(false);
  const rootRef = useRef<HTMLDivElement>(null);
  const router = useRouter();

  useEffect(() => {
    let active = true;
    getCurrentUser()
      .then((current) => { if (active) setUser(current); })
      .catch(() => { if (active) setUser(null); })
      .finally(() => { if (active) setChecked(true); });
    return () => { active = false; };
  }, []);

  useEffect(() => {
    function closeOnOutside(event: MouseEvent) {
      if (rootRef.current && !rootRef.current.contains(event.target as Node)) setOpen(false);
    }
    function closeOnEscape(event: KeyboardEvent) {
      if (event.key === "Escape") setOpen(false);
    }
    document.addEventListener("mousedown", closeOnOutside);
    document.addEventListener("keydown", closeOnEscape);
    return () => {
      document.removeEventListener("mousedown", closeOnOutside);
      document.removeEventListener("keydown", closeOnEscape);
    };
  }, []);

  async function signOut() {
    setBusy(true);
    try {
      await logoutStudent();
      setUser(null);
      setOpen(false);
      router.refresh();
      router.push("/");
    } catch {
      setBusy(false);
    }
  }

  if (!checked) return <span className="student-account-loading" aria-hidden="true" />;
  if (!user) return <Link href="/auth/register" className="small-cta">{en ? "Start learning" : "ابدأ التعلم"} <span aria-hidden="true">{en ? "→" : "←"}</span></Link>;

  return (
    <div className="student-account" ref={rootRef}>
      <button type="button" className="student-account-trigger" aria-haspopup="menu" aria-expanded={open} onClick={() => setOpen((value) => !value)}>
        <span className="student-account-avatar" aria-hidden="true"><img src={getApiAssetUrl("/api/v1/account/avatar")} alt="" onError={(event) => { event.currentTarget.style.display = "none"; }} />{initials(user.fullName)}</span>
        <span className="student-account-name">{user.fullName || (en ? "Student account" : "حساب الطالب")}</span>
        <span className="student-account-chevron" aria-hidden="true">⌄</span>
      </button>
      {open && (
        <div className="student-account-menu" role="menu">
          <div className="student-account-menu-head">
            <span className="student-account-avatar"><img src={getApiAssetUrl("/api/v1/account/avatar")} alt="" onError={(event) => { event.currentTarget.style.display = "none"; }} />{initials(user.fullName)}</span>
            <span><strong>{user.fullName || "حساب الطالب"}</strong><small>{user.email}</small></span>
          </div>
          {links(en).map((item) => <Link role="menuitem" href={item.href} key={item.href} onClick={() => setOpen(false)}><span aria-hidden="true">{item.icon}</span>{item.label}</Link>)}
          <button type="button" role="menuitem" className="student-signout" disabled={busy} onClick={signOut}>{busy ? (en ? "Signing out..." : "جارٍ تسجيل الخروج...") : (en ? "Sign out" : "تسجيل الخروج")}</button>
        </div>
      )}
    </div>
  );
}
