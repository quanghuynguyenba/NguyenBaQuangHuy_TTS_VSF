import { flushPromises, mount } from '@vue/test-utils'
import { afterEach, describe, expect, it, vi } from 'vitest'
import * as guestSessionApi from '../../api/guestSession'
import * as healthApi from '../../api/health'
import SystemStatusPage from '../SystemStatusPage.vue'

describe('SystemStatusPage', () => {
  afterEach(() => {
    guestSessionApi.resetGuestSessionCache()
    vi.restoreAllMocks()
  })

  it('shows_overall_and_each_check', async () => {
    vi.spyOn(guestSessionApi, 'ensureGuestSession').mockResolvedValue({
      guestId: 'g-1',
      expiresAt: '2027-01-20T00:00:00Z',
    })
    vi.spyOn(healthApi, 'fetchHealth').mockResolvedValue({
      status: 'Degraded',
      checks: { database: 'Healthy', agent: 'Unhealthy' },
      durationMs: 42,
    })

    const wrapper = mount(SystemStatusPage)
    await flushPromises()

    expect(wrapper.text()).toContain('Hoạt động hạn chế')
    expect(wrapper.text()).toContain('Cơ sở dữ liệu')
    expect(wrapper.text()).toContain('Trợ lý AI')
    expect(wrapper.text()).toContain('Hoạt động tốt')
    expect(wrapper.text()).toContain('Gián đoạn')
    expect(wrapper.text()).toContain('Phiên khách')
    expect(wrapper.text()).toContain('Sẵn sàng')
    expect(wrapper.text()).not.toContain('g-1')
  })

  it('shows_health_even_when_guest_session_fails', async () => {
    vi.spyOn(guestSessionApi, 'ensureGuestSession').mockRejectedValue(new Error('NETWORK_ERROR'))
    vi.spyOn(healthApi, 'fetchHealth').mockResolvedValue({
      status: 'Healthy',
      checks: { database: 'Healthy', agent: 'Healthy' },
      durationMs: 12,
    })

    const wrapper = mount(SystemStatusPage)
    await flushPromises()

    expect(wrapper.text()).toContain('Hoạt động tốt')
    expect(wrapper.text()).toContain('Phiên khách')
    expect(wrapper.text()).toContain('Chưa tạo được')
  })

  it('shows_unhealthy_from_503_body_without_network_error', async () => {
    vi.spyOn(healthApi, 'fetchHealth').mockResolvedValue({
      status: 'Unhealthy',
      checks: { database: 'Unhealthy', agent: 'Unhealthy' },
      durationMs: 3011,
    })

    const wrapper = mount(SystemStatusPage)
    await flushPromises()

    expect(wrapper.text()).toContain('Gián đoạn')
    expect(wrapper.text()).toContain('Cơ sở dữ liệu')
    expect(wrapper.text()).not.toContain('Không kết nối được máy chủ')
  })

  it('shows_error_and_retry_on_network_error', async () => {
    vi.spyOn(healthApi, 'fetchHealth').mockRejectedValue(new Error('NETWORK_ERROR'))

    const wrapper = mount(SystemStatusPage)
    await flushPromises()

    expect(wrapper.text()).toContain('Không kết nối được máy chủ')
    expect(wrapper.find('button').text()).toBe('Thử lại')
  })

  it('shows_guest_session_even_when_health_request_fails', async () => {
    vi.spyOn(guestSessionApi, 'ensureGuestSession').mockResolvedValue({
      guestId: 'g-1',
      expiresAt: '2027-01-20T00:00:00Z',
    })
    vi.spyOn(healthApi, 'fetchHealth').mockRejectedValue(new Error('NETWORK_ERROR'))

    const wrapper = mount(SystemStatusPage)
    await flushPromises()

    expect(wrapper.text()).toContain('Không kết nối được máy chủ')
    expect(wrapper.text()).toContain('Phiên khách')
    expect(wrapper.text()).toContain('Sẵn sàng')
    expect(wrapper.text()).not.toContain('g-1')
  })

  it('retry_calls_fetch_again', async () => {
    const fetchSpy = vi
      .spyOn(healthApi, 'fetchHealth')
      .mockRejectedValueOnce(new Error('NETWORK_ERROR'))
      .mockResolvedValueOnce({
        status: 'Healthy',
        checks: { database: 'Healthy', agent: 'Healthy' },
        durationMs: 10,
      })

    const wrapper = mount(SystemStatusPage)
    await flushPromises()

    await wrapper.find('button').trigger('click')
    await flushPromises()

    expect(fetchSpy).toHaveBeenCalledTimes(2)
    expect(wrapper.text()).toContain('Hoạt động tốt')
  })

  it('retry_retries_guest_session_after_failure', async () => {
    const sessionSpy = vi
      .spyOn(guestSessionApi, 'ensureGuestSession')
      .mockRejectedValueOnce(new Error('NETWORK_ERROR'))
      .mockResolvedValueOnce({
        guestId: 'g-2',
        expiresAt: '2027-01-20T00:00:00Z',
      })
    vi.spyOn(healthApi, 'fetchHealth').mockResolvedValue({
      status: 'Healthy',
      checks: { database: 'Healthy', agent: 'Healthy' },
      durationMs: 10,
    })

    const wrapper = mount(SystemStatusPage)
    await flushPromises()

    expect(wrapper.text()).toContain('Chưa tạo được')

    await wrapper.find('button').trigger('click')
    await flushPromises()

    expect(sessionSpy).toHaveBeenCalledTimes(2)
    expect(wrapper.text()).toContain('Sẵn sàng')
    expect(wrapper.text()).not.toContain('g-2')
  })
})
