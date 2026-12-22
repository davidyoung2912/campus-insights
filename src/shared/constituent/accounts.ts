/**
 * The demonstration accounts of the Campus apps, seeded by db/seed/15-constituents.sql and db/seed/39-leasing-personas.sql (the marketing reviewer by 47-leasing-marketing.sql and the family supporter and move-in delegate by 54-family-personas.sql). All fictional; each holds one relationship, so each sees a different app.
 * The profile is the code the app's words are keyed by (features/constituent/domain/apps.ts); the server's catalogue decides what it reaches. Campus Leasing's visitor has no account.
 */
export interface ConstituentAccount {
  app: 'family' | 'crew' | 'leasing' | 'connect'
  username: string
  profile: string
  /** Said instead of the profile's line, where two accounts share a profile. */
  note?: string
}

export const CONSTITUENT_ACCOUNTS: readonly ConstituentAccount[] = [
  { app: 'family', username: 'demo.family.guarantor', profile: 'guarantor' },
  { app: 'family', username: 'demo.family.payer', profile: 'payer' },
  { app: 'family', username: 'demo.family.emergency', profile: 'emergency' },
  { app: 'family', username: 'demo.family.supporter', profile: 'supporter' },
  { app: 'family', username: 'demo.family.delegate', profile: 'delegate' },
  { app: 'crew', username: 'demo.crew.admin', profile: 'admin' },
  { app: 'crew', username: 'demo.crew.dispatcher', profile: 'dispatcher' },
  { app: 'crew', username: 'demo.crew.technician', profile: 'technician' },
  { app: 'leasing', username: 'demo.leasing.verified', profile: 'verified' },
  { app: 'leasing', username: 'demo.leasing.applicant', profile: 'applicant' },
  { app: 'leasing', username: 'demo.leasing.coapplicant', profile: 'co_applicant' },
  { app: 'leasing', username: 'demo.leasing.supporter', profile: 'supporter' },
  { app: 'leasing', username: 'demo.leasing.consultant', profile: 'consultant' },
  { app: 'leasing', username: 'demo.leasing.tours', profile: 'tour_coordinator' },
  { app: 'leasing', username: 'demo.leasing.manager', profile: 'leasing_manager' },
  { app: 'leasing', username: 'demo.leasing.marketing', profile: 'marketing_manager' },
  { app: 'leasing', username: 'demo.leasing.reviewer', profile: 'marketing_manager', note: 'Second person who approves and publishes' },
  { app: 'connect', username: 'demo.connect.director', profile: 'director' },
  { app: 'connect', username: 'demo.connect.facilities', profile: 'facilities' },
]
