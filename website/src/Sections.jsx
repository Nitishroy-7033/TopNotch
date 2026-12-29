import { useRef, useState } from 'react'
import { AnimatePresence, motion } from 'motion/react'
import { ALERTS, LOOKS, SAY, START, TABS, cap, clock, colors } from './data'
import { Bot, Icon, Paper } from './parts'
import release from './release.json'
import linux from './release-linux.json'

const ease = [0.2, 0.8, 0.2, 1]
// Each block rises in once when it scrolls into view.
const rise = (delay = 0) => ({
  initial: { opacity: 0, y: 40 },
  whileInView: { opacity: 1, y: 0 },
  viewport: { once: true, margin: '0px 0px -12% 0px' },
  transition: { duration: 0.8, ease, delay },
})
const tile = i => ({ ...rise((i % 3) * 0.08), whileHover: { y: -4 }, transition: { duration: 0.8, ease, delay: (i % 3) * 0.08 } })

export function Features({ d }) {
  const order = Object.keys(SAY)
  const turn = useRef(0)
  const [say, setSay] = useState('Press me')
  const [mood, setMood] = useState('wave')
  const t = useRef()

  const poke = () => {
    const k = order[turn.current++ % order.length]
    setSay(SAY[k])
    setMood(ALERTS[k][0] + (k === 'song' ? ' phonesOn' : ''))
    clearTimeout(t.current)
    t.current = setTimeout(() => setMood(''), 2800)
  }
  const pct = d.fast ? (1 - d.left / d.total) * 100 : 0

  return (
    <section className="sec" id="more">
      <motion.h2 {...rise()}>Small things. Handled.</motion.h2>
      <div className="bento">
        <motion.button className="t" id="rob" onClick={poke} whileTap={{ scale: 0.98 }} {...tile(0)}>
          <h3>A move for every alert.</h3>
          <AnimatePresence mode="popLayout" initial={false}>
            <motion.span id="bubble" key={say} aria-live="polite"
              initial={{ opacity: 0, scale: 0.7, y: 10 }} animate={{ opacity: 1, scale: 1, y: 0 }} exit={{ opacity: 0, scale: 0.9 }}
              transition={{ type: 'spring', stiffness: 500, damping: 26 }}>{say}</motion.span>
          </AnimatePresence>
          <span className="big" data-eyes><Bot mood={mood} /></span>
        </motion.button>

        <motion.div className="t" {...tile(1)}>
          <h3>Copied it before? Click it again.</h3>
          <div id="deck">
            {d.clips.slice(0, 3).map((c, i) => (
              <motion.button key={c[1]} layout transition={{ type: 'spring', stiffness: 500, damping: 38 }} onClick={() => d.copyClip(i)} whileHover={{ scale: 1.025 }} whileTap={{ scale: 0.97 }}>
                <Icon k={c[0]} /><span className="cut">{c[1]}</span><em>{d.copied === i ? 'Copied' : ''}</em>
              </motion.button>
            ))}
          </div>
        </motion.div>

        <motion.div className="t" {...tile(2)}>
          <h3>25 minutes on. 5 off.</h3>
          <div className="foc">
            <div id="ring" className="num" style={{ '--p': pct + '%' }}>{clock(d.fast ? d.left : 1500)}</div>
            <motion.button className="pill" onClick={d.round} whileTap={{ scale: 0.95 }}>{d.roundDone ? 'Again' : 'Try it'}</motion.button>
          </div>
        </motion.div>

        <motion.div className="t" {...tile(3)}>
          <h3>Stop a server in two clicks.</h3>
          <div id="srv">
            <AnimatePresence initial={false} mode="popLayout">
              {d.servers.map((s, i) => (
                <motion.div key={s[0]} layout initial={{ opacity: 0, scale: 0.9 }} animate={{ opacity: 1, scale: 1 }} exit={{ opacity: 0, x: 60, transition: { duration: 0.25 } }}>
                  <i /><span><b>{s[0]}</b>localhost:{s[2]}</span>
                  <motion.button className={d.stop === i ? 'sure' : ''} onClick={() => d.stopServer(i)} whileTap={{ scale: 0.92 }}>{d.stop === i ? 'Stop now?' : 'Stop'}</motion.button>
                </motion.div>
              ))}
              {!d.servers.length && (
                <motion.button key="again" className="more" initial={{ opacity: 0 }} animate={{ opacity: 1 }} onClick={() => d.setServers(START.servers)}>All stopped. Start the demo again</motion.button>
              )}
            </AnimatePresence>
          </div>
        </motion.div>

        <motion.div className="t" {...tile(4)}>
          <h3>Know what is not pushed yet.</h3>
          <svg className="git" viewBox="0 0 300 170" role="img" aria-label="main has one commit to push, login-screen is up to date">
            <motion.path d="M22 130H278M70 130c34 0 26-76 66-76h92" fill="none" stroke="#c7c7cc" strokeWidth="5" strokeLinecap="round"
              initial={{ pathLength: 0 }} whileInView={{ pathLength: 1 }} viewport={{ once: true }} transition={{ duration: 1.4, ease: 'easeInOut' }} />
            {[[22, 130, 9, '#1d1d1f'], [70, 130, 9, '#1d1d1f'], [160, 130, 9, '#1d1d1f'], [150, 54, 9, '#0071e3'], [228, 54, 9, '#0071e3'], [278, 130, 11, '#ff9500']].map(([cx, cy, r, f], i) => (
              <motion.circle key={i} cx={cx} cy={cy} r={r} fill={f} initial={{ scale: 0 }} whileInView={{ scale: 1 }} viewport={{ once: true }}
                transition={{ type: 'spring', stiffness: 400, damping: 18, delay: 0.3 + i * 0.15 }} style={{ transformOrigin: `${cx}px ${cy}px` }} />
            ))}
            <text x="140" y="32" fill="#0066cc">login-screen</text><text x="14" y="164" fill="#1d1d1f">main</text>
            <text x="286" y="164" textAnchor="end" fill="#8a4b00">1 to push</text>
          </svg>
        </motion.div>

        <motion.div className="t" {...tile(5)}>
          <h3>See when the mic is on.</h3>
          <span className="mic" aria-hidden="true"><Icon k="call" /></span>
        </motion.div>

        <motion.div className="t dark2" {...rise()}>
          <h2>Your work stays on your PC.</h2>
          <p>No account. No network calls. Copied items are gone when you close it.</p>
        </motion.div>
      </div>
    </section>
  )
}

export function Finish({ d }) {
  const { theme, accent, white } = d.look
  const name = cap(theme) + (accent === 'plain' ? '' : ' with ' + accent)
  return (
    <section className="sec" id="finish">
      <motion.h2 {...rise()}>Choose your finish.</motion.h2>
      <motion.div {...rise(0.1)}>
        <div id="fin">
          <Paper />
          <span className="mn">
            <span className="mt">
              {TABS.map((k, n) => <span key={k} className={n ? '' : 'on'}><Icon k={k} />{n ? '' : 'Home'}</span>)}
            </span>
            <span className="mc">
              <span className="w"><span><span className="dim">Music</span><b className="cut">Sample Song One</b></span><span className="mp"><Icon k="prev" /><i><Icon k="play" /></i><Icon k="next" /></span></span>
              <span className="w mid"><Bot w={108} h={121} mood="wave" /></span>
              <span className="w wide"><span><span className="dim">AI sessions</span>
                {[['need', 'website'], ['work', 'mobile-app'], ['done', 'api-server']].map(a => <span key={a[1]} className="row ln"><i className={'dot ' + a[0]} />{a[1]}</span>)}
              </span></span>
            </span>
          </span>
        </div>
      </motion.div>
      <AnimatePresence mode="wait">
        <motion.p id="fname" key={name} aria-live="polite" initial={{ opacity: 0, y: 6 }} animate={{ opacity: 1, y: 0 }} exit={{ opacity: 0, y: -6 }} transition={{ duration: 0.2 }}>{name}</motion.p>
      </AnimatePresence>
      <div id="sw">
        {LOOKS.map((l, i) => {
          const c = colors(...l)
          const on = l[0] === theme && l[1] === accent && !!l[2] === !!white
          return (
            <motion.button key={i} aria-label={cap(l[0]) + ' with ' + l[1]} aria-pressed={on} whileHover={{ scale: 1.1 }} whileTap={{ scale: 0.92 }}
              onClick={() => d.setLook({ theme: l[0], accent: l[1], white: l[2] || 0 })}>
              {on && <motion.span layoutId="swring" className="swring" transition={{ type: 'spring', stiffness: 500, damping: 34 }} />}
              <i style={{ background: `linear-gradient(135deg,${c.ink} 50%,${c.hero} 50%)` }} />
            </motion.button>
          )
        })}
      </div>
    </section>
  )
}

const linuxFile = 'https://github.com/Nitishroy-7033/TopNotch/releases/latest/download/TopNotch-Linux.deb'
const linuxCommand = `wget -O /tmp/TopNotch-Linux.deb ${linuxFile} && sudo apt install /tmp/TopNotch-Linux.deb`

function UbuntuCommand() {
  const [state, setState] = useState('Copy')
  const copy = async () => {
    try { await navigator.clipboard.writeText(linuxCommand); setState('Copied') } catch { setState('Select the text') }
    setTimeout(() => setState('Copy'), 2000)
  }
  return (
    <motion.div className="cmd" {...rise(0.18)}>
      <p>Or install it on Ubuntu with one command:</p>
      <div><code>{linuxCommand}</code><button type="button" onClick={copy} aria-live="polite">{state}</button></div>
    </motion.div>
  )
}

export function Download() {
  return (
    <section className="sec" id="download">
      <motion.span id="getBot" aria-hidden="true" initial={{ opacity: 0, scale: 0.6, rotate: -8 }} whileInView={{ opacity: 1, scale: 1, rotate: 0 }}
        viewport={{ once: true }} transition={{ type: 'spring', stiffness: 260, damping: 18 }}>
        <motion.span style={{ display: 'block' }} animate={{ y: [0, -6, 0] }} transition={{ duration: 3, repeat: Infinity, ease: 'easeInOut' }}><img src="logo.svg" width="150" height="150" alt="" /></motion.span>
      </motion.span>
      <motion.h2 {...rise()}>Get TopNotch.</motion.h2>
      <motion.p {...rise(0.08)}>Windows 11, <span className="size">{release.size}</span>. Ubuntu with GNOME, <span className="size">{linux.size}</span>.</motion.p>
      <motion.div className="get" {...rise(0.16)}>
        <motion.a className="pill" href="https://github.com/Nitishroy-7033/TopNotch/releases/latest/download/TopNotch-Setup.exe" whileHover={{ scale: 1.04 }} whileTap={{ scale: 0.97 }}>Download for Windows</motion.a>
        <motion.a className="pill" href={linuxFile} whileHover={{ scale: 1.04 }} whileTap={{ scale: 0.97 }}>Download for Ubuntu</motion.a>
      </motion.div>
      <UbuntuCommand />
      <motion.div className="qa" {...rise(0.2)}>
        <details><summary>How do I install it on Windows?</summary><p>Open the downloaded file and choose Yes. The notch appears at the top middle of your screen. Move the mouse there to open it. No administrator permission is needed.</p></details>
        <details><summary>How do I install it on Ubuntu?</summary><p>Copy the command above into a terminal. Or <a className="link" href={linuxFile}>download TopNotch-Linux.deb</a>, open a terminal in the download folder and run <code>sudo apt install ./TopNotch-Linux.deb</code>. Then start TopNotch from the app list. It needs Ubuntu 22.04 or newer with GNOME on a 64-bit Intel or AMD computer. SHA-256 of the file: <code>{linux.sha256}</code></p></details>
        <details><summary>Windows shows a warning. Why?</summary><p>The app has no paid certificate. If you trust where you got it, choose More info, then Run anyway. SHA-256 of the file: <code>{release.sha256}</code></p></details>
        <details><summary>How do I update or remove it?</summary><p>To update, download it again and open it. Your settings are kept. To remove it, open Windows Settings, Apps, Installed apps, and uninstall TopNotch. On Ubuntu, run <code>sudo apt remove topnotch</code>.</p></details>
      </motion.div>
    </section>
  )
}
