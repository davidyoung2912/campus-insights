import { http } from '../auth/instance'
import type { Envelope, VendorDirectoryData } from './types'

/** The Campus Crew directory for access administrators (ADMIN.ACCESS). Companies and workers are addressed by public id; the answer to a change is the refreshed directory. */
export const listVendors = (signal?: AbortSignal) => http.get<Envelope<VendorDirectoryData>>('/admin/vendors', { signal })
export const setVendorStatus = (organizationId: string, status: 'ACTIVE' | 'SUSPENDED') =>
  http.post<Envelope<VendorDirectoryData>>(`/admin/vendors/${organizationId}/status`, { status })
export const setVendorWorkerStatus = (workerId: string, status: 'ACTIVE' | 'SUSPENDED') =>
  http.post<Envelope<VendorDirectoryData>>(`/admin/vendors/workers/${workerId}/status`, { status })
