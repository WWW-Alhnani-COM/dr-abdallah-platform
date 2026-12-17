import { apiRequest } from "@/lib/api";

export type AdminOverview = {
  periodDays:number; totalStudents:number; newStudents:number; activeStudents:number;
  activeEnrollments:number; publishedCourses:number; publishedLessons:number;
  completedLessonRecords:number; quizAttempts:number; averageQuizScore:number|null;
  pendingQuizGrading:number; pendingHomeworkGrading:number; pendingPayments:number;
  activeSubscriptions:number; openSupportTickets:number; awardedBadges:number;
};
export type AdminStudentRow = {
  id:string; fullName:string; email:string|null; gradeId:string; createdAt:string;
  lastActivityAt:string|null; enrolledCourses:number; completedLessons:number;
};
export type Paged<T> = {items:T[];totalCount:number;page:number;pageSize:number;totalPages:number};
export type AdminStudentDetail = {
  profile:{id:string;fullName:string;email:string|null;gradeId:string;createdAt:string};
  courses:Array<{id:string;titleAr:string;titleEn:string;completedLessons:number;totalLessons:number}>;
  recentProgress:Array<{lessonTitle:string;isCompleted:boolean;lastViewedAt:string;completedAt:string|null}>;
  quiz:{attempts:number;graded:number;averageScorePercent:number|null}|null;
  homework:{submissions:number;reviewed:number}|null; badgeCount:number;
};
export type LearningReport = {
  from:string;to:string;studentCount:number;completedLessons:number;watchedSeconds:number;
  students:Array<{studentId:string;activeLessons:number;completedLessons:number;watchedSeconds:number;lastActivityAt:string}>;
};
export type AuditRow = {
  id:string;actorUserId:string|null;action:string;entityType:string;entityId:string;
  createdAt:string;detailsJson:string|null;
};
const root="/api/v1/admin/management";
export const getAdminOverview=(days=30)=>apiRequest<AdminOverview>(`${root}/overview?days=${days}`);
export const getAdminStudents=(page=1,search="",gradeId="",activity="")=>{
  const q=new URLSearchParams({page:String(page),pageSize:"25"});
  if(search.trim())q.set("search",search.trim()); if(gradeId)q.set("gradeId",gradeId); if(activity)q.set("activity",activity);
  return apiRequest<Paged<AdminStudentRow>>(`${root}/students?${q}`);
};
export const getAdminStudent=(id:string)=>apiRequest<AdminStudentDetail>(`${root}/students/${id}`);
export const getAdminLearningReport=(from:string,to:string,courseId="",gradeId="")=>{
  const q=new URLSearchParams({from,to});if(courseId)q.set("courseId",courseId);if(gradeId)q.set("gradeId",gradeId);
  return apiRequest<LearningReport>(`${root}/reports/learning?${q}`);
};
export const getAdminAudit=(page=1,action="",entityType="")=>{
  const q=new URLSearchParams({page:String(page),pageSize:"30"});if(action)q.set("action",action);if(entityType)q.set("entityType",entityType);
  return apiRequest<Paged<AuditRow>>(`${root}/audit?${q}`);
};
