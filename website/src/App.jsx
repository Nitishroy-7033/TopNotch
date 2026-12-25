import { useEffect, useRef } from 'react'
import Lenis from 'lenis'
import 'lenis/dist/lenis.css'
import { motion } from 'motion/react'
import { colors } from './data'
import { useDemo } from './useDemo'
import Story from './Story'
import { Download, Features, Finish } from './Sections'
import ToTop from './ToTop'

export default function App() {
  const d = useDemo()
  const calm = matchMedia('(prefers-reduced-motion: reduce)').matches

  const scroller = useRef(null)

  // Smooth, eased scrolling for the whole page. Anchor links scroll smoothly too.
  useEffect(() => {
    if (calm) return
    const lenis = new Lenis({ lerp: 0.08, anchors: true })
    scroller.current = lenis
    let id = requestAnimationFrame(function raf(t) { lenis.raf(t); id = requestAnimationFrame(raf) })
    return () => { cancelAnimationFrame(id); lenis.destroy(); scroller.current = null }
  }, [calm])

  // The chosen look colors the wallpaper and the finish preview.
  useEffect(() => {
    const o = colors(d.look.theme, d.look.accent, d.look.white)
    for (const k in o) document.documentElement.style.setProperty('--p-' + k, o[k])
  }, [d.look])

  // The robots blink now and then, and their eyes follow the pointer.
  useEffect(() => {
    if (calm) return
    let t
    const blink = () => {
      document.body.classList.add('blink')
      setTimeout(() => document.body.classList.remove('blink'), 130)
      t = setTimeout(blink, 2200 + Math.random() * 3000)
    }
    t = setTimeout(blink, 2000)
    let frame = 0
    const move = e => {
      cancelAnimationFrame(frame)
      frame = requestAnimationFrame(() => {
        for (const el of document.querySelectorAll('[data-eyes]')) {
          const r = el.getBoundingClientRect()
          const x = e.clientX - r.left - r.width / 2, y = e.clientY - r.top - (el.id === 'notch' ? 20 : r.height * 0.33)
          const dd = Math.hypot(x, y) || 1, m = Math.min(1, dd / 120)
          el.style.setProperty('--ex', (x / dd) * 3.4 * m + 'px')
          el.style.setProperty('--ey', (y / dd) * 2.6 * m + 'px')
        }
      })
    }
    addEventListener('pointermove', move)
    return () => { clearTimeout(t); removeEventListener('pointermove', move) }
  }, [calm])

  return (
    <>
      <main>
        <Story d={d} />
        <Features d={d} />
        <Finish d={d} />
        <Download />
      </main>
      <ToTop onClick={() => (scroller.current ? scroller.current.scrollTo(0, { duration: 1.6 }) : scrollTo(0, 0))} />
      <footer>Product names belong to their owners. Songs, projects and files shown are samples.</footer>
    </>
  )
}
