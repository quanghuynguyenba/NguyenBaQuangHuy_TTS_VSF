<script setup lang="ts">
import { computed } from 'vue'
import type { TripContext } from '../api/conversations'

const props = defineProps<{
  context: TripContext
  missingSlots?: string[]
}>()

const vndFormatter = new Intl.NumberFormat('vi-VN')

const statusLabel = computed(() =>
  props.context.status === 'ready' ? 'Đã đủ thông tin' : 'Đang hỏi thêm để lên lịch sát hơn',
)

const isAssumed = (slot: string): boolean => props.context.assumedSlots.includes(slot)

const destinationText = computed(() => props.context.destination ?? 'Chưa có')
const durationText = computed(() =>
  props.context.durationDays !== null ? `${props.context.durationDays} ngày` : 'Chưa có',
)
const budgetText = computed(() =>
  props.context.budgetVnd !== null ? `${vndFormatter.format(props.context.budgetVnd)} ₫` : 'Chưa có',
)
const partyText = computed(() => {
  if (props.context.partyType === 'solo') {
    return 'Một mình'
  }
  if (props.context.partyType === 'group') {
    return props.context.partySize !== null ? `Nhóm ${props.context.partySize} người` : 'Đi nhóm'
  }
  return 'Chưa có'
})
</script>

<template>
  <section class="trip-card" aria-label="Thông tin chuyến đi">
    <header class="trip-card-header">
      <h2>Thông tin chuyến đi</h2>
      <span class="trip-status" :data-status="context.status">{{ statusLabel }}</span>
    </header>

    <dl class="slot-grid">
      <div class="slot-item">
        <dt>Điểm đến</dt>
        <dd :class="{ 'is-missing': context.destination === null }">
          <span>{{ destinationText }}</span>
          <span v-if="isAssumed('destination')" class="assumed-tag">Giả định</span>
        </dd>
      </div>

      <div class="slot-item">
        <dt>Thời lượng</dt>
        <dd :class="{ 'is-missing': context.durationDays === null }">
          <span>{{ durationText }}</span>
          <span v-if="isAssumed('duration')" class="assumed-tag">Giả định</span>
        </dd>
      </div>

      <div class="slot-item">
        <dt>Ngân sách</dt>
        <dd :class="{ 'is-missing': context.budgetVnd === null }">
          <span>{{ budgetText }}</span>
          <span v-if="isAssumed('budget')" class="assumed-tag">Giả định</span>
        </dd>
      </div>

      <div class="slot-item">
        <dt>Đi cùng</dt>
        <dd :class="{ 'is-missing': context.partyType === null }">
          <span>{{ partyText }}</span>
          <span v-if="isAssumed('party')" class="assumed-tag">Giả định</span>
        </dd>
      </div>
    </dl>
  </section>
</template>

<style scoped>
.trip-card {
  margin-top: 0.85rem;
  padding: 0.8rem 0.95rem;
  border: 1px solid #d7d2c7;
  border-radius: 0.9rem;
  background: #ffffff;
}

.trip-card-header {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  align-items: baseline;
  gap: 0.35rem 0.75rem;
  margin-bottom: 0.65rem;
}

.trip-card-header h2 {
  margin: 0;
  font-size: 0.88rem;
  font-weight: 700;
  color: #0f3636;
}

.trip-status {
  font-size: 0.76rem;
  font-weight: 600;
  color: #8a5a00;
}

.trip-status[data-status='ready'] {
  color: #0f766e;
}

.slot-grid {
  margin: 0;
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 0.55rem 0.75rem;
}

.slot-item {
  min-width: 0;
}

dt {
  font-size: 0.72rem;
  color: #4f6264;
  margin-bottom: 0.1rem;
}

dd {
  margin: 0;
  font-size: 0.88rem;
  font-weight: 600;
  color: #162426;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.35rem;
  overflow-wrap: anywhere;
}

dd.is-missing {
  color: #7c898b;
  font-weight: 500;
}

.assumed-tag {
  font-size: 0.68rem;
  font-weight: 600;
  color: #0f4c4c;
  background: #e6f2f0;
  border-radius: 999px;
  padding: 0.1rem 0.45rem;
}

@media (min-width: 640px) {
  .slot-grid {
    grid-template-columns: repeat(4, minmax(0, 1fr));
  }
}
</style>
