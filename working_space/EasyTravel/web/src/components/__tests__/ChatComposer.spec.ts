import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import ChatComposer from '../ChatComposer.vue'

describe('ChatComposer', () => {
  it('shows_dang_gui_only_when_busy', async () => {
    const idle = mount(ChatComposer, { props: { disabled: true, busy: false } })
    expect(idle.find('.send-button').text()).toBe('Gửi')

    const busy = mount(ChatComposer, { props: { disabled: true, busy: true } })
    expect(busy.find('.send-button').text()).toBe('Đang gửi…')
  })
})
