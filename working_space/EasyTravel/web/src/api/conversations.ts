import { ApiError, getJson, postJson } from './http'

export type ChatRole = 'user' | 'assistant'

export interface ConversationSummary {
  conversationId: string
  title: string | null
  createdAt: string
}

export interface ChatMessageItem {
  messageId: string
  role: ChatRole
  content: string
  sequenceNumber: number
  createdAt: string
}

export type PartyType = 'solo' | 'group'
export type TripContextStatus = 'collecting' | 'ready'

export interface TripContext {
  destination: string | null
  durationDays: number | null
  budgetVnd: number | null
  partyType: PartyType | null
  partySize: number | null
  clarificationRounds: number
  status: TripContextStatus
  assumedSlots: string[]
}

export interface TripContextEvent {
  intent: string
  tripContext: TripContext
  missingSlots: string[]
}

export interface ConversationDetail {
  conversationId: string
  title: string | null
  createdAt: string
  updatedAt: string
  messages: ChatMessageItem[]
  tripContext?: TripContext | null
}

export interface StreamCallbacks {
  onContext?: (payload: TripContextEvent) => void
  onDelta: (text: string) => void
  onDone: (payload: { messageId: string; finishReason: string }) => void
  onError: (payload: { code: string; message: string; retryable: boolean }) => void
}

export function createConversation(): Promise<ConversationSummary> {
  return postJson<ConversationSummary>('/api/conversations')
}

export function getConversation(conversationId: string): Promise<ConversationDetail> {
  return getJson<ConversationDetail>(`/api/conversations/${conversationId}`)
}

export async function streamConversationMessage(
  conversationId: string,
  content: string,
  callbacks: StreamCallbacks,
  signal?: AbortSignal,
): Promise<void> {
  let response: Response
  try {
    response = await fetch(`/api/conversations/${conversationId}/messages/stream`, {
      method: 'POST',
      credentials: 'same-origin',
      headers: {
        'Content-Type': 'application/json',
        Accept: 'text/event-stream',
      },
      body: JSON.stringify({ content }),
      signal,
    })
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') {
      return
    }
    throw new ApiError('NETWORK_ERROR')
  }

  if (!response.ok) {
    throw new ApiError(`HTTP_${response.status}`, response.status)
  }

  if (!response.body) {
    callbacks.onError({
      code: 'INTERNAL',
      message: 'Không nhận được luồng phản hồi từ máy chủ.',
      retryable: true,
    })
    return
  }

  const reader = response.body.getReader()
  const decoder = new TextDecoder('utf-8')
  let buffer = ''

  while (true) {
    const { value, done } = await reader.read()
    if (done) {
      break
    }

    buffer += decoder.decode(value, { stream: true })
    let boundaryIndex = buffer.indexOf('\n\n')
    while (boundaryIndex !== -1) {
      const rawBlock = buffer.slice(0, boundaryIndex)
      buffer = buffer.slice(boundaryIndex + 2)
      dispatchSseBlock(rawBlock, callbacks)
      boundaryIndex = buffer.indexOf('\n\n')
    }
  }

  buffer += decoder.decode()
  if (buffer.trim().length > 0) {
    dispatchSseBlock(buffer, callbacks)
  }
}

function dispatchSseBlock(block: string, callbacks: StreamCallbacks): void {
  const lines = block.split(/\r?\n/)
  let eventName = ''
  const dataLines: string[] = []

  for (const line of lines) {
    if (line.startsWith('event:')) {
      eventName = line.slice('event:'.length).trim()
    } else if (line.startsWith('data:')) {
      dataLines.push(line.slice('data:'.length).trimStart())
    }
  }

  if (!eventName || dataLines.length === 0) {
    return
  }

  const rawData = dataLines.join('\n')
  try {
    const parsed = JSON.parse(rawData) as Record<string, unknown>
    if (eventName === 'context' && parsed.tripContext && typeof parsed.intent === 'string') {
      callbacks.onContext?.({
        intent: parsed.intent,
        tripContext: parsed.tripContext as TripContext,
        missingSlots: Array.isArray(parsed.missingSlots) ? (parsed.missingSlots as string[]) : [],
      })
    } else if (eventName === 'delta' && typeof parsed.text === 'string') {
      callbacks.onDelta(parsed.text)
    } else if (eventName === 'done') {
      callbacks.onDone({
        messageId: typeof parsed.messageId === 'string' ? parsed.messageId : '',
        finishReason: typeof parsed.finishReason === 'string' ? parsed.finishReason : 'stop',
      })
    } else if (eventName === 'error') {
      callbacks.onError({
        code: typeof parsed.code === 'string' ? parsed.code : 'INTERNAL',
        message:
          typeof parsed.message === 'string'
            ? parsed.message
            : 'Có lỗi xảy ra khi xử lý câu trả lời.',
        retryable: parsed.retryable === true,
      })
    }
  } catch {
    callbacks.onError({
      code: 'INTERNAL',
      message: 'Dữ liệu phản hồi chưa đúng định dạng.',
      retryable: true,
    })
  }
}
