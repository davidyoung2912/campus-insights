import { z } from 'zod'
import type { FamilyInvitationPreview } from '../../../shared/api/types'

/** The minimum the server also enforces (FamilyInvitationRules.MinPasswordLength). The server stays the authority; this only saves a round trip. */
export const MIN_PASSWORD_LENGTH = 12

/** The acceptance form. Every rule that decides whether an account is made is the server's; these are the same checks, so a mistake shows at once. */
export const acceptSchema = z.object({
  displayName: z.string().trim().min(1, 'Enter the name you want shown.').max(80, 'Use at most 80 characters.'),
  password: z.string().min(MIN_PASSWORD_LENGTH, `Use at least ${MIN_PASSWORD_LENGTH} characters.`).max(200, 'Use at most 200 characters.'),
  confirmPassword: z.string(),
  verificationCode: z.string().trim().min(1, 'Enter the code from the message.'),
  confirmed: z.boolean().refine((v) => v, 'Confirm that you have reviewed what this relationship allows.'),
}).refine((v) => v.password === v.confirmPassword, { path: ['confirmPassword'], message: 'The two passwords must match.' })

export type AcceptValues = z.infer<typeof acceptSchema>

export interface InvitationNotice { title: string; body: string; open: boolean }

/** What to tell the invitee about the invitation's state. Only a pending one can be accepted; the others say what to do next and never what the person did wrong. */
export function invitationNotice(status: FamilyInvitationPreview['status']): InvitationNotice {
  switch (status) {
    case 'PENDING': return { title: 'Review and accept', body: 'Check what this relationship allows, then make your own account.', open: true }
    case 'ACCEPTED': return { title: 'Already accepted', body: 'This invitation has been used. Sign in with the email address it was offered to.', open: false }
    case 'EXPIRED': return { title: 'This invitation has expired', body: 'Ask the property team to send a new one. Nothing was changed.', open: false }
    case 'REVOKED': return { title: 'This invitation was withdrawn', body: 'The property team withdrew it. Ask them if you think this is a mistake. Nothing was changed.', open: false }
  }
}

/** Whole-day countdown for a pending invitation, never negative. */
export function daysLeft(expiresAtUtc: string, now: Date): number {
  const ms = new Date(expiresAtUtc).getTime() - now.getTime()
  return Math.max(0, Math.ceil(ms / 86_400_000))
}

/** The server's per-field messages (a 422), first message per field, for the fields this form has. */
export function serverFieldErrors(fieldErrors: Readonly<Record<string, readonly string[]>> | undefined): Partial<Record<keyof AcceptValues, string>> {
  const out: Partial<Record<keyof AcceptValues, string>> = {}
  if (!fieldErrors) return out
  for (const key of ['displayName', 'password', 'verificationCode', 'confirmed'] as const) {
    const first = fieldErrors[key]?.[0]
    if (first) out[key] = first
  }
  return out
}
