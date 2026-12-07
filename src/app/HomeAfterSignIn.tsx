import { useEffect, useRef } from 'react'
import { useNavigate } from 'react-router'

/**
 * Sends a person Home the moment they sign in, whatever address the browser was on (the signed-out routes render the sign-in page at any address, so
 * without this a stale /search would open straight after signing in). A session restored on page load is not a sign-in: a reload stays where it is.
 * Render it inside the router, once the session restore has finished.
 */
export function HomeAfterSignIn({ signedIn }: { signedIn: boolean }) {
  const navigate = useNavigate()
  const was = useRef(signedIn)
  useEffect(() => {
    if (signedIn && !was.current) void navigate('/', { replace: true })
    was.current = signedIn
  }, [signedIn, navigate])
  return null
}
