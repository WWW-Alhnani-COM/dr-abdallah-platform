"use client";
import {useCallback,useEffect,useState} from "react";
import Link from "next/link";
import {AccountSession,getAccountSessions,revokeAccountSession,revokeOtherAccountSessions} from "@/lib/api";
import {useLanguage} from "@/components/i18n/language-provider";
export function SecuritySettings({backHref="/student"}:{backHref?:string}){
 const {t,language}=useLanguage(),[sessions,setSessions]=useState<AccountSession[]>([]),[error,setError]=useState(""),[busy,setBusy]=useState(false);
 const load=useCallback(()=>getAccountSessions().then(setSessions).catch(e=>setError(e.message||t("error"))),[t]);
 useEffect(()=>{void load()},[load]);
 async function revoke(id:string){setBusy(true);setError("");try{const r=await revokeAccountSession(id);if(r.currentSessionRevoked){window.location.assign("/auth/login");return}await load()}catch(e){setError((e as Error).message||t("error"))}finally{setBusy(false)}}
 async function revokeOthers(){setBusy(true);setError("");try{await revokeOtherAccountSessions();await load()}catch(e){setError((e as Error).message||t("error"))}finally{setBusy(false)}}
 return <main className="account-page" dir={language==="ar"?"rtl":"ltr"}><header className="account-page-header"><Link href={backHref} className="account-back">← {backHref==="/admin/dashboard"?(language==="en"?"Doctor dashboard":"لوحة الدكتور"):(language==="en"?"Student dashboard":t("studentArea"))}</Link><span className="account-eyebrow">ACCOUNT SECURITY</span><h1>{t("security")}</h1><p>{t("securityDescription")}</p></header>{error&&<p className="account-alert error">{error}</p>}<section className="account-panel"><div className="account-section-title"><div><h2>{t("sessions")}</h2><p>{sessions.length} active sessions</p></div><button className="account-secondary" disabled={busy||sessions.filter(s=>!s.isCurrent).length===0} onClick={()=>void revokeOthers()}>{t("revokeOthers")}</button></div><div className="account-session-list">{sessions.map(s=><article className="account-session" key={s.id}><div className="account-device-icon">⌘</div><div className="account-session-copy"><strong>{s.deviceLabel}</strong>{s.isCurrent&&<span className="account-current-pill">{t("current")}</span>}<p>{t("createdAt")}: {new Date(s.createdAt).toLocaleString(language)}</p><p>{t("lastActivity")}: {new Date(s.lastActivityAt).toLocaleString(language)}</p></div><button className="account-danger" disabled={busy} onClick={()=>void revoke(s.id)}>{t("revoke")}</button></article>)}{!sessions.length&&<p>{t("noSessions")}</p>}</div></section></main>;
}
