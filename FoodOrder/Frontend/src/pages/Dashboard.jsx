import { useCallback, useEffect, useRef, useState } from 'react'
import * as signalR from '@microsoft/signalr'
import { getDashboard, UnauthorizedError } from '../api.js'

const money = (value) => `${Number(value || 0).toLocaleString('vi-VN')} đ`
const dateInput = (date) => {
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60000)
  return local.toISOString().slice(0, 10)
}

export default function Dashboard() {
  const today = new Date()
  const [from, setFrom] = useState(dateInput(new Date(today.getTime() - 6 * 86400000)))
  const [to, setTo] = useState(dateInput(today))
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)
  const timer = useRef(null)

  const load = useCallback(async (fromValue, toValue) => {
    setLoading(true)
    setError('')
    try {
      setData(await getDashboard(fromValue, toValue))
    } catch (err) {
      setError(err instanceof UnauthorizedError ? 'Vui lòng đăng nhập bằng tài khoản Admin.' : err.message)
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    load(from, to)
    const connection = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/orders')
      .withAutomaticReconnect()
      .build()
    connection.on('ordersChanged', () => {
      clearTimeout(timer.current)
      timer.current = setTimeout(() => load(from, to), 400)
    })
    connection.start().catch(() => {})
    return () => {
      clearTimeout(timer.current)
      connection.stop()
    }
  }, [])

  const maxRevenue = Math.max(1, ...(data?.revenueByDay ?? []).map((row) => Number(row.revenue || 0)))

  return (
    <section>
      <div className="toolbar">
        <label>
          Từ ngày
          <input type="date" value={from} onChange={(event) => setFrom(event.target.value)} />
        </label>
        <label>
          Đến ngày
          <input type="date" value={to} onChange={(event) => setTo(event.target.value)} />
        </label>
        <button className="primary" onClick={() => load(from, to)} disabled={loading}>
          {loading ? 'Đang tải...' : 'Xem báo cáo'}
        </button>
        <span className="live">● realtime</span>
      </div>

      {error && <div className="alert">{error}</div>}
      {!data && !error && <div className="muted">Đang tải dữ liệu...</div>}

      {data && (
        <>
          <div className="kpis">
            <div className="card">
              <div className="label">Doanh thu đã thanh toán</div>
              <div className="value">{money(data.revenueInRange)}</div>
            </div>
            <div className="card">
              <div className="label">Đơn đã thanh toán</div>
              <div className="value">{data.paidOrderCount}</div>
            </div>
            <div className="card">
              <div className="label">Đơn đang mở</div>
              <div className="value">{data.openOrderCount}</div>
            </div>
            <div className="card">
              <div className="label">Mặt hàng sắp hết</div>
              <div className="value">{data.lowStockCount}</div>
            </div>
          </div>

          <div className="grid">
            <div className="card wide">
              <div className="card-title">Doanh thu theo ngày</div>
              <div className="bars">
                {data.revenueByDay.map((row) => {
                  const height = Math.max(4, (Number(row.revenue || 0) / maxRevenue) * 100)
                  return (
                    <div className="bar-column" key={row.revenueDate}>
                      <div className="bar-value">{Math.round(Number(row.revenue || 0) / 1000)}k</div>
                      <div className="bar" style={{ height: `${height}%` }} title={money(row.revenue)} />
                      <div className="bar-label">{new Date(row.revenueDate).toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit' })}</div>
                    </div>
                  )
                })}
                {data.revenueByDay.length === 0 && <div className="muted">Chưa có dữ liệu.</div>}
              </div>
            </div>

            <div className="card">
              <div className="card-title">Top món bán chạy</div>
              <table>
                <thead>
                  <tr><th>Món</th><th>SL</th><th>Doanh thu</th></tr>
                </thead>
                <tbody>
                  {data.topProducts.map((row) => (
                    <tr key={row.productId}>
                      <td>{row.productName}</td>
                      <td>{row.totalQty}</td>
                      <td>{money(row.totalRevenue)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="card">
              <div className="card-title">Cảnh báo tồn kho</div>
              <ul className="list">
                {data.lowStock.map((row) => (
                  <li key={`${row.itemType}-${row.itemId}`}>
                    <span>{row.itemName}</span>
                    <span className="badge">{row.itemType}</span>
                    <span className="danger">{row.currentQty} / {row.thresholdQty}</span>
                  </li>
                ))}
                {data.lowStock.length === 0 && <li className="muted">Không có cảnh báo.</li>}
              </ul>
            </div>
          </div>
        </>
      )}
    </section>
  )
}
