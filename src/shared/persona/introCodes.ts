/**
 * The personas that have a first-sign-in introduction. The words are a separate download, so the gate on Home asks this list instead of loading them;
 * introCodes.test.ts keeps it in step with PERSONA_INTROS.
 */
export const INTRO_CODES: ReadonlySet<string> = new Set([
  'EXECUTIVE', 'COO', 'FINANCE', 'ASSET_MANAGER', 'REGIONAL_MANAGER', 'PROPERTY_MANAGER',
  'LEASING_MANAGER', 'ANALYST', 'MARKETING', 'UNIVERSITY_PARTNERSHIP', 'FACILITIES', 'PROCUREMENT',
  'DEVELOPMENT', 'INVESTOR_REPORTING', 'DATA_ADMIN', 'LEGAL_RISK',
])
