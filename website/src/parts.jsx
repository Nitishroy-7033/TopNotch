import { useId } from 'react'
import { ICONS } from './data'

export const Icon = ({ k }) => (
  <svg className="ic" viewBox="0 0 24 24" aria-hidden="true"><path d={ICONS[k]} /></svg>
)

// The robot. Its mood (wave, jump, dance, throw, nap, call, happy, phonesOn) is a CSS class.
export function Bot({ w = 64, h = 72, mood = '' }) {
  return (
    <svg className={'bot ' + mood} width={w} height={h} viewBox="0 0 64 72" aria-hidden="true">
      <g className="all">
        <g className="body">
          <rect className="limb legL" x="24" y="56" width="6" height="12" rx="3" />
          <rect className="limb legR" x="34" y="56" width="6" height="12" rx="3" />
          <rect className="limb armL" x="14" y="43" width="6" height="14" rx="3" />
          <rect className="limb armR" x="44" y="43" width="6" height="14" rx="3" />
          <rect className="shell" x="21" y="42" width="22" height="18" rx="8" />
          <circle className="chest" cx="32" cy="50" r="2.5" />
        </g>
        <g className="head">
          <g className="body">
            <rect className="limb" x="30.8" y="3" width="2.4" height="8" />
            <circle className="ant" cx="32" cy="3" r="3" />
            <rect className="shell" x="11" y="9" width="42" height="32" rx="14" />
            <rect className="visor" x="16" y="14" width="32" height="22" rx="10" />
          </g>
          <g className="phones">
            <path className="hb" d="M10 24C10 2 54 2 54 24" />
            <rect x="6" y="18" width="7" height="14" rx="3.5" />
            <rect x="51" y="18" width="7" height="14" rx="3.5" />
          </g>
          <g className="look">
            <g className="eyes">
              <rect className="eye" x="22.5" y="19.5" width="6.5" height="11" rx="3.25" />
              <rect className="eye" x="35" y="19.5" width="6.5" height="11" rx="3.25" />
            </g>
            <path className="smile" d="M22 27q3.7-6 7.4 0M34.6 27q3.7-6 7.4 0" />
          </g>
        </g>
      </g>
      <circle className="ball" cx="57" cy="44" r="4" />
      <text className="zz" x="52" y="12">z</text>
    </svg>
  )
}

// The wave wallpaper. Colors come from the --p-* variables of the chosen look.
export function Paper() {
  const id = useId().replace(/:/g, '')
  return (
    <svg className="paper" viewBox="0 0 160 100" preserveAspectRatio="xMidYMid slice" aria-hidden="true">
      <defs>
        <linearGradient id={id + 'a'} x1="0" y1="0" x2="1" y2="1">
          <stop style={{ stopColor: 'var(--p-hero)' }} /><stop offset="1" style={{ stopColor: 'var(--p-deep)' }} />
        </linearGradient>
        <linearGradient id={id + 'b'} x1="1" y1="0" x2="0" y2="1">
          <stop style={{ stopColor: 'color-mix(in oklab,var(--p-hero) 55%,#fff)' }} /><stop offset="1" style={{ stopColor: 'var(--p-hero)' }} />
        </linearGradient>
        <linearGradient id={id + 'c'} x1="0" y1="0" x2="1" y2="0">
          <stop style={{ stopColor: 'var(--p-stage)' }} /><stop offset="1" style={{ stopColor: 'color-mix(in oklab,var(--p-stage) 82%,#000)' }} />
        </linearGradient>
      </defs>
      <path fill={`url(#${id}c)`} d="M0 0h160v100H0z" />
      <path fill={`url(#${id}a)`} d="M0 74C34 40 62 92 98 58S142 22 160 30v70H0z" />
      <path fill={`url(#${id}b)`} d="M0 88C30 58 66 104 104 72s42-30 56-24v52H0z" />
      <path fill={`url(#${id}a)`} d="M0 100C36 76 70 108 112 86s38-22 48-18v32z" />
    </svg>
  )
}
