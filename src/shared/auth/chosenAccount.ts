/**
 * The demonstration persona someone asked to try before reaching the sign-in page (the About site's "Try as" buttons). It travels in router state, never in the
 * address, and only a listed demonstration account is accepted. Choosing is not signing in: the person still presses the button.
 */
import { DEMO_ACCOUNTS, type DemoAccount } from './demoAccounts'

export const chosenState = (username: string) => ({ tryAs: username })

export function chosenAccount(state: unknown): DemoAccount | null {
  const name = (state as { tryAs?: unknown } | null | undefined)?.tryAs
  return typeof name === 'string' ? DEMO_ACCOUNTS.find((a) => a.username === name) ?? null : null
}
