import { afterEach, describe, expect, it, vi } from 'vitest'
import { fetchHealth } from '../health'
import { ApiError } from '../http'

describe('fetchHealth', () => {
  afterEach(() => {
    vi.restoreAllMocks()
  })

  it('parses_healthy_200', async () => {
    const payload = {
      status: 'Healthy',
      checks: { database: 'Healthy', agent: 'Healthy' },
      durationMs: 12,
    }
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(JSON.stringify(payload), { status: 200 }),
    )

    const result = await fetchHealth()
    expect(result).toEqual(payload)
  })

  it('parses_unhealthy_503_without_throwing', async () => {
    const payload = {
      status: 'Unhealthy',
      checks: { database: 'Unhealthy', agent: 'Healthy' },
      durationMs: 3001,
    }
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(JSON.stringify(payload), { status: 503 }),
    )

    const result = await fetchHealth()
    expect(result).toEqual(payload)
  })

  it('throws_ApiError_on_network_error', async () => {
    vi.spyOn(globalThis, 'fetch').mockRejectedValue(new TypeError('Failed to fetch'))

    await expect(fetchHealth()).rejects.toMatchObject({
      name: 'ApiError',
      message: 'NETWORK_ERROR',
    })
  })

  it('throws_ApiError_on_500', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(new Response('', { status: 500 }))

    await expect(fetchHealth()).rejects.toBeInstanceOf(ApiError)
    await expect(fetchHealth()).rejects.toMatchObject({
      status: 500,
    })
  })
})
