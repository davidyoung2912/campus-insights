/** Who may use the governed assistant: both permissions. The server enforces this; the client only decides whether to show the link. */
export const canUseAssistant = (permissions: readonly string[]): boolean => permissions.includes('AI.USE') && permissions.includes('PORTFOLIO.READ')
