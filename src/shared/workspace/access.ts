/** Who may use the governed assistant: both permissions. The server enforces this; the client only decides whether to show the link. */
export const canUseAssistant = (permissions: readonly string[]): boolean => permissions.includes('AI.USE') && permissions.includes('PORTFOLIO.READ')

/** Who sees the data operations screen. The server enforces ADMIN.DATA on every call. */
export const canAdministerData = (permissions: readonly string[]): boolean => permissions.includes('ADMIN.DATA')


/** Who sees access review and approval. The server enforces ADMIN.ACCESS on every call. */
export const canAdministerAccess = (permissions: readonly string[]): boolean => permissions.includes('ADMIN.ACCESS')
