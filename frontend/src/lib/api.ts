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
