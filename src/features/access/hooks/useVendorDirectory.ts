import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { listVendors, setVendorStatus, setVendorWorkerStatus } from '../../../shared/api/vendorAdminEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

export function useVendorDirectory(enabled: boolean) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'vendor-directory', {}), queryFn: ({ signal }) => listVendors(signal), enabled })
}

export function useSetVendorStatus() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (v: { id: string; worker: boolean; status: 'ACTIVE' | 'SUSPENDED' }) => (v.worker ? setVendorWorkerStatus(v.id, v.status) : setVendorStatus(v.id, v.status)),
    onSuccess: () => qc.invalidateQueries(),
  })
}
