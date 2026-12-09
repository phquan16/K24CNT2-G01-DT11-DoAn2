let csrfToken = null

export class UnauthorizedError extends Error {
  constructor() {
    super('Bạn cần đăng nhập bằng tài khoản nhân viên.')
  }
}

async function parseError(res) {
  try {
    const data = await res.json()
    return data.error || data.title || 'Yêu cầu thất bại.'
  } catch {
    return `Yêu cầu thất bại (${res.status}).`
  }
}

async function request(url, options = {}) {
  const res = await fetch(url, { credentials: 'same-origin', ...options })
  if (res.status === 401) throw new UnauthorizedError()
  if (!res.ok) throw new Error(await parseError(res))
  return res.json()
}

async function csrf() {
  if (csrfToken) return csrfToken
  const res = await fetch('/api/auth/csrf', { credentials: 'same-origin' })
  if (!res.ok) throw new Error('Không lấy được token CSRF.')
  csrfToken = (await res.json()).token
  return csrfToken
}

export function getDashboard(from, to) {
  const params = new URLSearchParams({ from, to })
  return request(`/api/dashboard?${params}`)
}

export function getQueue() {
  return request('/api/kitchen/queue')
}

export function getReady() {
  return request('/api/kitchen/ready')
}

export async function setItemStatus(id, status) {
  const token = await csrf()
  return request(`/api/kitchen/items/${id}/status`, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      'X-CSRF-TOKEN': token
    },
    body: JSON.stringify({ status })
  })
}
