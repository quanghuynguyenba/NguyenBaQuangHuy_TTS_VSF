export class ApiError extends Error {
  constructor(
    message: string,
    public readonly status?: number,
  ) {
    super(message)
    this.name = 'ApiError'
  }
}

export interface GetJsonOptions {
  acceptStatuses?: number[]
}

export async function getJson<T>(path: string, options?: GetJsonOptions): Promise<T> {
  if (!path.startsWith('/api/')) {
    throw new ApiError('INVALID_API_PATH')
  }

  let response: Response
  try {
    response = await fetch(path, {
      headers: { Accept: 'application/json' },
    })
  } catch {
    throw new ApiError('NETWORK_ERROR')
  }

  const accepted = options?.acceptStatuses ?? []
  if (!response.ok && !accepted.includes(response.status)) {
    throw new ApiError(`HTTP_${response.status}`, response.status)
  }

  return (await response.json()) as T
}

export async function postJson<T>(path: string, body?: unknown): Promise<T> {
  if (!path.startsWith('/api/')) {
    throw new ApiError('INVALID_API_PATH')
  }

  const headers: Record<string, string> = { Accept: 'application/json' }
  const init: RequestInit = {
    method: 'POST',
    headers,
    credentials: 'same-origin',
  }

  if (body !== undefined) {
    headers['Content-Type'] = 'application/json'
    init.body = JSON.stringify(body)
  }

  let response: Response
  try {
    response = await fetch(path, init)
  } catch {
    throw new ApiError('NETWORK_ERROR')
  }

  if (!response.ok) {
    throw new ApiError(`HTTP_${response.status}`, response.status)
  }

  return (await response.json()) as T
}
