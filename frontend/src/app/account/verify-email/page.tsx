"use client";
import {useEffect,useState} from "react";
import Link from "next/link";
import {useSearchParams} from "next/navigation";
import {verifyAccountEmailChange} from "@/lib/api";
import {useLanguage} from "@/components/i18n/language-provider";
export default function VerifyEmailPage(){
 const params=useSearchParams(),{language}=useLanguage(),[message,setMessage]=useState(""),[error,setError]=useState("");
 useEffect(()=>{const token=params.get("token");if(!token){setError("Verification link is missing.");return}verifyAccountEmailChange(token).then(r=>setMessage(r.message)).catch(e=>setError(e.message||"This verification link is invalid or expired."))},[params]);
 return <main className="account-page account-verify" dir={language==="ar"?"rtl":"ltr"}><section className="account-panel"><span className="account-eyebrow">EMAIL VERIFICATION</span><h1>Verify your new email</h1>{!message&&!error&&<p>Verifying your email address…</p>}{message&&<p className="account-alert success">{message}</p>}{error&&<p className="account-alert error">{error}</p>}<Link className="account-primary account-inline-link" href="/student/account">Return to account settings</Link></section></main>;
}
