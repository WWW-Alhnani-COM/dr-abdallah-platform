"use client";

import { useEffect, useState } from "react";
import {
  completeVideoUpload, createVideoUpload, getVideoUploadStatus,
  publishVideoAsset, uploadVideoChunk, VideoUploadStatus,
} from "@/lib/api";

type Props = { lessonId: string; activeVideoAssetId: string | null; videoStatus: string | null; videoVersion: number | null };

export function VideoUploadPanel({ lessonId, activeVideoAssetId, videoStatus, videoVersion }: Props) {
  const [file, setFile] = useState<File | null>(null);
  const [uploadId, setUploadId] = useState("");
  const [status, setStatus] = useState<VideoUploadStatus | null>(null);
  const [progress, setProgress] = useState(0);
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");

  const storageKey = file ? `drabdallah-video-upload:${lessonId}:${file.name}:${file.size}:${file.lastModified}` : "";

  useEffect(() => {
    if (!file || !storageKey) return;
    const saved = window.localStorage.getItem(storageKey);
    if (!saved) return;
    setUploadId(saved);
    getVideoUploadStatus(saved)
      .then((value) => { setStatus(value); setProgress(value.totalBytes ? Math.round(value.uploadedBytes / value.totalBytes * 100) : 0); })
      .catch(() => window.localStorage.removeItem(storageKey));
  }, [file, storageKey]);

  const refresh = async () => {
    if (!uploadId) return;
    const value = await getVideoUploadStatus(uploadId);
    setStatus(value);
    setProgress(value.totalBytes ? Math.round(value.uploadedBytes / value.totalBytes * 100) : 0);
  };

  const upload = async () => {
    if (!file) return;
    setBusy(true); setError(""); setMessage("");
    try {
      let currentId = uploadId;
      if (!currentId) {
        const session = await createVideoUpload(lessonId, file);
        currentId = session.id;
        setUploadId(currentId);
        window.localStorage.setItem(storageKey, currentId);
      }
      let current = await getVideoUploadStatus(currentId);
      setStatus(current);
      for (const index of current.missingChunkIndexes) {
        const start = index * current.chunkSize;
        const chunk = file.slice(start, Math.min(file.size, start + current.chunkSize));
        await uploadVideoChunk(currentId, index, chunk);
        current = { ...current, uploadedBytes: Math.min(file.size, current.uploadedBytes + chunk.size), uploadedChunkCount: current.uploadedChunkCount + 1, missingChunkIndexes: current.missingChunkIndexes.filter((value) => value !== index) };
        setStatus(current);
        setProgress(Math.round(current.uploadedBytes / file.size * 100));
      }
      const completed = await completeVideoUpload(currentId);
      setMessage(completed.status === "queued" ? "اكتمل رفع الملف. بدأت المعالجة وإنشاء الجودات الأربع." : "تم إرسال الفيديو للمعالجة.");
      const latest = await getVideoUploadStatus(currentId);
      setStatus(latest);
      setProgress(latest.totalBytes ? Math.round(latest.uploadedBytes / latest.totalBytes * 100) : 0);
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "تعذر رفع الفيديو.");
    } finally {
      setBusy(false);
    }
  };

  const publish = async () => {
    if (!status?.sourceAssetId) return;
    setBusy(true); setError(""); setMessage("");
    try {
      await publishVideoAsset(status.sourceAssetId);
      window.localStorage.removeItem(storageKey);
      setMessage("تم نشر إصدار الفيديو الجديد. الإصدار السابق محفوظ ويمكن الرجوع إليه.");
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "تعذر نشر الفيديو.");
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="doctor-video-upload">
      <div className="doctor-video-upload-heading">
        <strong>فيديو الدرس</strong>
        <span>{activeVideoAssetId ? `الإصدار المنشور ${videoVersion ?? ""}` : videoStatus ? `حالة الفيديو: ${videoStatus}` : "لا يوجد فيديو منشور"}</span>
      </div>
      <label className="doctor-video-file">
        <span>اختر ملف فيديو جديداً</span>
        <input type="file" accept="video/mp4,video/webm,video/quicktime" onChange={(event) => { setFile(event.target.files?.[0] ?? null); setUploadId(""); setStatus(null); setProgress(0); setError(""); setMessage(""); }} />
      </label>
      {file ? <p className="doctor-video-file-meta">{file.name} · {(file.size / (1024 * 1024)).toFixed(1)} MB</p> : null}
      {status ? <div className="doctor-video-progress" aria-live="polite">
        <div><span>{status.status === "processed" ? "المعالجة مكتملة" : status.status === "failed" ? "فشلت المعالجة" : status.status === "processing" ? "جارٍ تحويل الفيديو" : "حالة الرفع"}</span><strong>{progress}%</strong></div>
        <progress value={progress} max={100} />
        <small>{status.uploadedChunkCount} / {status.expectedChunkCount} أجزاء مرفوعة</small>
      </div> : null}
      {error ? <p className="doctor-admin-alert" role="alert">{error}</p> : null}
      {message ? <p className="doctor-admin-success" role="status">{message}</p> : null}
      <div className="doctor-video-actions">
        <button type="button" disabled={!file || busy} onClick={upload}>{busy ? "جارٍ التنفيذ..." : uploadId ? "استكمال الرفع" : "بدء الرفع"}</button>
        {uploadId ? <button type="button" className="doctor-video-secondary" disabled={busy} onClick={() => void refresh()}>تحديث الحالة</button> : null}
        {status?.status === "processed" && status.sourceAssetId ? <button type="button" disabled={busy} onClick={publish}>نشر الإصدار</button> : null}
      </div>
      <small className="doctor-video-note">يُرفع الفيديو على أجزاء قابلة للاستكمال، ثم يعالجه الخادم باستخدام FFmpeg لإنتاج HLS بجودات 360p و480p و720p و1080p. لا يصبح متاحاً للطلاب إلا بعد اكتمال المعالجة ونشر الإصدار.</small>
    </div>
  );
}
