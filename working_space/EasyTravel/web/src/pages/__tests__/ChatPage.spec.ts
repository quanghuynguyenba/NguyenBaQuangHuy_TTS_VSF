import { flushPromises, mount } from '@vue/test-utils'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import * as conversationsApi from '../../api/conversations'
import * as guestSessionApi from '../../api/guestSession'
import { ApiError } from '../../api/http'
import ChatPage from '../ChatPage.vue'

describe('ChatPage', () => {
  beforeEach(() => {
    window.sessionStorage.clear()
    vi.spyOn(guestSessionApi, 'ensureGuestSession').mockResolvedValue({
      guestId: 'g-1',
      expiresAt: '2027-01-20T00:00:00Z',
    })
  })

  afterEach(() => {
    vi.restoreAllMocks()
  })

  it('shows_empty_state_with_hanoi_suggestions', async () => {
    const wrapper = mount(ChatPage)
    await flushPromises()

    expect(wrapper.text()).toContain('Khám phá Hà Nội')
    expect(wrapper.findAll('.suggestion-chip').length).toBeGreaterThanOrEqual(2)
  })

  it('creates_conversation_streams_reply_and_starts_new_conversation', async () => {
    vi.spyOn(conversationsApi, 'createConversation').mockResolvedValue({
      conversationId: 'conv-1',
      title: null,
      createdAt: '2026-12-21T09:00:00Z',
    })
    vi.spyOn(conversationsApi, 'streamConversationMessage').mockImplementation(
      async (_id, _content, callbacks) => {
        callbacks.onDelta('Chào bạn, ')
        callbacks.onDelta('Hà Nội rất đẹp.')
        callbacks.onDone({ messageId: 'm-2', finishReason: 'stop' })
      },
    )

    const wrapper = mount(ChatPage)
    await flushPromises()

    await wrapper.find('.suggestion-chip').trigger('click')
    await flushPromises()

    expect(wrapper.text()).toContain('Chào bạn, Hà Nội rất đẹp.')
    expect(window.sessionStorage.getItem('et_current_conversation_id')).toBe('conv-1')

    await wrapper.find('.new-chat-button').trigger('click')
    await flushPromises()

    expect(wrapper.text()).toContain('Khám phá Hà Nội')
    expect(window.sessionStorage.getItem('et_current_conversation_id')).toBeNull()
  })

  it('shows_error_banner_and_retry_when_stream_fails', async () => {
    vi.spyOn(conversationsApi, 'createConversation').mockResolvedValue({
      conversationId: 'conv-2',
      title: null,
      createdAt: '2026-12-21T09:00:00Z',
    })
    const streamSpy = vi
      .spyOn(conversationsApi, 'streamConversationMessage')
      .mockImplementationOnce(async (_id, _content, callbacks) => {
        callbacks.onError({
          code: 'LLM_TIMEOUT',
          message: 'Trợ lý phản hồi quá lâu.',
          retryable: true,
        })
      })
      .mockImplementationOnce(async (_id, _content, callbacks) => {
        callbacks.onDelta('Đã trả lời.')
        callbacks.onDone({ messageId: 'm-3', finishReason: 'stop' })
      })

    const wrapper = mount(ChatPage)
    await flushPromises()

    await wrapper.find('textarea').setValue('Gợi ý cà phê phố cổ')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(wrapper.text()).toContain('Trợ lý phản hồi quá lâu.')
    await wrapper.find('.retry-inline').trigger('click')
    await flushPromises()

    expect(streamSpy).toHaveBeenCalledTimes(2)
    expect(wrapper.text()).toContain('Đã trả lời.')
    expect(wrapper.findAll('.is-user')).toHaveLength(1)
  })

  it('restores_saved_conversation_from_session_storage', async () => {
    window.sessionStorage.setItem('et_current_conversation_id', 'conv-saved')
    vi.spyOn(conversationsApi, 'getConversation').mockResolvedValue({
      conversationId: 'conv-saved',
      title: 'Gợi ý Hà Nội',
      createdAt: '2026-12-21T09:00:00Z',
      updatedAt: '2026-12-21T09:01:00Z',
      messages: [
        {
          messageId: 'm-user',
          role: 'user',
          content: 'Gợi ý lịch trình 1 ngày ở Hà Nội',
          sequenceNumber: 1,
          createdAt: '2026-12-21T09:00:00Z',
        },
        {
          messageId: 'm-assistant',
          role: 'assistant',
          content: 'Bạn có thể bắt đầu từ phố cổ.',
          sequenceNumber: 2,
          createdAt: '2026-12-21T09:01:00Z',
        },
      ],
    })

    const wrapper = mount(ChatPage)
    await flushPromises()

    expect(wrapper.text()).toContain('Gợi ý lịch trình 1 ngày ở Hà Nội')
    expect(wrapper.text()).toContain('Bạn có thể bắt đầu từ phố cổ.')
    expect(wrapper.text()).not.toContain('Khám phá Hà Nội')
  })

  it('restore_failure_does_not_create_new_conversation_from_suggestion', async () => {
    window.sessionStorage.setItem('et_current_conversation_id', 'conv-saved')
    vi.spyOn(conversationsApi, 'getConversation').mockRejectedValue(
      new ApiError('HTTP_503', 503),
    )
    const createSpy = vi.spyOn(conversationsApi, 'createConversation').mockResolvedValue({
      conversationId: 'conv-new',
      title: null,
      createdAt: '2026-12-21T09:00:00Z',
    })
    vi.spyOn(conversationsApi, 'streamConversationMessage').mockResolvedValue()

    const wrapper = mount(ChatPage)
    await flushPromises()

    expect(wrapper.find('.retry-inline').exists()).toBe(true)
    const chip = wrapper.find('.suggestion-chip')
    if (chip.exists()) {
      await chip.trigger('click')
      await flushPromises()
    }

    expect(createSpy).not.toHaveBeenCalled()
    expect(window.sessionStorage.getItem('et_current_conversation_id')).toBe('conv-saved')
  })

  it('new_conversation_after_restore_failure_unlocks_composer', async () => {
    window.sessionStorage.setItem('et_current_conversation_id', 'conv-saved')
    vi.spyOn(conversationsApi, 'getConversation').mockRejectedValue(
      new ApiError('HTTP_503', 503),
    )

    const wrapper = mount(ChatPage)
    await flushPromises()
    expect(wrapper.find('textarea').attributes('disabled')).toBeDefined()

    await wrapper.find('.new-chat-button').trigger('click')
    await flushPromises()

    expect(wrapper.find('textarea').attributes('disabled')).toBeUndefined()
  })

  it('shows_trip_context_card_after_context_event_and_resets_on_new_conversation', async () => {
    vi.spyOn(conversationsApi, 'createConversation').mockResolvedValue({
      conversationId: 'conv-ctx',
      title: null,
      createdAt: '2026-12-21T09:00:00Z',
    })
    vi.spyOn(conversationsApi, 'streamConversationMessage').mockImplementation(
      async (_id, _content, callbacks) => {
        callbacks.onContext?.({
          intent: 'plan_trip',
          tripContext: {
            destination: 'Hà Nội',
            durationDays: 2,
            budgetVnd: 3_000_000,
            partyType: 'solo',
            partySize: 1,
            clarificationRounds: 0,
            status: 'ready',
            assumedSlots: [],
          },
          missingSlots: [],
        })
        callbacks.onDelta('Lịch trình gợi ý.')
        callbacks.onDone({ messageId: 'm-1', finishReason: 'stop' })
      },
    )

    const wrapper = mount(ChatPage)
    await flushPromises()

    await wrapper.find('.suggestion-chip').trigger('click')
    await flushPromises()

    expect(wrapper.text()).toContain('Thông tin chuyến đi')
    expect(wrapper.text()).toContain('3.000.000 ₫')

    await wrapper.find('.new-chat-button').trigger('click')
    await flushPromises()

    expect(wrapper.text()).not.toContain('Thông tin chuyến đi')
  })

  it('restores_trip_context_from_get', async () => {
    window.sessionStorage.setItem('et_current_conversation_id', 'conv-saved')
    vi.spyOn(conversationsApi, 'getConversation').mockResolvedValue({
      conversationId: 'conv-saved',
      title: 'Hà Nội 2 ngày',
      createdAt: '2026-12-21T09:00:00Z',
      updatedAt: '2026-12-21T09:01:00Z',
      tripContext: {
        destination: 'Hà Nội',
        durationDays: 2,
        budgetVnd: null,
        partyType: null,
        partySize: null,
        clarificationRounds: 1,
        status: 'collecting',
        assumedSlots: [],
      },
      messages: [
        {
          messageId: 'm-1',
          role: 'user',
          content: 'Đi Hà Nội 2 ngày',
          sequenceNumber: 1,
          createdAt: '2026-12-21T09:00:00Z',
        },
      ],
    })

    const wrapper = mount(ChatPage)
    await flushPromises()

    expect(wrapper.text()).toContain('Thông tin chuyến đi')
    expect(wrapper.text()).toContain('2 ngày')
    expect(wrapper.text()).toContain('Chưa có')
  })

  it('reverts_trip_context_when_stream_errors', async () => {
    vi.spyOn(conversationsApi, 'createConversation').mockResolvedValue({
      conversationId: 'conv-err',
      title: null,
      createdAt: '2026-12-21T09:00:00Z',
    })
    vi.spyOn(conversationsApi, 'streamConversationMessage').mockImplementation(
      async (_id, _content, callbacks) => {
        callbacks.onContext?.({
          intent: 'plan_trip',
          tripContext: {
            destination: 'Hà Nội',
            durationDays: 2,
            budgetVnd: null,
            partyType: null,
            partySize: null,
            clarificationRounds: 1,
            status: 'collecting',
            assumedSlots: [],
          },
          missingSlots: ['budget', 'party'],
        })
        callbacks.onError({
          code: 'LLM_TIMEOUT',
          message: 'Quá thời gian',
          retryable: true,
        })
      },
    )

    const wrapper = mount(ChatPage)
    await flushPromises()

    await wrapper.find('.suggestion-chip').trigger('click')
    await flushPromises()

    expect(wrapper.text()).not.toContain('Thông tin chuyến đi')
    expect(wrapper.text()).toContain('Quá thời gian')
  })

  it('reverts_trip_context_when_stream_throws_after_context_event', async () => {
    vi.spyOn(conversationsApi, 'createConversation').mockResolvedValue({
      conversationId: 'conv-throw',
      title: null,
      createdAt: '2026-12-21T09:00:00Z',
    })
    vi.spyOn(conversationsApi, 'streamConversationMessage').mockImplementation(
      async (_id, _content, callbacks) => {
        callbacks.onContext?.({
          intent: 'plan_trip',
          tripContext: {
            destination: 'Hà Nội',
            durationDays: 2,
            budgetVnd: null,
            partyType: null,
            partySize: null,
            clarificationRounds: 1,
            status: 'collecting',
            assumedSlots: [],
          },
          missingSlots: ['budget', 'party'],
        })
        throw new Error('network')
      },
    )

    const wrapper = mount(ChatPage)
    await flushPromises()

    await wrapper.find('.suggestion-chip').trigger('click')
    await flushPromises()

    expect(wrapper.text()).not.toContain('Thông tin chuyến đi')
    expect(wrapper.text()).toContain('Mất kết nối tới máy chủ')
  })

  it('non_retryable_error_hides_retry_button', async () => {
    vi.spyOn(conversationsApi, 'createConversation').mockResolvedValue({
      conversationId: 'conv-no-retry',
      title: null,
      createdAt: '2026-12-21T09:00:00Z',
    })
    vi.spyOn(conversationsApi, 'streamConversationMessage').mockImplementation(
      async (_id, _content, callbacks) => {
        callbacks.onError({
          code: 'INTERNAL',
          message: 'Phản hồi quá dài nên chưa được lưu.',
          retryable: false,
        })
      },
    )

    const wrapper = mount(ChatPage)
    await flushPromises()

    await wrapper.find('textarea').setValue('Kể thật dài về Hà Nội')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(wrapper.text()).toContain('Phản hồi quá dài nên chưa được lưu.')
    expect(wrapper.find('.retry-inline').exists()).toBe(false)
  })

  it('composer_label_stays_gui_when_restore_locks_input', async () => {
    window.sessionStorage.setItem('et_current_conversation_id', 'conv-saved')
    vi.spyOn(conversationsApi, 'getConversation').mockRejectedValue(
      new ApiError('HTTP_503', 503),
    )

    const wrapper = mount(ChatPage)
    await flushPromises()

    expect(wrapper.find('textarea').attributes('disabled')).toBeDefined()
    expect(wrapper.find('.send-button').text()).toBe('Gửi')
    expect(wrapper.text()).not.toContain('Đang gửi…')
  })
})
