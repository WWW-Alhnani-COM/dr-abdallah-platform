"use client";

import { useEffect, useState } from "react";
import Image from "next/image";
import { getScreenPalLessonPlayback } from "@/lib/api";

export function ScreenPalVideoPlayer({ lessonId, title }: { lessonId: string; title: string }) {
  const [embedUrl, setEmbedUrl] = useState("");
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let active = true;
    getScreenPalLessonPlayback(lessonId)
      .then((result) => { if (active) setEmbedUrl(result.embedUrl); })
      .catch((cause: { message?: string }) => {
        if (active) setError(cause.message || "تعذر التحقق من صلاحية مشاهدة المحاضرة.");
      })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [lessonId]);

  return (
    <section className="student-hls-player student-screenpal-player" aria-label={`مشغل فيديو ${title}`}>
      <div className="student-hls-player-top"><strong>{title}</strong></div>
      {loading ? <p>جارٍ التحقق من صلاحية المشاهدة...</p> : null}
      {error ? <p role="alert" className="student-area-alert">{error}</p> : null}
      {embedUrl ? (
        <div style={{ position: "relative", width: "100%", aspectRatio: "16 / 9", overflow: "hidden", borderRadius: 12 }}>
          <iframe
            title={title}
            src={embedUrl}
            loading="lazy"
            allow="fullscreen"
            allowFullScreen
            referrerPolicy="strict-origin-when-cross-origin"
            style={{ position: "absolute", inset: 0, width: "100%", height: "100%", border: 0 }}
          />
          <div
            aria-label="Dr Abdullah platform"
            style={{
              position: "absolute", top: 12, right: 12, zIndex: 2,
              padding: "6px 10px", borderRadius: 8,
              color: "#fff", background: "rgba(10, 28, 48, .82)",
              fontSize: 12, fontWeight: 700, pointerEvents: "none",
            }}
          >
            <Image src="/ae-horizontal.svg" alt="Dr Abdullah" width={120} height={30} style={{ width: 120, height: "auto", display: "block" }} />
          </div>
        </div>
      ) : null}
      <small>يُسجّل إكمال هذه المحاضرة عند ضغط زر «تحديد المحاضرة كمكتملة». هذا الإجراء إقرار من الطالب ولا يثبت تقنياً مدة المشاهدة.</small>
    </section>
  );
}
