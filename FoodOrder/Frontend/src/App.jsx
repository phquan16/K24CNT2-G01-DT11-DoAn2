import { useState } from 'react'
import Dashboard from './pages/Dashboard.jsx'
import Kds from './pages/Kds.jsx'

const initialTab = new URLSearchParams(window.location.search).get('tab') === 'kds' ? 'kds' : 'dashboard'

export default function App() {
  const [tab, setTab] = useState(initialTab)

  const select = (next) => {
    setTab(next)
    window.history.replaceState(null, '', next === 'kds' ? '/spa/?tab=kds' : '/spa/')
  }

  return (
    <div className="app">
      <header className="topbar">
        <div>
          <div className="brand">FoodOrder SPA</div>
          <div className="muted">Dashboard doanh thu và màn hình bếp realtime</div>
        </div>
        <nav className="tabs">
          <button className={tab === 'dashboard' ? 'tab active' : 'tab'} onClick={() => select('dashboard')}>
            Dashboard
          </button>
          <button className={tab === 'kds' ? 'tab active' : 'tab'} onClick={() => select('kds')}>
            Bếp (KDS)
          </button>
          <a className="tab" href="/Admin">Quản trị</a>
        </nav>
      </header>
      <main className="content">
        {tab === 'dashboard' ? <Dashboard /> : <Kds />}
      </main>
    </div>
  )
}
