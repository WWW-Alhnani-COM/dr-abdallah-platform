self.addEventListener("push", event => {
  let payload = {};
  try { payload = event.data ? event.data.json() : {}; } catch { payload = { title: "منصة الدكتور عبدالله", body: event.data?.text() || "" }; }
  const title = payload.title || "منصة الدكتور عبدالله";
  event.waitUntil(self.registration.showNotification(title, {
    body: payload.body || "",
    data: { url: payload.url || "/student/notifications" },
    icon: "/ae-mark.svg",
    badge: "/ae-mark.svg",
    tag: payload.tag || undefined
  }));
});
self.addEventListener("notificationclick", event => {
  event.notification.close();
  const url = event.notification.data?.url || "/student/notifications";
  event.waitUntil(clients.matchAll({ type: "window", includeUncontrolled: true }).then(windows => {
    const target = windows.find(client => new URL(client.url).origin === self.location.origin);
    if (target) { target.navigate(url); return target.focus(); }
    return clients.openWindow(url);
  }));
});
