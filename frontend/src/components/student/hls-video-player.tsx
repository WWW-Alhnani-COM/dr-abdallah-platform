"use client";

import { useEffect, useRef, useState } from "react";
import Hls from "hls.js";
import { getApiAssetUrl, getLessonPlayback, recordLessonPlaybackProgress } from "@/lib/api";

type Quality = { index: number; height: number; bitrate: number };

export function HlsVideoPlayer({ lessonId, title }: { lessonId: string; title: string }) {
  const videoRef = useRef<HTMLVideoElement | null>(null);
  const hlsRef = useRef<Hls | null>(null);
  const [source, setSource] = useState("");
  const [qualities, setQualities] = useState<Quality[]>([]);
  const [quality, setQuality] = useState("-1");
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let active = true;
    getLessonPlayback(lessonId)
      .then((result) => { if (active) setSource(getApiAssetUrl(result.masterPlaylistUrl)); })
      .catch((cause: { message?: string }) => { if (active) setError(cause.message || "تعذر التحقق من صلاحية مشاهدة الفيديو."); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [lessonId]);

  useEffect(() => {
    const video = videoRef.current;
    if (!video || !source) return;
    if (video.canPlayType("application/vnd.apple.mpegurl")) {
      video.src = source;
      return () => { video.removeAttribute("src"); video.load(); };
    }
    if (!Hls.isSupported()) {
      setError("المتصفح لا يدعم تشغيل HLS. جرّب متصفحاً حديثاً يدعم Media Source Extensions.");
      return;
    }

    const hls = new Hls({
      enableWorker: true,
      xhrSetup: (xhr) => { xhr.withCredentials = true; },
    });
    hlsRef.current = hls;
    hls.loadSource(source);
    hls.attachMedia(video);
    hls.on(Hls.Events.MANIFEST_PARSED, () => {
      setQualities(hls.levels.map((level, index) => ({
        index, height: level.height, bitrate: level.bitrate,
      })).sort((a, b) => a.height - b.height));
    });
    hls.on(Hls.Events.ERROR, (_event, data) => {
      if (data.fatal) setError("تعذر تشغيل الفيديو. تحقق من اتصالك وصلاحية الكورس.");
    });
    return () => {
      hls.destroy();
      hlsRef.current = null;
    };
  }, [source]);


  useEffect(() => {
    const video = videoRef.current;
    if (!video || !source) return;
    let lastReportAt = Date.now();
    const report = () => {
      const now = Date.now();
      if (now - lastReportAt < 10000 || !Number.isFinite(video.duration) || video.duration <= 0) return;
      lastReportAt = now;
      void recordLessonPlaybackProgress(lessonId, video.currentTime, video.duration)
        .catch((cause: { message?: string }) => setError(cause.message || "تعذر حفظ تقدم المشاهدة."));
    };
    video.addEventListener("timeupdate", report);
    return () => video.removeEventListener("timeupdate", report);
  }, [lessonId, source]);

  const changeQuality = (value: string) => {
    setQuality(value);
    if (hlsRef.current) hlsRef.current.currentLevel = Number(value);
  };

  return (
    <section className="student-hls-player" aria-label={`مشغل فيديو ${title}`}>
      <div className="student-hls-player-top"><strong>{title}</strong><label>الجودة
        <select value={quality} onChange={(event) => changeQuality(event.target.value)}>
          <option value="-1">تلقائية</option>
          {qualities.map((item) => <option key={item.index} value={item.index}>{item.height}p</option>)}
        </select>
      </label></div>
      {loading ? <p>جارٍ التحقق من صلاحية المشاهدة...</p> : null}
      {error ? <p role="alert" className="student-area-alert">{error}</p> : null}
      <video ref={videoRef} controls playsInline preload="metadata" crossOrigin="use-credentials" controlsList="nodownload" disablePictureInPicture />
      <small>يتم التحقق من صلاحية الوصول عند طلب قائمة التشغيل وكل مقطع فيديو. لا يمكن للمنصة منع تصوير الشاشة أو التسجيل الخارجي بشكل مضمون.</small>
    </section>
  );
}
