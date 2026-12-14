/**
 * The nine demonstration accounts of the Campus apps (CE4), seeded by db/seed/15-constituents.sql. All fictional; each holds one relationship, so each sees a different app.
 * The profile is the code the app's words are keyed by (features/constituent/domain/apps.ts); the server's catalogue decides what it reaches. Campus Leasing's visitor has no account.
 */
export interface ConstituentAccount {
  app: 'family' | 'crew' | 'leasing' | 'connect'
  username: string
  profile: string
}

export const CONSTITUENT_ACCOUNTS: readonly ConstituentAccount[] = [
  { app: 'family', username: 'demo.family.guarantor', profile: 'guarantor' },
  { app: 'family', username: 'demo.family.payer', profile: 'payer' },
  { app: 'family', username: 'demo.family.emergency', profile: 'emergency' },
  { app: 'crew', username: 'demo.crew.admin', profile: 'admin' },
  { app: 'crew', username: 'demo.crew.dispatcher', profile: 'dispatcher' },
  { app: 'crew', username: 'demo.crew.technician', profile: 'technician' },
  { app: 'leasing', username: 'demo.leasing.verified', profile: 'verified' },
  { app: 'connect', username: 'demo.connect.director', profile: 'director' },
  { app: 'connect', username: 'demo.connect.facilities', profile: 'facilities' },
]
