import type { ReactNode } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { getLivingMe } from '../../../shared/api/livingEndpoints'
import { queryKeys, type KeyOwner } from '../../../shared/api/queryKeys'
import { LivingContext, type LivingValue } from './livingContext'

/** Loads the resident's own record (`GET /living/me`). It mounts only while a resident is signed in, so everything here is gone at sign-out. */
export function LivingProvider({ userId, children }: { userId: string; children: ReactNode }) {
  const owner: KeyOwner = { userId, persona: null }
  const queryClient = useQueryClient()
  const me = useQuery({ queryKey: queryKeys.living(owner), queryFn: ({ signal }) => getLivingMe(signal) })
  const value: LivingValue = {
    owner,
    me: me.data?.data,
    status: me.status,
    refetch: () => { void me.refetch() },
    apply: (answer) => queryClient.setQueryData(queryKeys.living(owner), answer),
  }
  return <LivingContext value={value}>{children}</LivingContext>
}
