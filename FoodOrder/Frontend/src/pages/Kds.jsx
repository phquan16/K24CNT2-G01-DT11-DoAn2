import { useCallback, useEffect, useRef, useState } from 'react'
import * as signalR from '@microsoft/signalr'
import { getQueue, getReady, setItemStatus, UnauthorizedError } from '../api.js'

const NEW = 'Mới'
const COOKING = 'Đang chế biến'
const DONE = 'Đã xong'
const CANCELED = 'Hủy'

export default function Kds() {
  const [queue, setQueue] = useState([])
  const [ready, setReady] = useState([])
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(null)
  const timer = useRef(null)

  const load = useCallback(async () => {
    try {
      const [nextQueue, nextReady] = await Promise.all([getQueue(), getReady()])
      setQueue(nextQueue)
      setReady(nextReady)
      setError('')
    } catch (err) {
      setError(err instanceof UnauthorizedError ? 'Vui lòng đăng nhập bằng tài khoản Bếp/Admin.' : err.message)
    }
  }, [])

  useEffect(() => {
    load()
    const connection = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/orders')
      .withAutomaticReconnect()
      .build()
    connection.on('ordersChanged', () => {
      clearTimeout(timer.current)
      timer.current = setTimeout(load, 400)
    })
    connection.start().catch(() => {})
    return () => {
      clearTimeout(timer.current)
      connection.stop()
    }
  }, [load])

  const update = async (row, status) => {
    if (status === CANCELED && !window.confirm(`Hủy món ${row.productName}? Tồn kho sẽ được hoàn.`)) return
    setBusy(row.orderDetailId)
    try {
      await setItemStatus(row.orderDetailId, status)
      await load()
    } catch (err) {
      setError(err.message)
    } finally {
      setBusy(null)
    }
  }

  return (
    <section>
      <div className="toolbar">
        <div className="card-title">Hàng đợi bếp ({queue.length})</div>
        <button className="primary" onClick={load}>Làm mới</button>
        <span className="live">● realtime</span>
      </div>

      {error && <div className="alert">{error}</div>}

      <div className="card">
        <table>
          <thead>
            <tr>
              <th>Bàn / Đơn</th>
              <th>Món</th>
              <th>SL</th>
              <th>Trạng thái</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {queue.map((row) => (
              <tr key={row.orderDetailId}>
                <td>
                  <div className="strong">{row.tableName}</div>
                  <div className="muted">{row.orderCode} · {new Date(row.createdAt).toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' })}</div>
                </td>
                <td>
                  <div>{row.productName}</div>
                  {row.selectedOptions && <div className="muted">{row.selectedOptions}</div>}
                  {row.note && <div className="danger">Ghi chú: {row.note}</div>}
                </td>
                <td>{row.quantity}</td>
                <td>
                  <span className={row.itemStatus === COOKING ? 'badge warn' : 'badge'}>{row.itemStatus}</span>
                </td>
                <td className="actions">
                  {row.itemStatus === NEW && (
                    <button className="primary" disabled={busy === row.orderDetailId} onClick={() => update(row, COOKING)}>
                      Bắt đầu
                    </button>
                  )}
                  {row.itemStatus === COOKING && (
                    <button className="success" disabled={busy === row.orderDetailId} onClick={() => update(row, DONE)}>
                      Hoàn thành
                    </button>
                  )}
                  <button className="ghost danger" disabled={busy === row.orderDetailId} onClick={() => update(row, CANCELED)}>
                    Hủy
                  </button>
                </td>
              </tr>
            ))}
            {queue.length === 0 && (
              <tr><td colSpan="5" className="muted">Không có món đang chờ.</td></tr>
            )}
          </tbody>
        </table>
      </div>

      <div className="card">
        <div className="card-title">Chờ phục vụ ({ready.length})</div>
        <ul className="list">
          {ready.map((row) => (
            <li key={row.orderDetailId}>
              <span className="strong">{row.productName} ×{row.quantity}</span>
              <span className="muted">{row.tableName} · {row.orderCode}</span>
              <span className="badge success">Đã xong</span>
            </li>
          ))}
          {ready.length === 0 && <li className="muted">Chưa có món nào xong.</li>}
        </ul>
      </div>
    </section>
  )
}
