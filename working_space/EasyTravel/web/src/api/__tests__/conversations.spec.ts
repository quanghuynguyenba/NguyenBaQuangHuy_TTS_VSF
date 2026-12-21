import { afterEach, describe, expect, it, vi } from 'vitest'
import { streamConversationMessage } from '../conversations'

function createChunkedStream(chunks: Uint8Array[]): ReadableStream<Uint8Array> {
  return new ReadableStream({
    start(controller) {
      for (const chunk of chunks) {
        controller.enqueue(chunk)
      }
      controller.close()
    },
  })
}

describe('conversations SSE client', () => {
  afterEach(() => {
    vi.restoreAllMocks()
  })

  it('parses_utf8_vietnamese_deltas_split_across_chunks_and_done', async () => {
    const encoder = new TextEncoder()
    const payload =
      'event: delta\ndata: {"text":"Xin chào "}\n\n' +
      'event: delta\ndata: {"text":"Hà Nội!"}\n\n' +
      'event: done\ndata: {"messageId":"m-1","finishReason":"stop"}\n\n'
    const bytes = encoder.encode(payload)

    // Split in the middle of a multi-byte UTF-8 sequence
    const split1 = bytes.slice(0, 27)
    const split2 = bytes.slice(27, 65)
    const split3 = bytes.slice(65)

    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(createChunkedStream([split1, split2, split3]), {
        status: 200,
        headers: { 'Content-Type': 'text/event-stream' },
      }),
    )

    const deltas: string[] = []
    let donePayload: { messageId: string; finishReason: string } | null = null

    await streamConversationMessage('c-1', 'Xin chào', {
      onDelta: (text) => deltas.push(text),
      onDone: (d) => {
        donePayload = d
      },
      onError: () => {
        throw new Error('should not error')
      },
    })

    expect(deltas.join('')).toBe('Xin chào Hà Nội!')
    expect(donePayload).toEqual({ messageId: 'm-1', finishReason: 'stop' })
  })

  it('handles_sse_error_event', async () => {
    const encoder = new TextEncoder()
    const sse =
      'event: error\ndata: {"code":"LLM_TIMEOUT","message":"Trợ lý phản hồi quá lâu.","retryable":true}\n\n'

    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(createChunkedStream([encoder.encode(sse)]), {
        status: 200,
        headers: { 'Content-Type': 'text/event-stream' },
      }),
    )

    let received: { code: string; message: string; retryable: boolean } | null = null
    await streamConversationMessage('c-1', 'Hi', {
      onDelta: () => {},
      onDone: () => {},
      onError: (err) => {
        received = err
      },
    })

    expect(received).toEqual({
      code: 'LLM_TIMEOUT',
      message: 'Trợ lý phản hồi quá lâu.',
      retryable: true,
    })
  })

  it('parses_context_event_before_delta', async () => {
    const encoder = new TextEncoder()
    const sse =
      'event: context\ndata: {"intent":"plan_trip","tripContext":{"destination":"Hà Nội","durationDays":2,"budgetVnd":3000000,"partyType":"solo","partySize":1,"clarificationRounds":0,"status":"ready","assumedSlots":[]},"missingSlots":[]}\n\n' +
      'event: delta\ndata: {"text":"Xin chào"}\n\n' +
      'event: done\ndata: {"messageId":"m-1","finishReason":"stop"}\n\n'

    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(createChunkedStream([encoder.encode(sse)]), {
        status: 200,
        headers: { 'Content-Type': 'text/event-stream' },
      }),
    )

    const order: string[] = []
    await streamConversationMessage('c-1', 'Đi Hà Nội', {
      onContext: (evt) => order.push(`context:${evt.intent}`),
      onDelta: (t) => order.push(`delta:${t}`),
      onDone: () => order.push('done'),
      onError: () => {},
    })

    expect(order).toEqual(['context:plan_trip', 'delta:Xin chào', 'done'])
  })
})
