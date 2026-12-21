import { afterEach, describe, expect, it, vi } from 'vitest'
import { ensureGuestSession, resetGuestSessionCache } from '../guestSession'

describe('guestSession API', () => {
  afterEach(() => {
    resetGuestSessionCache()
    vi.restoreAllMocks()
  })

  it('calls_post_guest_sessions_endpoint', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(JSON.stringify({ guestId: 'g-1', expiresAt: '2027-01-20T00:00:00Z' }), {
        status: 201,
        headers: { 'Content-Type': 'application/json' },
      }),
    )

    const session = await ensureGuestSession()

    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/users/guest-sessions',
      expect.objectContaining({ method: 'POST', credentials: 'same-origin' }),
    )
    expect(session.guestId).toBe('g-1')
  })

  it('deduplicates_concurrent_calls', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(JSON.stringify({ guestId: 'g-1', expiresAt: '2027-01-20T00:00:00Z' }), {
        status: 200,
        headers: { 'Content-Type': 'application/json' },
      }),
    )

    const [a, b] = await Promise.all([ensureGuestSession(), ensureGuestSession()])

    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(a.guestId).toBe('g-1')
    expect(b.guestId).toBe('g-1')
  })

  it('clears_memo_on_failure_so_next_call_retries', async () => {
    const fetchMock = vi
      .spyOn(globalThis, 'fetch')
      .mockRejectedValueOnce(new TypeError('offline'))
      .mockResolvedValueOnce(
        new Response(JSON.stringify({ guestId: 'g-2', expiresAt: '2027-01-20T00:00:00Z' }), {
          status: 201,
          headers: { 'Content-Type': 'application/json' },
        }),
      )

    await expect(ensureGuestSession()).rejects.toThrow('NETWORK_ERROR')
    const session = await ensureGuestSession()

    expect(fetchMock).toHaveBeenCalledTimes(2)
    expect(session.guestId).toBe('g-2')
  })
})
