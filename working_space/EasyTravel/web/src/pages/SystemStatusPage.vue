<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { ensureGuestSession } from '../api/guestSession'
import { fetchHealth, type HealthReport } from '../api/health'
import HealthBadge from '../components/HealthBadge.vue'

type GuestSessionState = 'loading' | 'ready' | 'error'

const report = ref<HealthReport | null>(null)
const isLoading = ref(false)
const errorMessage = ref<string | null>(null)
const guestSessionState = ref<GuestSessionState>('loading')

const guestSessionLabels: Record<GuestSessionState, string> = {
  loading: 'Đang tạo…',
  ready: 'Sẵn sàng',
  error: 'Chưa tạo được',
}

const checkLabels: Record<string, string> = {
  database: 'Cơ sở dữ liệu',
  agent: 'Trợ lý AI',
}

function getCheckLabel(name: string): string {
  return checkLabels[name] ?? name
}

async function loadHealth(): Promise<void> {
  isLoading.value = true
  errorMessage.value = null
  try {
    report.value = await fetchHealth()
  } catch {
    report.value = null
    errorMessage.value = 'Không kết nối được máy chủ'
  } finally {
    isLoading.value = false
  }
}

async function loadGuestSession(): Promise<void> {
  guestSessionState.value = 'loading'
  try {
    await ensureGuestSession()
    guestSessionState.value = 'ready'
  } catch {
    guestSessionState.value = 'error'
  }
}

function refreshAll(): void {
  void loadHealth()
  void loadGuestSession()
}

onMounted(() => {
  refreshAll()
})
</script>

<template>
  <main class="status-page">
    <section class="status-card">
      <header class="status-header">
        <p class="eyebrow">Easy Travel</p>
        <h1>Trạng thái hệ thống</h1>
      </header>

      <p v-if="isLoading" class="state-message">Đang kiểm tra trạng thái...</p>

      <div v-else-if="errorMessage" class="error-box" role="alert">
        <p>{{ errorMessage }}</p>
      </div>

      <template v-else-if="report">
        <div class="overall-row">
          <span class="overall-label">Tổng thể</span>
          <HealthBadge :status="report.status" />
        </div>

        <ul class="check-list">
          <li v-for="(status, name) in report.checks" :key="name" class="check-item">
            <span class="check-name">{{ getCheckLabel(String(name)) }}</span>
            <HealthBadge :status="status" />
          </li>
        </ul>

        <p class="duration">Thời gian phản hồi: {{ report.durationMs }} ms</p>
      </template>

      <div class="session-row">
        <span class="check-name">Phiên khách</span>
        <span class="session-status" :data-state="guestSessionState">
          {{ guestSessionLabels[guestSessionState] }}
        </span>
      </div>

      <button v-if="errorMessage" type="button" class="retry-button" @click="refreshAll">
        Thử lại
      </button>
      <button v-else-if="report" type="button" class="retry-button" @click="refreshAll">
        Kiểm tra lại
      </button>
    </section>
  </main>
</template>

<style scoped>
.status-page {
  min-height: 100vh;
  display: flex;
  justify-content: center;
  align-items: flex-start;
  padding: 1.5rem 1rem;
  background-color: #f8fafc;
  color: #0f172a;
  font-family: system-ui, -apple-system, BlinkMacSystemFont, 'Segoe UI', sans-serif;
}

.status-card {
  width: 100%;
  max-width: 28rem;
  background: #ffffff;
  border: 1px solid #e2e8f0;
  border-radius: 1rem;
  padding: 1.5rem;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.08);
}

.eyebrow {
  margin: 0 0 0.25rem;
  font-size: 0.875rem;
  font-weight: 600;
  color: #0284c7;
}

h1 {
  margin: 0 0 1.25rem;
  font-size: 1.5rem;
}

.overall-row,
.check-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 0.75rem;
}

.overall-row {
  padding: 0.75rem 0;
  border-bottom: 1px solid #e2e8f0;
  font-weight: 600;
}

.check-list {
  list-style: none;
  margin: 0.75rem 0 1rem;
  padding: 0;
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
}

.duration,
.state-message {
  margin: 0 0 1rem;
  font-size: 0.875rem;
  color: #475569;
}

.session-row {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 0.75rem;
  padding: 0.75rem 0;
  margin-bottom: 1rem;
  border-top: 1px solid #e2e8f0;
  font-size: 0.875rem;
}

.session-status {
  font-weight: 600;
  color: #0369a1;
}

.session-status[data-state='ready'] {
  color: #15803d;
}

.session-status[data-state='error'] {
  color: #991b1b;
}

.error-box p {
  margin: 0 0 1rem;
  color: #991b1b;
  font-weight: 500;
}

.retry-button {
  width: 100%;
  min-height: 44px;
  border: none;
  border-radius: 0.75rem;
  background-color: #0284c7;
  color: #ffffff;
  font-size: 1rem;
  font-weight: 600;
  cursor: pointer;
}

.retry-button:hover {
  background-color: #0369a1;
}
</style>
