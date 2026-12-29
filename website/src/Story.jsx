import { useEffect, useLayoutEffect, useRef, useState } from 'react'
import { AnimatePresence, motion, useMotionValue, useMotionValueEvent, useScroll, useSpring, useTransform } from 'motion/react'
import { START } from './data'
import { Paper } from './parts'
import Notch from './Notch'

// One chapter for each tab, in the same order as the tabs in the notch.
const CHAPTERS = [
  ['home', 'Everything in one place.', 'Your music, your robot and your AI sessions.'],
  ['music', 'Your music, right there.', 'Play, pause and skip from any window.'],
  ['timer', 'Focus now. Alerts later.', 'Other alerts wait until your break.'],
  ['clip', 'Copied it? Still there.', 'Click an earlier copy to use it again.'],
  ['ai', 'It tells you when AI needs you.', 'Claude Code, Codex, Copilot and Gemini.'],
  ['git', 'Know what is not pushed.', 'Branch and changes for each project.'],
  ['server', 'Find that forgotten server.', 'See the port. Stop it from here.'],
  ['tray', 'Carry files with you.', 'Drop them on the notch. Drag them out where you need them.'],
  ['call', 'Know when you are live.', 'See which app is using your microphone.'],
]
const INTRO = 0.14 // the part of the scroll that zooms in, before the first chapter
const STEP = (1 - INTRO) / CHAPTERS.length
const ease = t => (t < 0.5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2)

// Scroll story: the section is tall, the laptop stays pinned, and scroll progress drives zoom and chapters.
export default function Story({ d }) {
  const story = useRef(null)
  const dev = useRef(null)
  const hero = useRef(null)
  const [chapter, setChapter] = useState(-1)
  const [zoom, setZoom] = useState(1)
  const rest = useMotionValue(0) // laptop top before zoom
  const top = useMotionValue(38) // laptop top after zoom
  const big = useMotionValue(1.5) // zoom scale

  const { scrollYProgress } = useScroll({ target: story, offset: ['start start', 'end end'] })
  const p = useSpring(scrollYProgress, { stiffness: 110, damping: 28, mass: 0.7, restDelta: 0.0001 })
  const z = useTransform(p, v => ease(Math.min(1, Math.max(0, (v - 0.007) / 0.125))))
  const y = useTransform([z, rest, top], ([z, r, t]) => r + (t - r) * z)
  const scale = useTransform([z, big], ([z, s]) => 1 + (s - 1) * z)
  const heroOpacity = useTransform(z, [0, 0.42], [1, 0])
  const heroY = useTransform(z, [0, 0.42], [0, -40])

  useLayoutEffect(() => {
    const measure = () => {
      const iw = innerWidth, wide = iw > 760, n = Math.min(680, iw - 32)
      const r0 = hero.current.offsetTop + hero.current.offsetHeight + (wide ? 28 : 44)
      // The whole laptop fits on the first screen: its width follows the room left under the headline.
      const w = wide ? Math.min(1040, iw * 0.84, (innerHeight - r0 - 28) * 1.5) : iw * 0.9
      dev.current.style.width = w + 'px'
      const S = wide ? Math.max(1.4, (iw * 1.05) / w, (innerHeight * 1.04) / (w / 1.6)) : 1.12
      big.set(S)
      top.set(wide ? 0 : 90)
      rest.set(r0)
      setZoom(Math.min(wide ? 840 : iw * 0.9, iw * 0.9) / (n * S))
    }
    measure()
    document.fonts?.ready.then(measure)
    addEventListener('resize', measure)
    return () => removeEventListener('resize', measure)
  }, [big, top, rest])

  // Chapters follow the real scroll position, not the spring, so they never lag.
  useMotionValueEvent(scrollYProgress, 'change', v => {
    const c = v < INTRO ? -1 : Math.min(CHAPTERS.length - 1, Math.floor((v - INTRO) / STEP))
    setChapter(old => (old === c ? old : c))
  })

  const { pinned, fast, setRunning, setFocus, setLeft, setTotal, setMode, setAi, open, setPlaying, setFiles } = d
  useEffect(() => {
    pinned.current = chapter >= 0
    if (!fast) { setRunning(false); setFocus(0); setLeft(1500); setTotal(1500) }
    if (chapter < 0) { setMode('pill'); return }
    const tab = CHAPTERS[chapter][0]
    if (tab === 'music') setPlaying(true)
    if (tab === 'timer' && !fast) { setFocus(1); setLeft(1499); setRunning(true) }
    if (tab === 'ai') setAi(a => a.map((x, i) => (i ? x : ['need', x[1], x[2], 'Needs you', x[4]])))
    if (tab === 'tray') setFiles(START.files)
    open(tab)
    // Only a chapter change should run a step.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [chapter])

  return (
    <section id="story" ref={story}>
      <div id="pin">
        <motion.div id="hero" ref={hero} style={{ opacity: heroOpacity, y: heroY }}>
          <motion.h1 initial={{ opacity: 0, y: 24 }} animate={{ opacity: 1, y: 0 }} transition={{ duration: 0.8, ease: [0.2, 0.8, 0.2, 1] }}>
            A little robot for your screen.
          </motion.h1>
          <motion.p initial={{ opacity: 0, y: 16 }} animate={{ opacity: 1, y: 0 }} transition={{ duration: 0.8, delay: 0.12, ease: [0.2, 0.8, 0.2, 1] }}>
            Always there, at the top. For Windows and Ubuntu.
          </motion.p>
          <motion.div className="row2" initial={{ opacity: 0 }} animate={{ opacity: 1 }} transition={{ duration: 0.6, delay: 0.3 }}>
            <motion.a className="pill" href="https://github.com/Nitishroy-7033/TopNotch/releases/latest/download/TopNotch-Setup.exe" whileHover={{ scale: 1.04 }} whileTap={{ scale: 0.97 }}>Download for Windows</motion.a>
            <motion.a className="pill" href="https://github.com/Nitishroy-7033/TopNotch/releases/latest/download/TopNotch-Linux.deb" whileHover={{ scale: 1.04 }} whileTap={{ scale: 0.97 }}>Download for Ubuntu</motion.a>
            <a className="link" href="#more">See what it does</a>
          </motion.div>
        </motion.div>

        <motion.div id="dev" ref={dev} style={{ x: '-50%', y, scale }}
          initial={{ opacity: 0 }} animate={{ opacity: 1 }} transition={{ duration: 1, delay: 0.2 }}>
          <div className="lid">
            <div className="screen">
              <Paper />
              <div className="bar2" aria-hidden="true">
                {['#2f7de1', '#ffc23d', '#fff', '#30b955', '#e8452c'].map(c => <i key={c} style={{ background: c }} />)}
              </div>
              <motion.div id="dim" style={{ opacity: z }} />
              <Notch d={d} zoom={zoom} />
            </div>
          </div>
          <div className="base" />
        </motion.div>

        <div id="caps">
          <AnimatePresence>
            {chapter >= 0 && (
              <motion.div key={chapter}
                initial={{ opacity: 0, y: 34 }}
                animate={{ opacity: 1, y: 0, transition: { duration: 0.6, ease: [0.2, 0.8, 0.2, 1] } }}
                exit={{ opacity: 0, y: -16, transition: { duration: 0.18 } }}>
                <h2>{CHAPTERS[chapter][1]}</h2>
                <p>{CHAPTERS[chapter][2]}</p>
              </motion.div>
            )}
          </AnimatePresence>
        </div>
      </div>
    </section>
  )
}
