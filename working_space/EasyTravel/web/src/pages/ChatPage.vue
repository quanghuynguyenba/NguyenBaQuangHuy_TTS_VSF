<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref } from 'vue'
import {
  createConversation,
  getConversation,
  streamConversationMessage,
  type TripContext,
} from '../api/conversations'
import { ensureGuestSession } from '../api/guestSession'
import { ApiError } from '../api/http'
import ChatComposer from '../components/ChatComposer.vue'
import ChatMessageList, { type UiChatMessage } from '../components/ChatMessageList.vue'
import TripContextCard from '../components/TripContextCard.vue'

const STORAGE_KEY = 'et_current_conversation_id'

const suggestions = [
  'Gợi ý lịch trình 1 ngày ở Hà Nội cho người đi lần đầu',
  'Món ngon quanh phố cổ nên thử buổi sáng',
  'Gợi ý điểm tham quan trong nhà khi Hà Nội trời mưa',
]

const conversationId = ref<string | null>(null)
const messages = ref<UiChatMessage[]>([])
const tripContext = ref<TripContext | null>(null)
const missingSlots = ref<string[]>([])
const isStreaming = ref(false)
const isInitializing = ref(true)
const errorMessage = ref<string | null>(null)
const lastFailedMessage = ref<string | null>(null)
const restoreFailed = ref(false)

let activeAbortController: AbortController | null = null

async function initialize(): Promise<void> {
  isInitializing.value = true
  errorMessage.value = null
  restoreFailed.value = false
  try {
    await ensureGuestSession()
    const savedId = window.sessionStorage.getItem(STORAGE_KEY)
    if (savedId) {
      try {
        const detail = await getConversation(savedId)
        conversationId.value = detail.conversationId
        tripContext.value = detail.tripContext ?? null
        messages.value = detail.messages.map((m) => ({
          id: m.messageId,
          role: m.role,
          content: m.content,
        }))
      } catch (error) {
        if (error instanceof ApiError && error.status === 404) {
          window.sessionStorage.removeItem(STORAGE_KEY)
        } else {
          restoreFailed.value = true
          errorMessage.value = 'Chưa tải được cuộc trò chuyện trước đó. Bạn thử lại nhé.'
        }
      }
    }
  } catch {
    errorMessage.value = 'Chưa khởi tạo được phiên trò chuyện. Bạn thử tải lại trang nhé.'
  } finally {
    isInitializing.value = false
  }
}

async function handleSend(content: string, isRetry = false): Promise<void> {
  if (isStreaming.value) {
    return
  }

  errorMessage.value = null
  lastFailedMessage.value = null
  isStreaming.value = true

  let currentId = conversationId.value
  try {
    await ensureGuestSession()
    if (!currentId) {
      const created = await createConversation()
      currentId = created.conversationId
      conversationId.value = currentId
      window.sessionStorage.setItem(STORAGE_KEY, currentId)
    }
  } catch {
    errorMessage.value = 'Không thể bắt đầu cuộc trò chuyện. Bạn thử lại nhé.'
    lastFailedMessage.value = content
    isStreaming.value = false
    return
  }

  const lastMessage = messages.value[messages.value.length - 1]
  const alreadyHasUserBubble =
    isRetry && lastMessage?.role === 'user' && lastMessage.content === content

  if (!alreadyHasUserBubble) {
    const userTempId = `u-${Date.now()}`
    messages.value.push({ id: userTempId, role: 'user', content })
  }

  const assistantTempId = `a-${Date.now()}`
  messages.value.push({ id: assistantTempId, role: 'assistant', content: '', streaming: true })

  activeAbortController = new AbortController()
  const previousTripContext = tripContext.value
  const previousMissingSlots = [...missingSlots.value]
  let receivedError = false
  let receivedDone = false

  try {
    await streamConversationMessage(
      currentId,
      content,
      {
        onContext: (evt) => {
          tripContext.value = evt.tripContext
          missingSlots.value = evt.missingSlots
        },
        onDelta: (text) => {
          const target = messages.value.find((m) => m.id === assistantTempId)
          if (target) {
            target.content += text
          }
        },
        onDone: ({ messageId }) => {
          receivedDone = true
          const target = messages.value.find((m) => m.id === assistantTempId)
          if (target) {
            target.streaming = false
            if (messageId) {
              target.id = messageId
            }
          }
        },
        onError: (err) => {
          receivedError = true
          tripContext.value = previousTripContext
          missingSlots.value = previousMissingSlots
          messages.value = messages.value.filter((m) => m.id !== assistantTempId)
          errorMessage.value = err.message
          lastFailedMessage.value = err.retryable ? content : null
        },
      },
      activeAbortController.signal,
    )

    if (!receivedDone && !receivedError) {
      receivedError = true
      tripContext.value = previousTripContext
      missingSlots.value = previousMissingSlots
      messages.value = messages.value.filter((m) => m.id !== assistantTempId)
      errorMessage.value = 'Luồng phản hồi bị gián đoạn. Bạn thử gửi lại nhé.'
      lastFailedMessage.value = content
    }
  } catch {
    receivedError = true
    tripContext.value = previousTripContext
    missingSlots.value = previousMissingSlots
    messages.value = messages.value.filter((m) => m.id !== assistantTempId)
    errorMessage.value = 'Mất kết nối tới máy chủ. Bạn thử gửi lại nhé.'
    lastFailedMessage.value = content
  } finally {
    if (!receivedError) {
      const target = messages.value.find((m) => m.id === assistantTempId)
      if (target) {
        target.streaming = false
      }
    }
    activeAbortController = null
    isStreaming.value = false
  }
}

function retryLast(): void {
  if (restoreFailed.value) {
    void initialize()
    return
  }

  const content = lastFailedMessage.value
  if (content) {
    void handleSend(content, true)
  }
}

function startNewConversation(): void {
  activeAbortController?.abort()
  activeAbortController = null
  conversationId.value = null
  messages.value = []
  tripContext.value = null
  missingSlots.value = []
  errorMessage.value = null
  lastFailedMessage.value = null
  restoreFailed.value = false
  window.sessionStorage.removeItem(STORAGE_KEY)
}

onMounted(() => {
  void initialize()
})

onBeforeUnmount(() => {
  activeAbortController?.abort()
})
</script>

<template>
  <div class="chat-shell">
    <header class="chat-header">
      <div class="brand">
        <span class="brand-mark" aria-hidden="true">ET</span>
        <div>
          <h1>Easy Travel</h1>
          <p class="subtitle">Trợ lý du lịch Hà Nội</p>
        </div>
      </div>

      <div class="header-actions">
        <a href="/status" class="status-link">Trạng thái</a>
        <button
          type="button"
          class="new-chat-button"
          :disabled="isStreaming"
          @click="startNewConversation"
        >
          Cuộc trò chuyện mới
        </button>
      </div>
    </header>

    <main class="chat-main">
      <TripContextCard
        v-if="tripContext"
        :context="tripContext"
        :missing-slots="missingSlots"
      />

      <p v-if="isInitializing" class="loading-hint">Đang chuẩn bị cuộc trò chuyện…</p>

      <section v-else-if="messages.length === 0" class="empty-state">
        <h2>Khám phá Hà Nội theo cách của bạn</h2>
        <p>Chọn nhanh một gợi ý bên dưới hoặc nhập câu hỏi bất kỳ về lịch trình, ẩm thực và điểm đến.</p>
        <div class="suggestions">
          <button
            v-for="item in suggestions"
            :key="item"
            type="button"
            class="suggestion-chip"
            :disabled="isStreaming || restoreFailed"
            @click="handleSend(item)"
          >
            {{ item }}
          </button>
        </div>
      </section>

      <ChatMessageList v-else :messages="messages" />

      <div v-if="errorMessage" class="error-banner" role="alert">
        <span>{{ errorMessage }}</span>
        <button
          v-if="lastFailedMessage || restoreFailed"
          type="button"
          class="retry-inline"
          @click="retryLast"
        >
          Thử lại
        </button>
      </div>
    </main>

    <footer class="chat-footer">
      <ChatComposer
        :disabled="isStreaming || isInitializing || restoreFailed"
        :busy="isStreaming"
        @send="handleSend"
      />
    </footer>
  </div>
</template>

<style scoped>
.chat-shell {
  min-height: 100dvh;
  display: flex;
  flex-direction: column;
  background: #f5f2ea;
  color: #162426;
  font-family: system-ui, -apple-system, BlinkMacSystemFont, 'Segoe UI', sans-serif;
}

.chat-header {
  position: sticky;
  top: 0;
  z-index: 10;
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  align-items: center;
  gap: 0.5rem 0.75rem;
  padding: 0.75rem 1rem;
  background: rgba(245, 242, 234, 0.92);
  backdrop-filter: blur(8px);
  border-bottom: 1px solid #e2dfd7;
}

.brand {
  display: flex;
  align-items: center;
  gap: 0.65rem;
}

.brand-mark {
  width: 36px;
  height: 36px;
  border-radius: 10px;
  display: grid;
  place-items: center;
  background: #0f4c4c;
  color: #f5f2ea;
  font-size: 0.85rem;
  font-weight: 700;
  letter-spacing: 0.04em;
}

.brand h1 {
  margin: 0;
  font-size: 1.05rem;
  line-height: 1.2;
}

.subtitle {
  margin: 0;
  font-size: 0.78rem;
  color: #4f6264;
}

.header-actions {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.status-link {
  display: inline-flex;
  align-items: center;
  min-height: 44px;
  padding: 0 0.6rem;
  font-size: 0.82rem;
  color: #4f6264;
  text-decoration: none;
  border-radius: 0.5rem;
  white-space: nowrap;
}

.status-link:hover {
  background: #e9e4d9;
  color: #162426;
}

.new-chat-button {
  min-height: 44px;
  padding: 0 0.85rem;
  border: 1px solid #cfc9bc;
  border-radius: 0.65rem;
  background: #ffffff;
  color: #162426;
  font: inherit;
  font-size: 0.82rem;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
}

.new-chat-button:hover:not(:disabled) {
  border-color: #0f766e;
  color: #0f4c4c;
}

.chat-main {
  flex: 1;
  width: 100%;
  max-width: 48rem;
  margin: 0 auto;
  padding: 0 1rem 1rem;
  display: flex;
  flex-direction: column;
}

.loading-hint {
  margin: 2rem 0;
  text-align: center;
  color: #4f6264;
  font-size: 0.92rem;
}

.empty-state {
  margin: auto 0;
  padding: 2rem 0.25rem;
}

.empty-state h2 {
  margin: 0 0 0.5rem;
  font-size: 1.55rem;
  line-height: 1.25;
  color: #0f3636;
}

.empty-state p {
  margin: 0 0 1.25rem;
  color: #4f6264;
  font-size: 0.96rem;
  line-height: 1.5;
}

.suggestions {
  display: flex;
  flex-direction: column;
  gap: 0.6rem;
}

.suggestion-chip {
  text-align: left;
  min-height: 44px;
  padding: 0.7rem 0.95rem;
  border: 1px solid #d7d2c7;
  border-radius: 0.85rem;
  background: #ffffff;
  color: #162426;
  font: inherit;
  font-size: 0.92rem;
  cursor: pointer;
}

.suggestion-chip:hover:not(:disabled) {
  border-color: #0f766e;
  background: #f0f8f6;
}

.error-banner {
  margin-top: 0.5rem;
  padding: 0.7rem 0.9rem;
  border-radius: 0.75rem;
  border: 1px solid #f0b4b4;
  background: #fdf2f2;
  color: #8b1e1e;
  font-size: 0.88rem;
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 0.75rem;
}

.retry-inline {
  min-height: 44px;
  padding: 0 0.85rem;
  border: 1px solid #d98282;
  border-radius: 0.5rem;
  background: #ffffff;
  color: #8b1e1e;
  font: inherit;
  font-size: 0.82rem;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
}

.chat-footer {
  position: sticky;
  bottom: 0;
  width: 100%;
  max-width: 48rem;
  margin: 0 auto;
  padding: 0.6rem 1rem max(0.85rem, env(safe-area-inset-bottom));
  background: linear-gradient(to top, #f5f2ea 75%, rgba(245, 242, 234, 0));
}

@media (min-width: 640px) {
  .suggestions {
    flex-direction: row;
    flex-wrap: wrap;
  }

  .suggestion-chip {
    flex: 1 1 14rem;
  }
}
</style>
