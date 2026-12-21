import { getJson } from './http'

export type HealthStatus = 'Healthy' | 'Degraded' | 'Unhealthy'

export interface HealthReport {
  status: HealthStatus
  checks: Record<string, HealthStatus>
  durationMs: number
}

export async function fetchHealth(): Promise<HealthReport> {
  return getJson<HealthReport>('/api/health', { acceptStatuses: [503] })
}
