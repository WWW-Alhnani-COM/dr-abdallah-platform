const API_BASE_URL = process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5000";

export type ApiError = { message: string; status: number };
export type CurrentUser = {
  id: string;
  email: string;
  emailConfirmed: boolean;
  fullName: string | null;
  gradeId: string | null;
  roles: string[];
  language?: "ar" | "en";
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
        ...(init.body && !(init.body instanceof FormData) ? { "Content-Type": "application/json" } : {}),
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
    hasScreenPalVideo: boolean;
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
export function setAdminLessonScreenPalVideo(lessonId: string, videoId: string | null) {
  return apiRequest<{ id: string; screenPalVideoId: string | null }>(
    `/api/v1/admin/lessons/${lessonId}/screenpal`,
    { method: "PUT", body: JSON.stringify({ videoId }) },
  );
}
export function getScreenPalLessonPlayback(lessonId: string) {
  return apiRequest<{ id: string; embedUrl: string }>(
    `/api/v1/student/lessons/${lessonId}/screenpal`,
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
  isPurchasable: boolean; priceAmount: number | null; currencyCode: string | null;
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
  videoStatus: string | null; videoVersion: number | null; screenPalVideoId: string | null;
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

export type PaymentMethod = {
  methodCode: string; displayNameAr: string; displayNameEn: string;
  accountName: string | null; accountIdentifier: string | null;
  instructionsAr: string | null; instructionsEn: string | null;
};
export type PurchasableCourse = {
  id: string; slug: string; titleAr: string; titleEn: string;
  descriptionAr: string | null; descriptionEn: string | null;
  gradeId: string; priceAmount: number; currencyCode: string;
};
export type StudentPlan = {
  id: string; planCode: string; nameAr: string; nameEn: string;
  durationMonths: number; priceAmount: number; currencyCode: string;
  courses: Array<{ id: string; titleAr: string; titleEn: string }>;
};
export type PlanCourseSnapshot = { id: string; titleAr: string; titleEn: string };
export type PurchaseOrderSummary = {
  id: string; itemType: string; itemId: string; amount: number; currencyCode: string;
  status: string; createdAt: string; approvedAt: string | null; itemTitle: string | null;
  planNameArSnapshot: string | null; planNameEnSnapshot: string | null;
  planDurationMonthsSnapshot: number | null; planCoursesSnapshot: string | null;
  latestSubmission: { id: string; methodCode: string; transferReference: string; status: string; doctorNote: string | null; reviewedAt: string | null } | null;
};
export type StudentSubscription = {
  id: string; status: string; startsAt: string; endsAt: string;
  planNameAr: string | null; planNameEn: string | null;
};
export type AdminPaymentMethod = PaymentMethod & {
  id: string; isEnabled: boolean; updatedAt: string;
};
export type PendingPayment = {
  id: string; orderId: string; methodCode: string; transferReference: string;
  createdAt: string; studentId: string; amount: number; currencyCode: string;
  itemType: string; itemId: string; studentName: string | null; itemTitle: string | null;
};
export function getStudentPaymentMethods() {
  return apiRequest<PaymentMethod[]>("/api/v1/student/payment-methods");
}
export function getStudentPlans() {
  return apiRequest<StudentPlan[]>("/api/v1/student/plans");
}
export function getStudentPurchasableCourses() {
  return apiRequest<PurchasableCourse[]>("/api/v1/student/purchasable-courses");
}
export function createCoursePurchaseOrder(courseId: string) {
  return apiRequest<{ id: string; itemType: string; itemId: string; amount: number; currencyCode: string; status: string }>(
    `/api/v1/student/orders/course/${courseId}`, { method: "POST" },
  );
}
export function createPlanPurchaseOrder(planId: string) {
  return apiRequest<{
    id: string; itemType: string; itemId: string; amount: number; currencyCode: string; status: string;
    planNameArSnapshot: string; planNameEnSnapshot: string; planDurationMonthsSnapshot: number;
    planCoursesSnapshot: string;
  }>(`/api/v1/student/orders/plan/${planId}`, { method: "POST" });
}
export function getStudentPurchaseOrders() {
  return apiRequest<PurchaseOrderSummary[]>("/api/v1/student/orders");
}
export function getStudentSubscriptions() {
  return apiRequest<StudentSubscription[]>("/api/v1/student/subscriptions");
}
export function createPaymentSubmission(orderId: string, methodCode: string, transferReference: string) {
  return apiRequest<{ id: string; status: string }>(
    `/api/v1/student/orders/${orderId}/payment-submissions`,
    { method: "POST", body: JSON.stringify({ methodCode, transferReference }) },
  );
}
export async function uploadPaymentEvidence(submissionId: string, file: File) {
  const csrf = await getCsrfToken();
  const response = await fetch(`${API_BASE_URL}/api/v1/student/payment-submissions/${submissionId}/evidence`, {
    method: "PUT", credentials: "include", body: file,
    headers: { "Content-Type": file.type, "X-CSRF-TOKEN": csrf },
  });
  const payload = await response.json().catch(() => null);
  if (!response.ok) throw new Error(payload?.message || "تعذر رفع إثبات الدفع.");
  return payload as { id: string; status: string; order: { status: string } };
}
export function getAdminPaymentMethods() {
  return apiRequest<AdminPaymentMethod[]>("/api/v1/admin/payment-methods");
}
export function configureAdminPaymentMethod(methodCode: string, data: {
  displayNameAr: string; displayNameEn: string; accountName?: string | null;
  accountIdentifier?: string | null; instructionsAr?: string | null; instructionsEn?: string | null; isEnabled: boolean;
}) {
  return apiRequest<PaymentMethod & { isEnabled: boolean }>(`/api/v1/admin/payment-methods/${methodCode}`, {
    method: "PUT", body: JSON.stringify(data),
  });
}
export function getPendingPayments() {
  return apiRequest<PendingPayment[]>("/api/v1/admin/payments/pending");
}
export function getPaymentEvidenceUrl(submissionId: string) {
  return getApiAssetUrl(`/api/v1/admin/payments/submissions/${submissionId}/evidence`);
}
export function approvePaymentSubmission(submissionId: string, note?: string) {
  return apiRequest<{ id: string; status: string; orderId: string; message: string }>(
    `/api/v1/admin/payments/submissions/${submissionId}/approve`,
    { method: "POST", body: JSON.stringify({ note: note || null }) },
  );
}
export function rejectPaymentSubmission(submissionId: string, note: string) {
  return apiRequest<{ id: string; status: string; doctorNote: string }>(
    `/api/v1/admin/payments/submissions/${submissionId}/reject`,
    { method: "POST", body: JSON.stringify({ note }) },
  );
}
export function setCoursePricing(courseId: string, data: { isPurchasable: boolean; priceAmount: number | null; currencyCode: string | null }) {
  return apiRequest<{ id: string; isPurchasable: boolean; priceAmount: number | null; currencyCode: string | null }>(
    `/api/v1/admin/courses/${courseId}/pricing`, { method: "PUT", body: JSON.stringify(data) },
  );
}
export type AdminPlan = {
  id: string; planCode: string; nameAr: string; nameEn: string; durationMonths: number;
  isActive: boolean; priceAmount: number | null; currencyCode: string | null; courseIds: string[];
};
export function getAdminPlans() {
  return apiRequest<AdminPlan[]>("/api/v1/admin/plans");
}
export function createAdminPlan(data: {
  planCode: string; nameAr: string; nameEn: string; durationMonths: number;
  priceAmount: number; currencyCode: string; courseIds: string[];
}) {
  return apiRequest<{ id: string; planCode: string; durationMonths: number; priceAmount: number; currencyCode: string }>(
    "/api/v1/admin/plans", { method: "POST", body: JSON.stringify(data) },
  );
}
export function updateAdminPlan(planId: string, data: {
  nameAr: string; nameEn: string; durationMonths: number; priceAmount: number;
  currencyCode: string; courseIds: string[]; isActive: boolean;
}) {
  return apiRequest<AdminPlan>(`/api/v1/admin/plans/${planId}`, {
    method: "PUT", body: JSON.stringify(data),
  });
}
export function setAdminPlanCourses(planId: string, courseIds: string[]) {
  return apiRequest<{ planId: string; courseIds: string[] }>(
    `/api/v1/admin/plans/${planId}/courses`, { method: "PUT", body: JSON.stringify({ courseIds }) },
  );
}
export function setAdminPlanPricing(planId: string, data: { isActive: boolean; priceAmount: number | null; currencyCode: string | null }) {
  return apiRequest<{ id: string; isActive: boolean; priceAmount: number | null; currencyCode: string | null }>(
    `/api/v1/admin/plans/${planId}/pricing`, { method: "PUT", body: JSON.stringify(data) },
  );
}

export type StudentNotification = {
  id: string; type: string; titleAr: string; titleEn: string; bodyAr: string; bodyEn: string;
  targetUrl: string | null; createdAt: string; readAt: string | null;
};
export type NotificationPage = {
  items: StudentNotification[]; totalCount: number; page: number; pageSize: number; totalPages: number; unreadCount: number;
};
export function getStudentNotifications(page = 1, status = "all") {
  return apiRequest<NotificationPage>(`/api/v1/student/notifications?page=${page}&pageSize=20&status=${status === "all" ? "" : status}`);
}
export function markStudentNotificationRead(id: string) {
  return apiRequest<{ id: string; readAt: string }>(`/api/v1/student/notifications/${id}/read`, { method: "POST" });
}
export function markAllStudentNotificationsRead() {
  return apiRequest<void>("/api/v1/student/notifications/read-all", { method: "POST" });
}
export function savePushSubscription(subscription: PushSubscriptionJSON) {
  return apiRequest<{ enabled: boolean }>("/api/v1/student/notifications/push-subscriptions", {
    method: "POST", body: JSON.stringify({ endpoint: subscription.endpoint, keys: subscription.keys, userAgent: navigator.userAgent }),
  });
}
export function revokePushSubscription(endpoint: string) {
  return apiRequest<void>("/api/v1/student/notifications/push-subscriptions", {
    method: "DELETE", body: JSON.stringify({ endpoint }),
  });
}
export function sendAdminNotificationBroadcast(data: {
  titleAr: string; titleEn: string; bodyAr: string; bodyEn: string; gradeId: string | null; targetUrl: string | null;
}) {
  return apiRequest<{ batchId: string; recipientCount: number }>("/api/v1/admin/notifications/broadcast", {
    method: "POST", body: JSON.stringify(data),
  });
}
export function getAdminNotificationTargets() {
  return apiRequest<{ totalStudents: number; grades: Array<{ id: string; nameAr: string; studentCount: number }> }>("/api/v1/admin/notifications/broadcast-targets");
}

export type StudentAchievementBadge = { code:string; nameAr:string; nameEn:string; descriptionAr:string; descriptionEn:string; category:string; threshold:number; earned:boolean; awardedAt:string|null };
export type StudentAchievementOverview = { earnedCount:number; totalBadges:number; stats:{completedLessons:number;completedCourses:number;reviewedHomework:number}; badges:StudentAchievementBadge[]; publicProfile:{publishingEnabled:boolean;consentVersionConfigured:boolean;hasActiveConsent:boolean;status:string} };
export type StudentAchievementConsent = { currentPolicyVersion:string|null; records:Array<{id:string;policyVersion:string;displayNameAllowed:boolean;avatarAllowed:boolean;guardianApprovalVerified:boolean;grantedAt:string;withdrawnAt:string|null;withdrawalReason:string|null}> };
export function getStudentAchievements(){return apiRequest<StudentAchievementOverview>("/api/v1/student/achievements");}
export function getStudentAchievementConsent(){return apiRequest<StudentAchievementConsent>("/api/v1/student/achievements/consent");}
export function grantStudentAchievementConsent(policyVersion:string,displayNameAllowed:boolean){return apiRequest<{granted:boolean;publicPublishingEnabled:boolean}>("/api/v1/student/achievements/consent",{method:"POST",body:JSON.stringify({policyVersion,displayNameAllowed})});}
export function withdrawStudentAchievementConsent(){return apiRequest<{withdrawn:boolean;affectedRecords:number;publicVisibilityRemoved:boolean}>("/api/v1/student/achievements/consent",{method:"DELETE"});}
export type AdminAchievementReport={studentCount:number;badgeCatalog:Array<{code:string;nameAr:string;nameEn:string;category:string;threshold:number;awardedCount:number}>};
export function getAdminAchievementReport(){return apiRequest<AdminAchievementReport>("/api/v1/admin/achievements/report");}
export type AdminLeaderboard={category:string;periodStart:string;periodEnd:string;rows:Array<{rank:number;metricValue:number;studentName:string}>};
export function getAdminAchievementLeaderboard(category:string,period="week"){return apiRequest<AdminLeaderboard>(`/api/v1/admin/achievements/leaderboards?category=${encodeURIComponent(category)}&period=${period}`);}

export type SupportTicketStatus = "new" | "under_review" | "awaiting_student" | "replied" | "closed";
export type SupportAttachment = { id: string; fileName: string; contentType: string; length: number; downloadUrl: string };
export type SupportMessage = { id: string; body: string; senderRole: string; createdAt: string; attachments: SupportAttachment[] };
export type SupportTicket = {
  id: string; referenceNumber: string; subject: string; category: string; status: SupportTicketStatus;
  createdAt: string; updatedAt: string; studentName?: string | null; messages?: SupportMessage[];
};
export type SupportTicketPage = {
  items: SupportTicket[]; totalCount: number; page: number; pageSize: number; totalPages: number;
};
function supportForm(body: string, file?: File | null) {
  const form = new FormData();
  form.append("Body", body);
  if (file) form.append("File", file);
  return form;
}
export function getMySupportTickets(page = 1, status = "") {
  return apiRequest<SupportTicketPage>(`/api/v1/student/support/tickets?page=${page}&pageSize=15&status=${encodeURIComponent(status)}`);
}
export function getMySupportTicket(id: string) {
  return apiRequest<SupportTicket>(`/api/v1/student/support/tickets/${id}`);
}
export function createSupportTicket(data: { subject: string; category: string; body: string; file?: File | null }) {
  const form = new FormData();
  form.append("Subject", data.subject);
  form.append("Category", data.category);
  form.append("Body", data.body);
  if (data.file) form.append("File", data.file);
  return apiRequest<SupportTicket>("/api/v1/student/support/tickets", { method: "POST", body: form });
}
export function replySupportTicket(id: string, body: string, file?: File | null) {
  return apiRequest<SupportMessage>(`/api/v1/student/support/tickets/${id}/messages`, { method: "POST", body: supportForm(body, file) });
}
export function getAdminSupportTickets(page = 1, status = "") {
  return apiRequest<SupportTicketPage>(`/api/v1/admin/support/tickets?page=${page}&pageSize=20&status=${encodeURIComponent(status)}`);
}
export function getAdminSupportTicket(id: string) {
  return apiRequest<SupportTicket>(`/api/v1/admin/support/tickets/${id}`);
}
export function replyAdminSupportTicket(id: string, body: string, file?: File | null) {
  return apiRequest<SupportMessage>(`/api/v1/admin/support/tickets/${id}/messages`, { method: "POST", body: supportForm(body, file) });
}
export function updateAdminSupportTicketStatus(id: string, status: SupportTicketStatus) {
  return apiRequest<SupportTicket>(`/api/v1/admin/support/tickets/${id}/status`, { method: "PATCH", body: JSON.stringify({ status }) });
}
export function getSupportAttachmentUrl(id: string) {
  return getApiAssetUrl(`/api/v1/support/attachments/${id}`);
}

export type AccountProfile = {fullName:string;phone:string|null;birthDate:string|null;governorate:string|null;gradeId:string|null;language:"ar"|"en";email:string;emailConfirmed:boolean;hasAvatar:boolean};
export type AccountSession = {id:string;deviceLabel:string;createdAt:string;lastActivityAt:string;expiresAt:string;isCurrent:boolean};
export function getAccountProfile(){return apiRequest<AccountProfile>("/api/v1/account/profile");}
export function updateAccountProfile(data:{fullName:string;phone:string|null;birthDate:string|null;governorate:string|null}){return apiRequest("/api/v1/account/profile",{method:"PUT",body:JSON.stringify(data)});}
export async function uploadAccountAvatar(file:File){const form=new FormData();form.append("file",file);return apiRequest<{message:string;url:string}>("/api/v1/account/avatar",{method:"PUT",body:form});}
export function deleteAccountAvatar(){return apiRequest<{message:string}>("/api/v1/account/avatar",{method:"DELETE"});}
export function requestAccountEmailChange(newEmail:string){return apiRequest<{message:string;expiresInMinutes:number}>("/api/v1/account/email-change",{method:"POST",body:JSON.stringify({newEmail})});}
export function verifyAccountEmailChange(token:string){return apiRequest<{message:string;email:string;emailConfirmed:boolean}>("/api/v1/account/email-change/verify",{method:"POST",body:JSON.stringify({token})});}
export function getAccountSessions(){return apiRequest<AccountSession[]>("/api/v1/account/sessions");}
export function revokeAccountSession(id:string){return apiRequest<{message:string;currentSessionRevoked?:boolean}>("/api/v1/account/sessions/"+encodeURIComponent(id),{method:"DELETE"});}
export function revokeOtherAccountSessions(){return apiRequest<{revokedCount:number;message:string}>("/api/v1/account/sessions/others",{method:"DELETE"});}
