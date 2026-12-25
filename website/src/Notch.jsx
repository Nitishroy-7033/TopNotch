import { useEffect, useLayoutEffect, useRef, useState } from 'react'
import { AnimatePresence, motion, useReducedMotion } from 'motion/react'
import { ALERTS, SONGS, TABS, TAB_NAME, THEMES, ACCENTS, cap, clock, colors, vars } from './data'
import { Bot, Icon } from './parts'

const spring = { type: 'spring', stiffness: 420, damping: 34, mass: 0.9 }
const fade = { initial: { opacity: 0 }, animate: { opacity: 1, transition: { duration: 0.2, delay: 0.08 } }, exit: { opacity: 0, transition: { duration: 0.1 } } }
const pick = a => a[(Math.random() * a.length) | 0]

function useWidth() {
  const [w, setW] = useState(window.innerWidth)
  useEffect(() => {
    const on = () => setW(window.innerWidth)
    addEventListener('resize', on)
    return () => removeEventListener('resize', on)
  }, [])
  return w
}

// The live demo notch. Its size springs between the small pill, an alert and the open panel.
export default function Notch({ d, zoom = 1 }) {
  const vw = useWidth()
  const calm = useReducedMotion()
  const ref = useRef(null)
  const [now, setNow] = useState(new Date())
  const [out, setOut] = useState(false)
  const [walk, setWalk] = useState('')
  const hoverT = useRef()
  const closeT = useRef()
  const bar = useRef(null)
  const [pill, setPill] = useState({ x: 0, width: 0, opacity: 0, ready: false })

  // Place the tab background under the chosen tab. Offsets are local, so the laptop zoom cannot move it.
  useLayoutEffect(() => {
    if (d.mode !== 'open') { setPill(p => ({ ...p, opacity: 0, ready: false })); return }
    const place = () => {
      const b = bar.current?.querySelector(`[data-tab=${d.tab}]`)
      if (b) setPill(p => ({ x: b.offsetLeft, width: b.offsetWidth, opacity: 1, ready: p.opacity === 1 }))
    }
    place()
    // Again while the notch grows: the tabs are squeezed until it has its full width.
    const watch = new ResizeObserver(place)
    const b = bar.current?.querySelector(`[data-tab=${d.tab}]`)
    if (b) { watch.observe(bar.current); watch.observe(b) }
    return () => watch.disconnect()
  }, [d.mode, d.tab, vw])

  const size = {
    pill: { width: 248, height: 34, borderRadius: '0px 0px 16px 16px' },
    alert: { width: Math.min(430, vw - 32), height: 58, borderRadius: '0px 0px 22px 22px' },
    open: { width: Math.min(680, vw - 32), height: vw <= 760 ? 216 : 226, borderRadius: '0px 0px 26px 26px' },
  }[d.mode]

  useEffect(() => { const id = setInterval(() => setNow(new Date()), 15000); return () => clearInterval(id) }, [])

  // Now and then the robot walks out of the small notch and does a move.
  useEffect(() => {
    if (calm) return
    const later = []
    const id = setInterval(() => {
      if (d.mode !== 'pill') return
      setOut(true); setWalk('walk')
      later.push(setTimeout(() => setWalk(pick(d.playing ? ['dance happy', 'wave happy', 'throw', 'jump happy'] : ['wave happy', 'throw', 'nap'])), 820))
      later.push(setTimeout(() => { setOut(false); setWalk('walk') }, 4600))
      later.push(setTimeout(() => setWalk(''), 5400))
    }, 11000)
    return () => { clearInterval(id); later.forEach(clearTimeout) }
  }, [calm, d.mode, d.playing])
  useEffect(() => { if (d.mode !== 'pill') { setOut(false); setWalk('') } }, [d.mode])

  // Click outside closes. Escape closes. Arrow keys move between tabs.
  const { close, setMode, setTab, mode, tab } = d
  useEffect(() => {
    const click = e => { if (!ref.current?.contains(e.target)) close() }
    const key = e => {
      if (mode !== 'open') return
      if (e.key === 'Escape') setMode('pill')
      const s = { ArrowRight: 1, ArrowLeft: -1 }[e.key]
      if (s && ref.current.contains(document.activeElement)) {
        const t = TABS[Math.max(0, Math.min(9, TABS.indexOf(tab) + s))]
        setTab(t)
        requestAnimationFrame(() => ref.current?.querySelector(`[data-tab=${t}]`)?.focus())
      }
    }
    document.addEventListener('click', click)
    addEventListener('keydown', key)
    return () => { document.removeEventListener('click', click); removeEventListener('keydown', key) }
  }, [close, setMode, setTab, mode, tab])

  const a = ALERTS[d.alertKey]
  const c = colors(d.look.theme, d.look.accent, d.look.white)
  const cls = [d.playing && 'phonesOn', out && 'out', d.running && 'timing', d.mode === 'open' && 'open', d.mode === 'alert' && 'alert'].filter(Boolean).join(' ')

  return (
    <motion.div
      id="notch" ref={ref} className={cls} role="region" aria-label="Live demo of the notch" data-eyes
      style={{ ...vars(c), '--z': zoom }}
      initial={false} animate={size} transition={spring}
      onPointerEnter={e => {
        d.hover.current = true; clearTimeout(closeT.current)
        if (e.pointerType === 'mouse' && d.mode === 'pill') hoverT.current = setTimeout(() => d.open(), 100)
      }}
      onPointerLeave={e => {
        d.hover.current = false; clearTimeout(hoverT.current)
        if (e.pointerType === 'mouse' && d.mode === 'open') closeT.current = setTimeout(d.close, 350)
      }}
    >
      <AnimatePresence initial={false}>
        {d.mode === 'pill' && (
          <motion.button key="pill" id="pill" className="layer" aria-label="Open the demo notch" {...fade} onClick={e => { e.stopPropagation(); d.open() }}>
            <span id="pillBot" className={walk}><Bot /></span>
            <span id="time" className="num">{now.toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' })}</span>
            <span id="pillR"><span className="num dim">{clock(d.left)}</span>{d.ai.some(x => x[0] === 'need') && <i className="dot need" />}</span>
          </motion.button>
        )}
        {d.mode === 'alert' && (
          <motion.button key="toast" id="toast" className="layer" {...fade} onClick={e => { e.stopPropagation(); d.open(a[3], 1) }}>
            <span><Bot w={43} h={48} mood={a[0]} /></span>
            <span><b className="cut">{a[1]}</b><span className="cut dim">{a[2]}</span></span>
          </motion.button>
        )}
        {d.mode === 'open' && (
          <motion.div key="panel" id="panel" className="layer" {...fade}>
            <div id="tabs" role="tablist" ref={bar}>
              <motion.i className="tabbg" initial={false} animate={{ x: pill.x, width: pill.width, opacity: pill.opacity }} transition={pill.ready ? spring : { duration: 0 }} />
              {TABS.map(k => (
                <button key={k} role="tab" data-tab={k} aria-label={TAB_NAME[k]} aria-selected={d.tab === k} onClick={() => d.setTab(k)}>
                  <Icon k={k} /><span>{TAB_NAME[k]}</span>
                </button>
              ))}
            </div>
            <div id="view">
              <AnimatePresence mode="wait" initial={false}>
                <motion.div key={d.tab} className="full" initial={{ opacity: 0, y: -4 }} animate={{ opacity: 1, y: 0 }} exit={{ opacity: 0, y: -4 }} transition={{ duration: 0.16 }}>
                  <View d={d} />
                </motion.div>
              </AnimatePresence>
            </div>
          </motion.div>
        )}
      </AnimatePresence>
    </motion.div>
  )
}

const Btn = ({ cl = 'ctl', label, onClick, children }) => (
  <motion.button className={cl} aria-label={label} onClick={onClick} whileTap={{ scale: 0.9 }}>{children}</motion.button>
)

function Media({ d }) {
  return (
    <div className="row" style={{ gap: 4 }}>
      <Btn label="Previous" onClick={() => d.setSong(s => 1 - s)}><Icon k="prev" /></Btn>
      <Btn cl="ctl main" label="Play or pause" onClick={() => d.setPlaying(p => !p)}><Icon k={d.playing ? 'pause' : 'play'} /></Btn>
      <Btn label="Next" onClick={() => d.setSong(s => 1 - s)}><Icon k="next" /></Btn>
    </div>
  )
}

const Item = ({ lead, title, note, line, end, warn }) => (
  <div className="item">
    {lead}
    <span><span className="cut"><b>{title}</b> <span className="dim">{note}</span></span><span className="cut dim" style={warn ? { color: 'var(--need)' } : null}>{line}</span></span>
    {end}
  </div>
)
const Empty = ({ children }) => <div className="row full dim" style={{ justifyContent: 'center' }}>{children}</div>

function View({ d }) {
  const [poke, setPoke] = useState('')
  switch (d.tab) {
    case 'home':
      return (
        <div className="row full" style={{ gap: 8 }}>
          <div className="w">
            <div style={{ width: '100%' }}><span className="dim">Music</span><b className="cut" style={{ marginTop: 5 }}>{SONGS[d.song]}</b><span className="dim">Sample Artist</span></div>
            <Media d={d} />
          </div>
          <button className="w wide" aria-label="Play with the robot" style={{ alignItems: 'center', justifyContent: 'center' }}
            onClick={() => { setPoke(pick(['wave happy', 'jump happy', 'dance happy'])); setTimeout(() => setPoke(''), 2200) }}>
            <Bot w={116} h={130} mood={poke} />
          </button>
          <div className="w">
            <div style={{ width: '100%' }}><span className="dim">AI sessions</span>
              {d.ai.map(x => <div key={x[1]} className="row ln"><i className={'dot ' + x[0]} /><span className="cut">{x[1]}</span></div>)}
            </div>
            <Btn cl="pillb" label="Show all AI sessions" onClick={() => d.setTab('ai')}>Show all</Btn>
          </div>
        </div>
      )
    case 'music':
      return (
        <div className="row full" style={{ gap: 18, padding: '0 6px' }}>
          <motion.div className="art" animate={{ rotate: d.playing ? [0, 2, -2, 0] : 0 }} transition={{ duration: 2, repeat: d.playing ? Infinity : 0 }}><Icon k="music" /></motion.div>
          <div style={{ flex: 1 }}>
            <b className="cut" style={{ fontSize: 19 }}>{SONGS[d.song]}</b><span className="dim">Sample Artist</span>
            <div className="bar"><i /></div>
            <div className="row gap dim num"><span>1:12</span><span>-2:20</span></div>
            <div className="row" style={{ justifyContent: 'center' }}><Media d={d} /></div>
          </div>
        </div>
      )
    case 'timer':
      return (
        <div className="row full gap tm" style={{ padding: '0 14px' }}>
          <div>
            <div className="num big" style={{ fontSize: 62, fontWeight: 600, lineHeight: 1.05 }}>{clock(d.left)}</div>
            <span className="dim">{d.focus ? 'Focus 1 of 4' : d.running ? 'Running' : 'Ready'}</span>
          </div>
          <div style={{ display: 'grid', gap: 14, justifyItems: 'end' }}>
            <div className="row wide" style={{ gap: 6 }}>
              {[5, 15, 25, 50].map(m => (
                <Btn key={m} label={m + ' minutes'} cl={'pillb' + (!d.focus && d.total === m * 60 ? ' on' : '')}
                  onClick={() => { d.setTotal(m * 60); d.setLeft(m * 60); d.setRunning(true); d.setFocus(0) }}>{m} min</Btn>
              ))}
            </div>
            <div className="row">
              <Btn cl="pillb" label="Focus session" onClick={() => { const f = d.focus ? 0 : 1; d.setFocus(f); d.setTotal(1500); d.setLeft(1500); d.setRunning(!!f) }}>{d.focus ? 'End focus' : 'Focus 25 / 5'}</Btn>
              <Btn label="Reset" onClick={() => { d.setLeft(d.total); d.setRunning(false); d.setFocus(0) }}><Icon k="reset" /></Btn>
              <Btn cl="ctl main" label="Start or pause" onClick={() => d.setRunning(r => !r)}><Icon k={d.running ? 'pause' : 'play'} /></Btn>
            </div>
          </div>
        </div>
      )
    case 'clip':
      return d.clips.map((c, i) => (
        <button key={c[1]} className="item" onClick={() => d.setCopied(i)}>
          <Icon k={c[0]} /><span className="cut">{c[1]}</span><span className="dim">{d.copied === i ? 'Copied' : c[2]}</span>
        </button>
      ))
    case 'ai':
      return d.ai.map(x => <Item key={x[1]} lead={<i className={'dot ' + x[0]} />} title={x[1]} note={x[2]} line={x[3]} end={<span className="dim">{x[4]}</span>} warn={x[0] === 'need'} />)
    case 'git':
      return d.git.map(g => <Item key={g[0]} lead={<span className={g[3] ? '' : 'dim'} style={g[3] ? { color: 'var(--need)' } : null}><Icon k="git" /></span>} title={g[0]} note={g[1]} line={g[2]} />)
    case 'server':
      return d.servers.length ? d.servers.map((s, i) => (
        <Item key={s[0]} lead={<span style={{ color: 'var(--done)' }}><Icon k="server" /></span>} title={s[0]} note={s[1]} line={'localhost:' + s[2]}
          end={<Btn cl={'pillb' + (d.stop === i ? ' warn' : '')} label={'Stop ' + s[0]} onClick={() => d.stopServer(i)}>{d.stop === i ? 'Stop now?' : 'Stop'}</Btn>} />
      )) : <Empty>No development servers are running.</Empty>
    case 'tray':
      return d.files.length ? d.files.map((f, i) => (
        <Item key={f[0]} lead={<Icon k="file" />} title={f[0]} line={f[1]}
          end={<Btn label={'Remove ' + f[0]} onClick={() => d.setFiles(x => x.filter((_, n) => n !== i))}><Icon k="x" /></Btn>} />
      )) : <Empty>Drop files here, then drag them into another app.</Empty>
    case 'call':
      return (
        <div className="row full" style={{ padding: '0 16px', gap: 18 }}>
          <span style={{ fontSize: 32, color: 'var(--done)' }}><Icon k="call" /></span>
          <div style={{ flex: 1 }}><b style={{ fontSize: 19 }}>Microsoft Teams</b><div className="dim">Microphone on, camera off</div></div>
          <b className="num" style={{ fontSize: 24 }}>14:06</b>
        </div>
      )
    default:
      return (
        <div style={{ padding: '4px 8px' }}>
          {[['Theme', THEMES, 'theme'], ['Accent', ACCENTS, 'accent']].map(([name, list, key]) => (
            <div key={key} className="row" style={{ alignItems: 'start', marginBottom: 8 }}>
              <span style={{ width: 52, flex: 'none', paddingTop: 5 }}>{name}</span>
              <div className="row" style={{ flexWrap: 'wrap', gap: 6 }}>
                {list.map(k => (
                  <Btn key={k} label={name + ' ' + k} cl={'pillb' + (d.look[key] === k ? ' on' : '')}
                    onClick={() => d.setLook(l => ({ ...l, [key]: k, white: 0 }))}>{cap(k)}</Btn>
                ))}
              </div>
            </div>
          ))}
        </div>
      )
  }
}
