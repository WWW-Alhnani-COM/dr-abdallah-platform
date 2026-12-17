"use client";
import {createContext,useCallback,useContext,useEffect,useMemo,useState,ReactNode} from "react";
import {apiRequest} from "@/lib/api";

export type Language="ar"|"en";
const messages:Record<Language,Record<string,string>>={
 ar:{
  language:"اللغة",arabic:"العربية",english:"English",save:"حفظ التغييرات",cancel:"إلغاء",loading:"جارٍ التحميل...",
  account:"الحساب",profile:"الملف الشخصي",security:"الأمان والجلسات",email:"البريد الإلكتروني",currentEmail:"البريد الحالي",
  newEmail:"البريد الجديد",verifyEmail:"تحقق من البريد",name:"الاسم الكامل",phone:"رقم الهاتف",birthDate:"تاريخ الميلاد",
  governorate:"المحافظة",avatar:"الصورة الشخصية",uploadAvatar:"رفع صورة",removeAvatar:"حذف الصورة",
  sessions:"الجلسات والأجهزة",revoke:"إنهاء الجلسة",revokeOthers:"إنهاء جميع الجلسات الأخرى",
  activeSession:"هذا الجهاز",lastActivity:"آخر نشاط",createdAt:"تاريخ تسجيل الدخول",emailPending:"بانتظار التحقق من البريد الجديد",
  saved:"تم حفظ التغييرات.",error:"تعذر إكمال العملية.",home:"الرئيسية",studentArea:"مساحتي التعليمية",
  dashboard:"لوحة التحكم",courses:"الكورسات",support:"الدعم الفني",signOut:"تسجيل الخروج",
  profileDescription:"حدّث بياناتك الشخصية وإعدادات حسابك.",securityDescription:"راجع الأجهزة التي سجلت الدخول منها وأنهِ الجلسات غير المعروفة.",
  emailDescription:"لن يتغير بريد حسابك الحالي إلا بعد التحقق من البريد الجديد.",languageDescription:"اختر لغة عرض المنصة. يتم حفظ اختيارك في حسابك وعلى هذا الجهاز.",
  noSessions:"لا توجد جلسات نشطة أخرى.",current:"الحالية",confirmRemove:"هل تريد حذف الصورة الشخصية؟",
  emailSent:"أرسلنا رابط تحقق إلى بريدك الجديد. سيظل بريدك الحالي فعالاً حتى إتمام التحقق."
 },
 en:{
  language:"Language",arabic:"العربية",english:"English",save:"Save changes",cancel:"Cancel",loading:"Loading...",
  account:"Account",profile:"Profile",security:"Security & sessions",email:"Email address",currentEmail:"Current email",
  newEmail:"New email",verifyEmail:"Verify email",name:"Full name",phone:"Phone number",birthDate:"Date of birth",
  governorate:"Governorate",avatar:"Profile picture",uploadAvatar:"Upload picture",removeAvatar:"Remove picture",
  sessions:"Sessions & devices",revoke:"Revoke session",revokeOthers:"Sign out other sessions",
  activeSession:"This device",lastActivity:"Last activity",createdAt:"Signed in",emailPending:"New email awaiting verification",
  saved:"Changes saved.",error:"The operation could not be completed.",home:"Home",studentArea:"Learning space",
  dashboard:"Dashboard",courses:"Courses",support:"Support",signOut:"Sign out",
  profileDescription:"Manage your personal details and account preferences.",securityDescription:"Review signed-in devices and revoke sessions you do not recognize.",
  emailDescription:"Your current email remains active until the new address is verified.",languageDescription:"Choose the platform display language. Your choice is saved to your account and this device.",
  noSessions:"No other active sessions.",current:"Current",confirmRemove:"Remove your profile picture?",
  emailSent:"A verification link was sent to your new address. Your current email remains active until verification."
 }
};
type ContextValue={language:Language;dir:"rtl"|"ltr";t:(key:string)=>string;setLanguage:(language:Language)=>Promise<void>};
const Context=createContext<ContextValue|null>(null);
export function LanguageProvider({children}:{children:ReactNode}){
 const [language,setValue]=useState<Language>("ar");
 useEffect(()=>{
  apiRequest<{language:Language}>("/api/v1/auth/me").then(x=>{
   if(x.language==="en"||x.language==="ar"){setValue(x.language);localStorage.setItem("dr-language",x.language)}
  }).catch(()=>{
   const saved=localStorage.getItem("dr-language");
   if(saved==="ar"||saved==="en")setValue(saved);
  });
 },[]);
 useEffect(()=>{document.documentElement.lang=language;document.documentElement.dir=language==="ar"?"rtl":"ltr";document.body.dataset.language=language;},[language]);
 const setLanguage=useCallback(async(next:Language)=>{
  setValue(next);localStorage.setItem("dr-language",next);
  try{await apiRequest("/api/v1/account/language",{method:"PUT",body:JSON.stringify({language:next})})}catch{/* anonymous visitors retain a local preference */}
 },[]);
 const value=useMemo<ContextValue>(()=>({language,dir:language==="ar"?"rtl":"ltr",t:(key:string)=>messages[language][key]??key,setLanguage}),[language,setLanguage]);
 return <Context.Provider value={value}>{children}</Context.Provider>;
}
export function useLanguage(){const value=useContext(Context);if(!value)throw new Error("useLanguage must be used within LanguageProvider");return value;}
