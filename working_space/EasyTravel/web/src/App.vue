<script setup lang="ts">
import { computed } from 'vue'
import ChatPage from './pages/ChatPage.vue'
import SystemStatusPage from './pages/SystemStatusPage.vue'

const isStatusRoute = computed(() => window.location.pathname === '/status')
</script>

<template>
  <SystemStatusPage v-if="isStatusRoute" />
  <ChatPage v-else />
</template>
