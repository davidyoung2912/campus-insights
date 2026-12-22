// The Campus Leasing load-test profile: each account reads only its own routes, because every Leasing persona has its own permission. Reads only.
// A null user means no sign-in. src/gates/leasing.test.ts checks every route against the OpenAPI file and every account against the demonstration accounts.

export const LEASING_PROFILE = [
  { user: null, routes: ['/leasing/public/properties', '/leasing/public/answers'] },
  { user: 'demo.leasing.verified', routes: ['/leasing/me/prospect', '/leasing/me/tours', '/leasing/me/shares'] },
  { user: 'demo.leasing.applicant', routes: ['/leasing/me/application-workspace'] },
  { user: 'demo.leasing.supporter', routes: ['/leasing/support'] },
  { user: 'demo.leasing.consultant', routes: ['/leasing/team/leads', '/leasing/team/tours', '/leasing/team/escalations', '/leasing/team/activity', '/leasing/team/quality'] },
  { user: 'demo.leasing.tours', routes: ['/leasing/team/tour-day'] },
  { user: 'demo.leasing.manager', routes: ['/leasing/team/manage/measures', '/leasing/team/manage/recovery'] },
  { user: 'demo.leasing.marketing', routes: ['/leasing/team/marketing'] },
]
