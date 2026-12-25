// Sample data and colors. All names here are samples, never real user data.

export const ICONS = {
  home: 'M4 11l8-7 8 7v9h-5v-6H9v6H4z',
  music: 'M9 18V6l10-2v12M9 18a2.5 2.5 0 1 1-5 0 2.5 2.5 0 0 1 5 0zM19 16a2.5 2.5 0 1 1-5 0 2.5 2.5 0 0 1 5 0z',
  timer: 'M12 21a8 8 0 1 0 0-16 8 8 0 0 0 0 16zM12 9v4l2.5 2M9.5 2h5',
  clip: 'M8 5H5v16h14V5h-3M8 3h8v4H8z',
  ai: 'M5 9h14v10H5zM12 9V5M9.5 13v2M14.5 13v2M12 5a1 1 0 1 0 0-2 1 1 0 0 0 0 2z',
  git: 'M7 8v8M7 8a2 2 0 1 0 0-4 2 2 0 0 0 0 4zM7 20a2 2 0 1 0 0-4 2 2 0 0 0 0 4zM17 10a2 2 0 1 0 0-4 2 2 0 0 0 0 4zM17 10c0 4-10 2-10 6',
  server: 'M4 5h16v6H4zM4 13h16v6H4zM8 8h.01M8 16h.01',
  tray: 'M3 7h7l2 2h9v10H3zM12 12v5m-2-2 2 2 2-2',
  call: 'M12 15a3 3 0 0 0 3-3V6a3 3 0 0 0-6 0v6a3 3 0 0 0 3 3zM6 12a6 6 0 0 0 12 0M12 18v3',
  gear: 'M12 15a3 3 0 1 0 0-6 3 3 0 0 0 0 6zM12 3v3M12 18v3M3 12h3M18 12h3M5.6 5.6l2.2 2.2M16.2 16.2l2.2 2.2M18.4 5.6l-2.2 2.2M7.8 16.2l-2.2 2.2',
  play: 'M8 5l11 7-11 7z',
  pause: 'M9 5v14M15 5v14',
  prev: 'M18 6l-9 6 9 6zM6 6v12',
  next: 'M6 6l9 6-9 6zM18 6v12',
  reset: 'M5 12a7 7 0 1 0 2.5-5.4M5 4v4h4',
  file: 'M6 3h8l4 4v14H6zM14 3v4h4',
  link: 'M10 14l4-4M9 11l-3 3a3 3 0 0 0 4 4l3-3M15 13l3-3a3 3 0 0 0-4-4l-3 3',
  x: 'M6 6l12 12M18 6 6 18',
}

export const TABS = ['home', 'music', 'timer', 'clip', 'ai', 'git', 'server', 'tray', 'call', 'gear']
export const TAB_NAME = {
  home: 'Home', music: 'Music', timer: 'Timer', clip: 'Clipboard', ai: 'AI sessions',
  git: 'Git', server: 'Servers', tray: 'File tray', call: 'Calls', gear: 'Settings',
}

// [robot mood, title, line, tab it opens]
export const ALERTS = {
  need: ['wave', 'Claude Code needs you', 'website', 'ai'],
  fin: ['jump happy', 'Claude Code finished', 'website', 'ai'],
  time: ['jump', 'Timer finished', '25 minutes are over', 'timer'],
  call: ['call', 'Call started', 'Microsoft Teams is using your microphone', 'call'],
  song: ['dance happy', 'Sample Song Two', 'Sample Artist', 'music'],
  copy: ['happy', 'Copied', 'Launch at 10. Bring cake.', 'clip'],
}
export const SAY = {
  need: 'Claude needs you!', song: 'New song!', time: 'Time is up!',
  call: 'You are on a call.', copy: 'Copied!', fin: 'Your AI is done!',
}

export const SONGS = ['Sample Song One', 'Sample Song Two']
export const START = {
  clips: [
    ['file', 'npm run build', 'Just now'],
    ['link', 'https://example.com/docs', '4 min'],
    ['file', 'Meeting notes: agree the release date', '12 min'],
    ['file', 'SELECT id, name FROM projects', '31 min'],
  ],
  ai: [
    ['work', 'website', 'Claude Code', 'Working', '12 min'],
    ['work', 'mobile-app', 'GitHub Copilot', 'Working', '3 min'],
    ['done', 'api-server', 'Codex', 'Finished', '8 min'],
  ],
  git: [
    ['website', 'main', '3 changed files, 1 to push', 1],
    ['mobile-app', 'login-screen', 'No changes', 0],
    ['api-server', 'main', '1 changed file', 1],
  ],
  servers: [
    ['website', 'node', '5173'],
    ['api-server/main.py', 'python', '8000'],
  ],
  files: [
    ['release-plan.docx', 'Documents'],
    ['logo.png', 'Pictures'],
  ],
}

// The same colors as the app.
const T = {
  black: ['#000000', '#161618', '#232326', '#f4f4f5', '#a1a1a8'],
  graphite: ['#202124', '#2c2d31', '#3a3b40', '#f4f4f5', '#b8b8c0'],
  midnight: ['#0b1530', '#152145', '#213060', '#eef2ff', '#a9b5d8'],
  forest: ['#0c1f17', '#163026', '#214236', '#edf7f1', '#a8c2b5'],
  light: ['#f7f7f9', '#ebebef', '#dcdce2', '#17171a', '#54545e'],
}
const C = {
  plain: 0, blue: ['#6cb6ff', '#1259a8'], teal: ['#4fd1c5', '#0b6470'], green: ['#5fd38a', '#176b36'],
  purple: ['#b79cff', '#6338c4'], pink: ['#ff8fb8', '#a81f5e'], orange: ['#ffa35c', '#994000'],
}
const PAGE = { black: '#ffc23d', graphite: '#c5ccd6', midnight: '#9db8ff', forest: '#9be0b8', light: '#b4d3e2' }
const STAGE = { black: '#1d4a55', graphite: '#454e5a', midnight: '#1f3373', forest: '#1d5340', light: '#cfe2ea' }
export const THEMES = Object.keys(T)
export const ACCENTS = Object.keys(C)

export function colors(theme, accent, white) {
  const l = theme === 'light', t = T[theme], a = C[accent] ? C[accent][+l] : 0, r = white ? 0 : a
  return {
    ink: t[0], raise: t[1], raise2: t[2], text: t[3], dim: t[4],
    main: a || t[3], onmain: a ? (l ? '#fff' : '#000') : t[0],
    need: l ? '#8f4a00' : '#ffb84d', work: l ? '#1259a8' : '#6cb6ff', done: l ? '#176b36' : '#5fd38a',
    shell: r || (l ? '#d0d7e0' : '#eef0f2'),
    limb: r ? `color-mix(in srgb,${r} 78%,#000)` : l ? '#aeb8c5' : '#cfd4d9',
    chest: r ? '#fff' : a || (l ? '#1259a8' : '#6cb6ff'),
    stage: C[accent] ? `color-mix(in oklab,${C[accent][0]} ${l ? 38 : 36}%,${t[0]})` : STAGE[theme],
    hero: C[accent] ? C[accent][0] : PAGE[theme],
    deep: C[accent] ? C[accent][1] : '#c8371f',
  }
}
export const vars = (o, prefix = '--') => Object.fromEntries(Object.entries(o).map(([k, v]) => [prefix + k, v]))

// [theme, accent, white robot]
export const LOOKS = [
  ['black', 'plain'], ['graphite', 'teal'], ['midnight', 'purple', 1], ['forest', 'green'],
  ['light', 'plain'], ['light', 'orange'], ['black', 'pink'], ['midnight', 'blue'],
]
export const cap = s => s[0].toUpperCase() + s.slice(1)
export const clock = s => String((s / 60) | 0).padStart(2, '0') + ':' + String(s % 60).padStart(2, '0')
