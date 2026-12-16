"use client";

import { useState } from "react";
import { setCoursePricing } from "@/lib/api";

type Props = {
  courseId: string; isPurchasable: boolean;
  priceAmount: number | null; currencyCode: string | null;
  onSaved: () => void;
};

export function AdminCoursePricing({ courseId, isPurchasable, priceAmount, currencyCode, onSaved }: Props) {
  const [enabled, setEnabled] = useState(isPurchasable);
  const [amount, setAmount] = useState(priceAmount?.toString() || "");
  const [currency, setCurrency] = useState(currencyCode || "");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");

  const save = async () => {
    setBusy(true); setError(""); setMessage("");
    try {
      await setCoursePricing(courseId, {
        isPurchasable: enabled,
        priceAmount: amount ? Number(amount) : null,
        currencyCode: currency.trim() ? currency.trim().toUpperCase() : null,
      });
      setMessage(enabled ? "تم حفظ سعر الكورس." : "تم تعطيل شراء الكورس.");
      onSaved();
    } catch (cause) {
      setError((cause as { message?: string }).message || "تعذر حفظ السعر.");
    } finally { setBusy(false); }
  };

  return (
    <div className="doctor-course-pricing">
      <label className="doctor-pricing-toggle"><input type="checkbox" checked={enabled} onChange={(event) => setEnabled(event.target.checked)} /> تفعيل شراء الكورس منفرداً</label>
      {enabled ? <div className="doctor-pricing-fields">
        <label>السعر<input type="number" min="0.01" step="0.01" required value={amount} onChange={(event) => setAmount(event.target.value)} /></label>
        <label>رمز العملة (3 أحرف)<input required maxLength={3} minLength={3} dir="ltr" placeholder="رمز العملة" value={currency} onChange={(event) => setCurrency(event.target.value.toUpperCase())} /></label>
      </div> : null}
      {error ? <small className="doctor-admin-alert">{error}</small> : null}
      {message ? <small className="doctor-admin-success">{message}</small> : null}
      <button type="button" disabled={busy || (enabled && (!amount || Number(amount) <= 0 || !/^[A-Z]{3}$/.test(currency)))} onClick={() => void save()}>{busy ? "جارٍ الحفظ..." : "حفظ إعدادات السعر"}</button>
    </div>
  );
}
