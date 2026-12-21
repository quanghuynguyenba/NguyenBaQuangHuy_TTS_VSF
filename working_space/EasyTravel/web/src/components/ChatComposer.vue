<script setup lang="ts">
import { ref } from 'vue'

const props = defineProps<{
  disabled?: boolean
  busy?: boolean
}>()

const emit = defineEmits<{
  send: [content: string]
}>()

const draft = ref('')

function submit(): void {
  const value = draft.value.trim()
  if (!value || props.disabled) {
    return
  }

  emit('send', value)
  draft.value = ''
}

function onKeydown(event: KeyboardEvent): void {
  if (event.key === 'Enter' && !event.shiftKey) {
    event.preventDefault()
    submit()
  }
}
</script>

<template>
  <form class="composer" @submit.prevent="submit">
    <label for="chat-input" class="sr-only">Nhập câu hỏi về chuyến đi Hà Nội</label>
    <textarea
      id="chat-input"
      v-model="draft"
      rows="1"
      maxlength="4000"
      placeholder="Hỏi về lịch trình, quán ăn, điểm tham quan Hà Nội..."
      :disabled="disabled"
      @keydown="onKeydown"
    />
    <button type="submit" class="send-button" :disabled="disabled || !draft.trim()">
      {{ busy ? 'Đang gửi…' : 'Gửi' }}
    </button>
  </form>
</template>

<style scoped>
.composer {
  display: flex;
  align-items: flex-end;
  gap: 0.6rem;
  padding: 0.65rem;
  background: #ffffff;
  border: 1px solid #d7d2c7;
  border-radius: 1rem;
  box-shadow: 0 2px 10px rgba(15, 35, 36, 0.05);
}

.composer:focus-within {
  border-color: #0f766e;
  box-shadow: 0 0 0 3px rgba(15, 118, 110, 0.14);
}

textarea {
  flex: 1;
  min-height: 2.5rem;
  max-height: 8rem;
  padding: 0.5rem 0.25rem;
  border: none;
  resize: none;
  background: transparent;
  color: #162426;
  font: inherit;
  font-size: 0.96rem;
  line-height: 1.45;
  outline: none;
}

.send-button {
  min-height: 44px;
  min-width: 72px;
  padding: 0 1rem;
  border: none;
  border-radius: 0.75rem;
  background: #0f4c4c;
  color: #f8faf9;
  font: inherit;
  font-size: 0.92rem;
  font-weight: 600;
  cursor: pointer;
}

.send-button:hover:not(:disabled) {
  background: #0d3f3f;
}

.send-button:disabled {
  opacity: 0.45;
  cursor: not-allowed;
}

.sr-only {
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip: rect(0, 0, 0, 0);
}
</style>
