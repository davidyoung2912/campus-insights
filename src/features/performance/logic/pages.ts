export type PerformanceView = 'leasing' | 'regional'

/** The view to open first: a regional manager starts at the regional briefing, everyone else at leasing. */
export const defaultView = (personaCode: string | null): PerformanceView => (personaCode === 'REGIONAL_MANAGER' ? 'regional' : 'leasing')

/** The view named in the address (`?view=`), else the persona's default. Anything unknown is ignored. */
export const viewFrom = (param: string | null, personaCode: string | null): PerformanceView => (param === 'leasing' || param === 'regional' ? param : defaultView(personaCode))

/** The property detail route for a public id. Only a GUID is accepted, so nothing else can be placed in the address. */
const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
export const isPropertyId = (s: string | undefined): s is string => !!s && GUID.test(s)
