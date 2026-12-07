export const PRIORITIES = [{ value: 'LOW', label: 'Low' }, { value: 'MEDIUM', label: 'Medium' }, { value: 'HIGH', label: 'High' }, { value: 'CRITICAL', label: 'Critical' }]

export const recipientStatusText = (code: string): string => (code === 'APPROVED' ? 'approved' : code === 'REQUESTED' ? 'waiting for approval' : code.toLowerCase())

const FAILURES: Record<string, string> = {
  FORBIDDEN: 'the recipient lacks access to what the report needs', OWNER_INACTIVE: 'the recipient is no longer active', INVALID: 'the report definition is not valid', NOT_FOUND: 'the report was not found', ERROR: 'the run failed', REFUSED: 'the run was refused',
}

/** A delivery's state in words: queued, delivered, or failed with the reason when one is known. */
export function deliveryText(status: string, failureCode?: string | null): string {
  if (status === 'DELIVERED') return 'delivered'
  if (status === 'FAILED') return failureCode ? `failed, ${FAILURES[failureCode] ?? 'the run failed'}` : 'failed'
  return 'queued'
}

export type FollowUpForm = { title: string; property: string; priority: string }

export function followUpProblems(f: FollowUpForm): Record<string, string> {
  const e: Record<string, string> = {}
  const t = f.title.trim()
  if (t.length === 0 || t.length > 180) e.title = 'A title of 1 to 180 characters is required.'
  if (!f.property) e.property = 'Choose the property the action is about.'
  return e
}
