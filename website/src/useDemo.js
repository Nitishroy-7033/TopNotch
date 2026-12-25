import { useCallback, useEffect, useRef, useState } from 'react'
import { START } from './data'

// All state of the live notch demo, shared by the scroll story and the feature tiles.
export function useDemo() {
  const [mode, setMode] = useState('pill') // pill | alert | open
  const [tab, setTab] = useState('home')
  const [alertKey, setAlertKey] = useState('need')
  const [playing, setPlaying] = useState(false)
  const [song, setSong] = useState(0)
  const [running, setRunning] = useState(false)
  const [left, setLeft] = useState(1500)
  const [total, setTotal] = useState(1500)
  const [focus, setFocus] = useState(0)
  const [fast, setFast] = useState(false) // the quick focus round in the tile
  const [roundDone, setRoundDone] = useState(false)
  const [clips, setClips] = useState(START.clips)
  const [copied, setCopied] = useState(-1)
  const [ai, setAi] = useState(START.ai)
  const [servers, setServers] = useState(START.servers)
  const [stop, setStop] = useState(-1)
  const [files, setFiles] = useState([])
  const [look, setLook] = useState({ theme: 'black', accent: 'plain', white: 0 })
  const pinned = useRef(false)
  const hover = useRef(false)
  const timers = useRef({})

  const clear = k => clearTimeout(timers.current[k])
  const close = useCallback(() => {
    if (pinned.current || hover.current) return
    setMode('pill')
    setStop(-1)
  }, [])
  const open = useCallback((t, hold) => {
    clear('close'); clear('alert')
    if (t) setTab(t)
    setMode('open')
    if (hold) timers.current.close = setTimeout(close, 7000)
  }, [close])
  const alert = useCallback((k, keep) => {
    clear('close'); clear('alert')
    setAlertKey(k)
    if (k === 'song') { setSong(1); setPlaying(true) }
    setMode('alert')
    if (!keep) timers.current.alert = setTimeout(() => setMode(m => (m === 'alert' ? 'pill' : m)), 6000)
  }, [])

  // Normal timer: one second at a time.
  useEffect(() => {
    if (!running || fast) return
    const id = setInterval(() => setLeft(l => Math.max(0, l - 1)), 1000)
    return () => clearInterval(id)
  }, [running, fast])
  useEffect(() => {
    if (left === 0 && running && !fast) { setRunning(false); setFocus(0); setLeft(total); alert('time') }
  }, [left, running, fast, total, alert])

  // Quick round: 25 minutes played in about 5 seconds.
  const round = () => { setRoundDone(false); setFocus(1); setTotal(1500); setLeft(1500); setRunning(true); setFast(true) }
  useEffect(() => {
    if (!fast) return
    const id = setInterval(() => setLeft(l => Math.max(0, l - 25)), 80)
    return () => clearInterval(id)
  }, [fast])
  useEffect(() => {
    if (fast && (left === 0 || !running)) {
      setFast(false); setRunning(false); setFocus(0); setLeft(1500)
      if (left === 0) setRoundDone(true)
    }
  }, [fast, left, running])

  const copyClip = i => {
    setClips(c => [c[i], ...c.filter((_, n) => n !== i)])
    setCopied(0)
    clear('copy')
    timers.current.copy = setTimeout(() => setCopied(-1), 1600)
  }
  const stopServer = i => {
    if (stop === i) { setServers(s => s.filter((_, n) => n !== i)); setStop(-1) } else setStop(i)
  }

  return {
    mode, setMode, tab, setTab, alertKey, playing, setPlaying, song, setSong,
    running, setRunning, left, setLeft, total, setTotal, focus, setFocus, fast, round, roundDone,
    clips, copied, setCopied, copyClip, ai, setAi, git: START.git, servers, setServers, stop, stopServer,
    files, setFiles, look, setLook, pinned, hover, open, close, alert,
  }
}
