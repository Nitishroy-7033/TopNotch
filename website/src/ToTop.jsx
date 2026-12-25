import { useState } from 'react'
import { AnimatePresence, motion, useMotionValueEvent, useScroll } from 'motion/react'

// Replaces the browser scrollbar: the ring shows how far down the page you are, a click goes back to the top.
export default function ToTop({ onClick }) {
  const { scrollY, scrollYProgress } = useScroll()
  const [show, setShow] = useState(false)
  useMotionValueEvent(scrollY, 'change', y => setShow(y > innerHeight * 0.6))
  return (
    <AnimatePresence>
      {show && (
        <motion.button id="toTop" aria-label="Back to top" onClick={onClick}
          initial={{ opacity: 0, scale: 0.7 }} animate={{ opacity: 1, scale: 1 }} exit={{ opacity: 0, scale: 0.7 }}
          whileHover={{ scale: 1.08 }} whileTap={{ scale: 0.94 }} transition={{ duration: 0.2 }}>
          <svg viewBox="0 0 52 52" aria-hidden="true">
            <circle className="track" cx="26" cy="26" r="23" />
            <motion.circle className="done" cx="26" cy="26" r="23" style={{ pathLength: scrollYProgress }} />
            <path d="M26 35V18M19 25l7-7 7 7" />
          </svg>
        </motion.button>
      )}
    </AnimatePresence>
  )
}
