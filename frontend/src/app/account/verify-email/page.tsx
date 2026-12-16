"use client";
import {useEffect,useState} from "react";
import Link from "next/link";
import {verifyAccountEmailChange} from "@/lib/api";
import {useLanguage} from "@/components/i18n/language-provider";
export default function VerifyEmailPage(){
 const {language}=useLanguage();const en=language==="en";
 const [message,setMessage]=useState(""),[error,setError]=useState("");
 useEffect(()=>{const token=new URLSearchParams(window.location.search).get("token");if(!token){setError(en?"Verification token is missing.":"رابط التحقق غير مكتمل.");return}verifyAccountEmailChange(token).then(r=>setMessage(r.message)).catch(e=>setError(e.message||(en?"This verification link is invalid or expired.":"رابط التحقق غير صالح أو منتهي الصلاحية.")))},[en]);
 return <main className="account-page account-verify" dir={en?"ltr":"rtl"}><section className="account-panel"><span className="account-eyebrow">EMAIL VERIFICATION</span><h1>{en?"Verify your new email":"التحقق من البريد الجديد"}</h1>{!message&&!error&&<p>{en?"Verifying your email address...":"جارٍ التحقق من بريدك الإلكتروني..."}</p>}{message&&<p className="account-alert success">{message}</p>}{error&&<p className="account-alert error">{error}</p>}<Link className="account-primary account-inline-link" href="/student/account">{en?"Return to account settings":"العودة إلى إعدادات الحساب"}</Link></section></main>;
}
