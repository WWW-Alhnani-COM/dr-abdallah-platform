"use client";
import {useLanguage} from "@/components/i18n/language-provider";
export function LanguageSwitcher(){
 const {language,setLanguage}=useLanguage();
 return <div className="global-language-switch" aria-label="Language selector"><button type="button" onClick={()=>void setLanguage("ar")} aria-pressed={language==="ar"}>ع</button><span aria-hidden="true">/</span><button type="button" onClick={()=>void setLanguage("en")} aria-pressed={language==="en"}>EN</button></div>;
}
