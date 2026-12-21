import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import TripContextCard from '../TripContextCard.vue'

describe('TripContextCard', () => {
  it('renders_four_slots_with_vnd_format', () => {
    const wrapper = mount(TripContextCard, {
      props: {
        context: {
          destination: 'Hà Nội',
          durationDays: 2,
          budgetVnd: 3_000_000,
          partyType: 'group',
          partySize: 4,
          clarificationRounds: 0,
          status: 'ready',
          assumedSlots: [],
        },
      },
    })

    expect(wrapper.text()).toContain('Thông tin chuyến đi')
    expect(wrapper.text()).toContain('Đã đủ thông tin')
    expect(wrapper.text()).toContain('Hà Nội')
    expect(wrapper.text()).toContain('2 ngày')
    expect(wrapper.text()).toContain('3.000.000 ₫')
    expect(wrapper.text()).toContain('Nhóm 4 người')
  })

  it('shows_missing_as_chua_co', () => {
    const wrapper = mount(TripContextCard, {
      props: {
        context: {
          destination: null,
          durationDays: null,
          budgetVnd: null,
          partyType: null,
          partySize: null,
          clarificationRounds: 1,
          status: 'collecting',
          assumedSlots: [],
        },
      },
    })

    expect(wrapper.text()).toContain('Đang hỏi thêm để lên lịch sát hơn')
    expect(wrapper.findAll('dd.is-missing')).toHaveLength(4)
  })

  it('marks_assumed_slots', () => {
    const wrapper = mount(TripContextCard, {
      props: {
        context: {
          destination: 'Hà Nội',
          durationDays: 1,
          budgetVnd: 1_000_000,
          partyType: 'solo',
          partySize: 1,
          clarificationRounds: 2,
          status: 'ready',
          assumedSlots: ['duration', 'budget'],
        },
      },
    })

    expect(wrapper.findAll('.assumed-tag')).toHaveLength(2)
    expect(wrapper.text()).toContain('Một mình')
  })

  it('renders_group_without_size_as_di_nhom', () => {
    const wrapper = mount(TripContextCard, {
      props: {
        context: {
          destination: 'Hà Nội',
          durationDays: 2,
          budgetVnd: 2_000_000,
          partyType: 'group',
          partySize: null,
          clarificationRounds: 1,
          status: 'ready',
          assumedSlots: [],
        },
      },
    })

    expect(wrapper.text()).toContain('Đi nhóm')
  })
})
