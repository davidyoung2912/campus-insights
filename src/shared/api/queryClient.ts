import { QueryClient } from '@tanstack/react-query'
import { isApiError } from './errors'

/** Retry only what can succeed on a second try (network, timeout, 5xx), and at most twice. A refused or missing resource is not retried. */
export const shouldRetry = (failureCount: number, error: unknown): boolean => failureCount < 2 && isApiError(error) && error.retryable && error.code !== 'rateLimited'

export const createQueryClient = (): QueryClient =>
  new QueryClient({ defaultOptions: { queries: { retry: shouldRetry, staleTime: 30_000, refetchOnWindowFocus: true } } })
