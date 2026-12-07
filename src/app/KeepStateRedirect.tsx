import { Navigate, useLocation } from 'react-router'

/** An old address that still works: it moves to the new one and keeps any router state (a question handed to Winston). */
export function KeepStateRedirect({ to }: { to: string }) {
  const { state, search } = useLocation()
  return <Navigate to={{ pathname: to, search }} state={state} replace />
}
