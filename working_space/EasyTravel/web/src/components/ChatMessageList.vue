<script setup lang="ts">
import { nextTick, ref, watch } from 'vue'
import type { ChatRole } from '../api/conversations'

export interface UiChatMessage {
  id: string
  role: ChatRole
  content: string
  streaming?: boolean
}

const props = defineProps<{
  messages: UiChatMessage[]
}>()

const endRef = ref<HTMLElement | null>(null)

watch(
  () => props.messages.map((m) => `${m.id}:${m.content.length}`).join('|'),
  async () => {
    await nextTick()
    if (typeof endRef.value?.scrollIntoView === 'function') {
      endRef.value.scrollIntoView({ behavior: 'smooth', block: 'end' })
    }
  },
)
</script>

<template>
  <div class="message-list" role="log" aria-live="polite">
    <article
      v-for="msg in messages"
      :key="msg.id"
      class="message-row"
      :class="`is-${msg.role}`"
    >
      <div class="message-bubble">
        <p class="message-label">{{ msg.role === 'user' ? 'Bạn' : 'Easy Travel' }}</p>
        <p class="message-text">
          {{ msg.content }}<span v-if="msg.streaming" class="stream-cursor" aria-hidden="true" />
        </p>
      </div>
    </article>
    <div ref="endRef" />
  </div>
</template>

<style scoped>
.message-list {
  display: flex;
  flex-direction: column;
  gap: 1rem;
  padding: 1rem 0 1.25rem;
}

.message-row {
  display: flex;
}

.message-row.is-user {
  justify-content: flex-end;
}

.message-row.is-assistant {
  justify-content: flex-start;
}

.message-bubble {
  max-width: min(86%, 40rem);
  padding: 0.75rem 0.95rem;
  border-radius: 1rem;
  line-height: 1.55;
  font-size: 0.96rem;
}

.is-user .message-bubble {
  background: #0f4c4c;
  color: #f8faf9;
  border-bottom-right-radius: 0.3rem;
}

.is-assistant .message-bubble {
  background: #ffffff;
  color: #162426;
  border: 1px solid #e2dfd7;
  border-bottom-left-radius: 0.3rem;
}

.message-label {
  margin: 0 0 0.2rem;
  font-size: 0.72rem;
  font-weight: 600;
  letter-spacing: 0.02em;
  opacity: 0.7;
}

.message-text {
  margin: 0;
  white-space: pre-wrap;
  word-break: break-word;
}

.stream-cursor {
  display: inline-block;
  width: 0.45rem;
  height: 1em;
  margin-left: 0.15rem;
  vertical-align: text-bottom;
  background: #0f766e;
  border-radius: 2px;
  animation: blink 0.9s steps(2, start) infinite;
}

@keyframes blink {
  to {
    opacity: 0;
  }
}
</style>
