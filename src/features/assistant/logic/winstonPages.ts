/** The question a starter chip sends: exactly its own text. Kept as a function so a change to how starters are sent is one place. */
export const starterQuestion = (starter: string): string => starter.trim()
