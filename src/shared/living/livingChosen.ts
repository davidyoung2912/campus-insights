import { LIVING_ACCOUNTS, type LivingAccount } from './livingAccounts'

/**
 * The demonstration resident someone asked to try on the Campus Living About site. It travels in router state, never in the address, and only a listed resident is accepted.
 * Choosing is not signing in: the sign-in page marks the resident and the person still presses the button (same rule as `shared/auth/chosenAccount.ts`).
 */
export const chosenLivingState = (username: string) => ({ tryAsLiving: username })

export function chosenLiving(state: unknown): LivingAccount | null {
  const name = (state as { tryAsLiving?: unknown } | null | undefined)?.tryAsLiving
  return typeof name === 'string' ? LIVING_ACCOUNTS.find((a) => a.username === name) ?? null : null
}
