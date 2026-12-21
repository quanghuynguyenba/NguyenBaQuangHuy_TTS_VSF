<script setup lang="ts">
import { computed } from 'vue'
import type { HealthStatus } from '../api/health'

const props = defineProps<{
  status: HealthStatus
}>()

const labelMap: Record<HealthStatus, string> = {
  Healthy: 'Hoạt động tốt',
  Degraded: 'Hoạt động hạn chế',
  Unhealthy: 'Gián đoạn',
}

const label = computed(() => labelMap[props.status])
const badgeClass = computed(() => `health-badge--${props.status.toLowerCase()}`)
</script>

<template>
  <span class="health-badge" :class="badgeClass">{{ label }}</span>
</template>

<style scoped>
.health-badge {
  display: inline-flex;
  align-items: center;
  border-radius: 9999px;
  padding: 0.25rem 0.75rem;
  font-size: 0.875rem;
  font-weight: 600;
  line-height: 1.25;
}

.health-badge--healthy {
  background-color: #dcfce7;
  color: #166534;
}

.health-badge--degraded {
  background-color: #fef3c7;
  color: #92400e;
}

.health-badge--unhealthy {
  background-color: #fee2e2;
  color: #991b1b;
}
</style>
