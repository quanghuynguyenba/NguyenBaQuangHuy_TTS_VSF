import { postJson } from './http'

export interface GuestSession {
  guestId: string
  expiresAt: string
}

let sessionPromise: Promise<GuestSession> | null = null

export function ensureGuestSession(): Promise<GuestSession> {
  if (sessionPromise === null) {
    sessionPromise = postJson<GuestSession>('/api/users/guest-sessions').catch((error: unknown) => {
      sessionPromise = null
      throw error
    })
  }

  return sessionPromise
}

export function resetGuestSessionCache(): void {
  sessionPromise = null
}
