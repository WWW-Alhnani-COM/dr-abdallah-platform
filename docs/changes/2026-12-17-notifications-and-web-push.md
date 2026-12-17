# نظام الإشعارات وWeb Push — 2026-12-17

## النطاق
- إشعارات داخلية دائمة مرتبطة بمستخدم Identity، مع فهرس فريد على (user_id, event_key) لمنع التكرار.
- قائمة الطالب تدعم pagination وحالة all/read/unread، مع عدّاد غير المقروء وتحديث عنصر واحد أو الكل.
- إرسال جماعي من دور Doctor إلى جميع الطلاب أو صف نشط محدد. تُحفظ الإشعارات في قاعدة البيانات قبل إرجاع عدد المستلمين.
- أحداث مرتبطة حالياً: اعتماد/رفض الدفع، نشر فيديو الدرس، نشر الواجب، وإتاحة نتائج الاختبار.
- Web Push اختياري باشتراك لكل جهاز، إلغاء اشتراك، عامل خلفي، محاولات متزايدة زمنياً، وإبطال endpoints المنتهية (404/410).
- Service worker يعرض الإشعار ويفتح مساراً داخلياً عند النقر.

## واجهات API
### Student
- GET /api/v1/student/notifications?page=1&pageSize=20&status=all|read|unread
- POST /api/v1/student/notifications/{id}/read
- POST /api/v1/student/notifications/read-all
- POST /api/v1/student/notifications/push-subscriptions
- DELETE /api/v1/student/notifications/push-subscriptions

### Doctor
- GET /api/v1/admin/notifications/broadcast-targets
- POST /api/v1/admin/notifications/broadcast

كل مسارات الطالب تتطلب Student وتقيّد القراءة/التحديث بـ UserId من Claims. مسارات البث تتطلب Doctor. روابط التنقل تُقبل كمسارات داخلية فقط.

## إعداد Web Push
إعدادات الخادم:
- WebPush:PublicKey
- WebPush:PrivateKey
- WebPush:Subject (مثال mailto:admin@example.com)

إعداد الواجهة:
- NEXT_PUBLIC_WEBPUSH_PUBLIC_KEY (نفس PublicKey)

توليد مفاتيح VAPID مرة واحدة باستخدام WebPush VapidHelper.GenerateVapidKeys() أو أداة موثوقة، ثم حفظ المفتاح الخاص كسِرّ في بيئة الخادم فقط. لا تضع المفتاح الخاص في المستودع أو متغيرات NEXT_PUBLIC.

عند غياب المفاتيح، تبقى الإشعارات الداخلية عاملة، ويُرفض تسجيل Push بحالة 503. يدعم المتصفح الإشعارات الفورية فقط عبر HTTPS (عدا localhost).

## التخزين وإعادة المحاولة
- جدول notifications يحمل محتوى الإشعار وحالة الإرسال وعدد المحاولات وموعد المحاولة القادمة.
- جدول push_subscriptions يخزن endpoint ومفاتيح التشفير لكل جهاز، مع إبطال منطقي.
- حالات Push: pending, processing, sent, skipped, failed.
- تأخير إعادة المحاولة تصاعدي بحد أقصى خمس محاولات؛ leases من خمس دقائق يعاد استردادها بعد انتهاء المهلة.
- استجابة 404/410 من خدمة Push تلغي الاشتراك المنتهي.
- لا يُخزّن أي سر VAPID في قاعدة البيانات.

## Migration
`202612170011_NotificationsAndWebPush` تنشئ الجدولين والفهارس والقيود المرجعية. لم تُطبّق على قاعدة الإنتاج. يجب مراجعة migration وتشغيل upgrade/rollback ضمن مرحلة الاختبارات الشاملة قبل النشر.

## المتغيرات والحدود المعروفة
- البث ينشئ صفاً لكل طالب في معاملة واحدة؛ عند توسع الحجم الكبير ينبغي تحويله إلى broadcast batches/outbox مجزأ.
- عامل الإرسال يعمل ضمن التطبيق، ويجب تشغيل نسخة عامل واحدة أو تحسين قفل المطالبات عند تعدد النسخ؛ آلية claim تمنع أغلب الازدواجية، لكنها ليست قفل PostgreSQL موزعاً كاملاً.
- الإرسال لا يضمن وصول Push إلى جهاز المستخدم؛ خدمة المتصفح قد تقبل الرسالة ثم لا تعرضها حسب إعدادات النظام.
- لا توجد حالياً شاشة تفضيلات منفصلة لأنواع الإشعارات.
- ربط الأحداث يغطي الأحداث المحددة أعلاه؛ بقية أحداث الأنظمة يمكن ربطها بنفس NotificationService عند استكمال الأنظمة.
- يلزم إضافة اختبارات PostgreSQL للتكرار المتزامن، عزل ملكية المستخدم، broadcast targeting، read state، انتهاء الاشتراك، retries، وفشل العامل. الاختبارات الشاملة مؤجلة حسب خطة المشروع إلى ما بعد اكتمال بقية الأنظمة.

## ملفات التنفيذ
- Domain: Notification, PushSubscription
- Infrastructure: NotificationService, NotificationPushWorker, AppDbContext mappings
- API: NotificationEndpoints
- Frontend: مركز الطالب، واجهة البث للدكتور، API client، service worker
