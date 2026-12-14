import { z } from 'zod'
import type { ProductId } from '../product/product'
import type { AuthErrorCode } from './provider'

/** The sign-in form. Only presence is checked here; whether the pair is right is the server's answer, and it never says which half was wrong. */
export const signInSchema = z.object({
  identifier: z.string().trim().min(1, 'Enter your email address or user name.').max(254, 'That is too long for an email address or user name.'),
  password: z.string().min(1, 'Enter your password.').max(200, 'That password is too long.'),
  remember: z.boolean(),
})

export type SignInValues = z.infer<typeof signInSchema>

/** What to tell the person when sign-in fails: what happened, what is safe, what next. */
export function signInErrorMessage(code: AuthErrorCode, product: ProductId = 'insights'): string {
  switch (code) {
    case 'wrongProduct':
      if (product === 'living') return 'This account is for Campus Insights. Use the Campus Insights sign-in. You are not signed in here.'
      if (product === 'insights') return 'This account is for Campus Living. Use the Campus Living sign-in. You are not signed in here.'
      return 'This account is for a different Campus app. Use that app\'s sign-in. You are not signed in here.'
    case 'badCredentials':
      return 'That email address, user name or password is not right. Check them and try again. Nothing was changed.'
    case 'rateLimited':
      return 'Too many sign-in attempts. Wait a minute and try again.'
    case 'offline':
      return 'You are offline. Connect to the internet and try again.'
    case 'invalid':
      return 'Enter your email address or user name and your password.'
    case 'unavailable':
      return 'Sign-in is not available right now. Try again in a moment. If it keeps happening, tell the person who runs this demo.'
  }
}
