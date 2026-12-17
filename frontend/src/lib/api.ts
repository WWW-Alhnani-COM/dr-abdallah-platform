const API_BASE_URL = process.env.NEXT_PUBLIC_API_BASE_URL?.trim() || (process.env.NODE_ENV === "production" ? "https://dr-abdallah-api.onrender.com" : "http://localhost:5000");

export type ApiError = { message: string; status: number };
export type CurrentUser = {
  id: string;
  email: string;
  emailConfirmed: boolean;
  fullName: string | null;
  gradeId: string | null;
};

export async function apiRequest<T>(
  path: string,
  init: RequestInit = {},
): Promise<T> {
  let response: Response;
  try {
    const method = (init.method ?? "GET").toUpperCase();
    let csrfToken: string | undefined;
    if (["POST", "PUT", "PATCH", "DELETE"].includes(method)) {
      const csrfResponse = await fetch(`${API_BASE_URL}/api/v1/auth/csrf`, {
        credentials: "include",
        cache: "no-store",
      });
      if (!csrfResponse.ok) {
        throw { message: "تعذر بدء التحقق الأمني للطلب.", status: csrfResponse.status } satisfies ApiError;
      }
      const csrfPayload = await csrfResponse.json();
      csrfToken = csrfPayload.requestToken;
    }

    response = await fetch(`${API_BASE_URL}${path}`, {
      ...init,
      headers: {
        Accept: "application/json",
        ...(init.body ? { "Content-Type": "application/json" } : {}),
        ...(csrfToken ? { "X-CSRF-TOKEN": csrfToken } : {}),
        ...init.headers,
      },
      credentials: "include",
      cache: "no-store",
    });
  } catch (cause) {
    if (typeof cause === "object" && cause !== null && "status" in cause) {
      throw cause;
    }
    throw { message: "تعذر الاتصال بالخادم. تحقق من الاتصال وحاول مجدداً.", status: 0 } satisfies ApiError;
  }

  const payload = await response.json().catch(() => null);
  if (!response.ok) {
    const message =
      payload?.detail ??
      payload?.message ??
      payload?.title ??
      (response.status === 404
        ? "خدمة الحسابات غير مفعّلة على الخادم بعد."
        : "تعذر إكمال الطلب. حاول مرة أخرى.");
    throw { message, status: response.status } satisfies ApiError;
  }

  return payload as T;
}

export type RegisterRequest = {
  fullName: string;
  email: string;
  password: string;
  gradeId: string;
};

export type LoginRequest = { email: string; password: string; rememberMe?: boolean };

export function registerStudent(data: RegisterRequest) {
  return apiRequest<{ message: string }>("/api/v1/auth/register", {
    method: "POST",
    body: JSON.stringify({
      fullName: data.fullName,
      email: data.email,
      password: data.password,
      gradeCode: data.gradeId,
    }),
  });
}

export function beginGoogleSignIn() {
  window.location.assign(`${API_BASE_URL}/api/v1/auth/google`);
}

export function completeGoogleRegistration(gradeCode: string) {
  return apiRequest<{ message: string }>("/api/v1/auth/google/complete", {
    method: "POST",
    body: JSON.stringify({ gradeCode }),
  });
}

export function loginStudent(data: LoginRequest) {
  return apiRequest<{ message: string }>("/api/v1/auth/login", {
    method: "POST",
    body: JSON.stringify(data),
  });
}

export function logoutStudent() {
  return apiRequest<{ message: string }>("/api/v1/auth/logout", { method: "POST" });
}

export function getCurrentUser() {
  return apiRequest<CurrentUser>("/api/v1/auth/me");
}

export function confirmStudentEmail(userId: string, token: string) {
  return apiRequest<{ message: string }>("/api/v1/auth/confirm-email", {
    method: "POST",
    body: JSON.stringify({ userId, token }),
  });
}

export function requestPasswordReset(email: string) {
  return apiRequest<{ message: string }>("/api/v1/auth/forgot-password", {
    method: "POST",
    body: JSON.stringify({ email }),
  });
}

export function resetStudentPassword(userId: string, token: string, newPassword: string) {
  return apiRequest<{ message: string }>("/api/v1/auth/reset-password", {
    method: "POST",
    body: JSON.stringify({ userId, token, newPassword }),
  });
}

export type Grade = { id: string; code: string; nameAr: string; nameEn: string; sortOrder: number };
export type CatalogCourse = {
  id: string; slug: string; titleAr: string; titleEn: string;
  descriptionAr: string | null; descriptionEn: string | null;
  coverStorageKey: string | null; gradeId: string; lessonCount?: number;
};
export type StudentCourse = CatalogCourse & {
  lessons: Array<{
    id: string; titleAr: string; titleEn: string;
    descriptionAr: string | null; descriptionEn: string | null;
    sortOrder: number; isCompleted: boolean; activeVideoAssetId: string | null;
    resources: Array<{ id: string; titleAr: string; titleEn: string; descriptionAr: string | null; descriptionEn: string | null }>;
  }>;
};
export type StudentDashboardSummary = {
  fullName: string; gradeId: string; enrolledCourseCount: number;
  courses: Array<CatalogCourse & { lessonCount: number; completedLessons: number }>;
};
export type CourseWriteRequest = {
  gradeId: string; slug: string; titleAr: string; titleEn: string;
  descriptionAr?: string; descriptionEn?: string;
};
export type LessonWriteRequest = {
  titleAr: string; titleEn: string; descriptionAr?: string; descriptionEn?: string; sortOrder: number;
};

export function getGrades() {
  return apiRequest<Grade[]>("/api/v1/catalog/grades");
}
export function getPublicCourses(gradeId?: string) {
  const query = gradeId ? `?gradeId=${encodeURIComponent(gradeId)}` : "";
  return apiRequest<CatalogCourse[]>(`/api/v1/catalog/courses${query}`);
}
export function getStudentDashboard() {
  return apiRequest<StudentDashboardSummary>("/api/v1/student/dashboard");
}
export function getStudentCourses() {
  return apiRequest<StudentCourse[]>("/api/v1/student/courses");
}
export function markLessonComplete(lessonId: string) {
  return apiRequest<{ lessonId: string; isCompleted: boolean; completedAt: string }>(
    `/api/v1/student/lessons/${lessonId}/complete`, { method: "POST" },
  );
}
export function createAdminCourse(data: CourseWriteRequest) {
  return apiRequest<{ id: string; slug: string; status: string }>(
    "/api/v1/admin/courses", { method: "POST", body: JSON.stringify(data) },
  );
}
export function updateAdminCourse(courseId: string, data: CourseWriteRequest) {
  return apiRequest<{ id: string; slug: string; status: string }>(
    `/api/v1/admin/courses/${courseId}`, { method: "PUT", body: JSON.stringify(data) },
  );
}
export function publishAdminCourse(courseId: string) {
  return apiRequest<{ id: string; status: string }>(
    `/api/v1/admin/courses/${courseId}/publish`, { method: "POST" },
  );
}
export function archiveAdminCourse(courseId: string) {
  return apiRequest<{ id: string; status: string }>(
    `/api/v1/admin/courses/${courseId}/archive`, { method: "POST" },
  );
}
export function createAdminLesson(courseId: string, data: LessonWriteRequest) {
  return apiRequest<{ id: string; titleAr: string; sortOrder: number }>(
    `/api/v1/admin/courses/${courseId}/lessons`, { method: "POST", body: JSON.stringify(data) },
  );
}
export function publishAdminLesson(lessonId: string) {
  return apiRequest<{ id: string; isPublished: boolean }>(
    `/api/v1/admin/lessons/${lessonId}/publish`, { method: "POST" },
  );
}

export type AdminCourse = CatalogCourse & {
  status: "draft" | "published" | "archived" | string;
  createdAt: string; updatedAt: string; publishedLessonCount: number;
};
export function getAdminCourses() {
  return apiRequest<AdminCourse[]>("/api/v1/admin/courses");
}

export type PublicCourseDetail = CatalogCourse & {
  lessons: Array<{
    id: string; titleAr: string; titleEn: string;
    descriptionAr: string | null; descriptionEn: string | null; sortOrder: number;
  }>;
};
export function getPublicCourse(slug: string) {
  return apiRequest<PublicCourseDetail>(`/api/v1/catalog/courses/${encodeURIComponent(slug)}`);
}

export type AdminLesson = {
  id: string; titleAr: string; titleEn: string; sortOrder: number;
  isPublished: boolean; activeVideoAssetId: string | null;
  videoStatus: string | null; videoVersion: number | null;
};
export function getAdminLessons(courseId: string) {
  return apiRequest<AdminLesson[]>(`/api/v1/admin/courses/${courseId}/lessons`);
}
export type VideoUploadSession = {
  id: string; chunkSize: number; expectedChunkCount: number; status: string;
};
export type VideoUploadStatus = {
  id: string; fileName: string; totalBytes: number; chunkSize: number;
  expectedChunkCount: number; uploadedChunkCount: number; uploadedBytes: number;
  missingChunkIndexes: number[]; status: string; sourceAssetId: string | null;
};
export function createVideoUpload(lessonId: string, file: File) {
  return apiRequest<VideoUploadSession>(`/api/v1/admin/lessons/${lessonId}/videos/uploads`, {
    method: "POST",
    body: JSON.stringify({
      fileName: file.name, contentType: file.type || "video/mp4",
      totalBytes: file.size, sha256: null, chunkSize: 4 * 1024 * 1024,
    }),
  });
}
export function getVideoUploadStatus(uploadId: string) {
  return apiRequest<VideoUploadStatus>(`/api/v1/admin/videos/uploads/${uploadId}`);
}
async function getCsrfToken() {
  const response = await fetch(`${API_BASE_URL}/api/v1/auth/csrf`, {
    credentials: "include", cache: "no-store",
  });
  if (!response.ok) throw new Error("تعذر بدء التحقق الأمني للرفع.");
  const payload = await response.json();
  return payload.requestToken as string;
}
export async function uploadVideoChunk(uploadId: string, chunkIndex: number, chunk: Blob) {
  const digest = await crypto.subtle.digest("SHA-256", await chunk.arrayBuffer());
  const hash = Array.from(new Uint8Array(digest), (byte) => byte.toString(16).padStart(2, "0")).join("");
  const csrf = await getCsrfToken();
  const response = await fetch(`${API_BASE_URL}/api/v1/admin/videos/uploads/${uploadId}/chunks/${chunkIndex}`, {
    method: "PUT", credentials: "include", body: chunk,
    headers: { "Content-Type": "application/octet-stream", "X-CSRF-TOKEN": csrf, "X-Chunk-SHA256": hash },
  });
  if (!response.ok && response.status !== 204) {
    const payload = await response.json().catch(() => null);
    throw new Error(payload?.message || "تعذر رفع جزء الفيديو.");
  }
}
export function completeVideoUpload(uploadId: string) {
  return apiRequest<{ id: string; status: string; sourceAssetId: string }>(
    `/api/v1/admin/videos/uploads/${uploadId}/complete`, { method: "POST" },
  );
}
export function publishVideoAsset(assetId: string) {
  return apiRequest<{ id: string; version: number; isPublished: boolean }>(
    `/api/v1/admin/videos/assets/${assetId}/publish`, { method: "POST" },
  );
}

export function getLessonPlayback(lessonId: string) {
  return apiRequest<{ id: string; masterPlaylistUrl: string }>(
    `/api/v1/student/lessons/${lessonId}/playback`,
  );
}
export function getApiAssetUrl(path: string) {
  return `${API_BASE_URL}${path}`;
}

export function recordLessonPlaybackProgress(lessonId: string, positionSeconds: number, durationSeconds: number) {
  return apiRequest<{
    lessonId: string; watchedSeconds: number; durationSeconds: number;
    progressPercent: number; isCompleted: boolean; completedAt: string | null;
    completionThresholdPercent: number;
  }>(`/api/v1/student/lessons/${lessonId}/progress`, {
    method: "POST",
    body: JSON.stringify({ positionSeconds: Math.floor(positionSeconds), durationSeconds: Math.floor(durationSeconds) }),
  });
}

export type AdminLearningResource = {
  id: string; titleAr: string; titleEn: string; descriptionAr: string | null;
  descriptionEn: string | null; sortOrder: number; isPublished: boolean;
  assetId: string | null; assetStatus: string | null; version: number | null;
};
export function getAdminLessonResources(lessonId: string) {
  return apiRequest<AdminLearningResource[]>(`/api/v1/admin/lessons/${lessonId}/resources`);
}
export function createAdminLessonResource(lessonId: string, data: {
  titleAr: string; titleEn: string; descriptionAr?: string; descriptionEn?: string; sortOrder: number;
}) {
  return apiRequest<{ id: string; titleAr: string; titleEn: string; isPublished: boolean; assetId: string | null }>(
    `/api/v1/admin/lessons/${lessonId}/resources`, { method: "POST", body: JSON.stringify(data) },
  );
}
export async function uploadLearningResourcePdf(resourceId: string, file: File) {
  const csrf = await getCsrfToken();
  const response = await fetch(`${API_BASE_URL}/api/v1/admin/resources/${resourceId}/content`, {
    method: "PUT", credentials: "include", body: file,
    headers: { "Content-Type": "application/pdf", "X-CSRF-TOKEN": csrf },
  });
  if (!response.ok) {
    const payload = await response.json().catch(() => null);
    throw new Error(payload?.message || "تعذر رفع ملف PDF.");
  }
  return response.json();
}
export function publishAdminLessonResource(resourceId: string) {
  return apiRequest<{ id: string; isPublished: boolean }>(
    `/api/v1/admin/resources/${resourceId}/publish`, { method: "POST" },
  );
}
export function archiveAdminLessonResource(resourceId: string) {
  return apiRequest<{ id: string; isPublished: boolean }>(
    `/api/v1/admin/resources/${resourceId}/archive`, { method: "POST" },
  );
}
