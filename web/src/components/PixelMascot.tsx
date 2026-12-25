import { useState } from 'react'

export type MascotVariant = 'gamer' | 'speed' | 'platform' | 'rocket'

interface PixelMascotProps {
  variant?: MascotVariant
  compact?: boolean
}

const metaByVariant: Record<MascotVariant, { border: string; phrases: string[] }> = {
  gamer: {
    border: '#60A5FA',
    phrases: ['Ready Player 1!', 'Press A to Jump!', 'Zero Lag UDP!', 'GGWP Bro!'],
  },
  speed: {
    border: '#34D399',
    phrases: ['Ultra Low Lag!', '60–120 Hz!', 'Meow Turbo!'],
  },
  platform: {
    border: '#A78BFA',
    phrases: ['Win • Linux • HP', 'Magic Sync!', '1–4 Players!'],
  },
  rocket: {
    border: '#FBBF24',
    phrases: ['3 Langkah Mudah!', 'Meluncur!', 'Steam & Roblox!'],
  },
}

function renderSprite(variant: MascotVariant) {
  switch (variant) {
    case 'speed':
      // Pixel Cyber Cat with pointy ears & wagging tail
      return (
        <>
          <rect className="pixel-spark s1" x="1" y="2" width="1" height="1" fill="#34D399" />
          <rect className="pixel-spark s2" x="14" y="3" width="1" height="1" fill="#FDE047" />
          {/* Ears */}
          <rect x="3" y="1" width="2" height="2" fill="#059669" />
          <rect x="11" y="1" width="2" height="2" fill="#059669" />
          <rect x="4" y="2" width="1" height="1" fill="#34D399" />
          <rect x="11" y="2" width="1" height="1" fill="#34D399" />
          {/* Head */}
          <rect x="3" y="3" width="10" height="5" fill="#10B981" />
          <rect x="4" y="4" width="8" height="3" fill="#064E3B" />
          {/* Cat Eyes & Nose */}
          <g className="pixel-eyes">
            <rect x="5" y="5" width="2" height="1" fill="#FDE047" />
            <rect x="9" y="5" width="2" height="1" fill="#FDE047" />
          </g>
          <rect x="7" y="6" width="2" height="1" fill="#F472B6" />
          {/* Body + Collar */}
          <rect x="4" y="8" width="8" height="1" fill="#F59E0B" />
          <rect x="4" y="9" width="8" height="4" fill="#059669" />
          <rect x="6" y="10" width="4" height="2" fill="#34D399" />
          {/* Wagging Tail */}
          <g className="pixel-tail">
            <rect x="12" y="10" width="2" height="1" fill="#34D399" />
            <rect x="13" y="8" width="2" height="2" fill="#10B981" />
          </g>
          {/* Paws */}
          <rect x="4" y="13" width="3" height="2" fill="#34D399" />
          <rect x="9" y="13" width="3" height="2" fill="#34D399" />
        </>
      )

    case 'platform':
      // Pixel Wizard with pointed hat & glowing staff
      return (
        <>
          <rect className="pixel-spark s1" x="13" y="2" width="2" height="2" fill="#38BDF8" />
          <rect className="pixel-spark s2" x="1" y="4" width="1" height="1" fill="#A78BFA" />
          {/* Wizard Hat */}
          <rect x="7" y="0" width="2" height="1" fill="#A78BFA" />
          <rect x="6" y="1" width="4" height="1" fill="#7C3AED" />
          <rect x="5" y="2" width="6" height="1" fill="#6D28D9" />
          <rect x="2" y="3" width="11" height="1" fill="#A78BFA" />
          {/* Face & Beard */}
          <rect x="4" y="4" width="7" height="3" fill="#1E1B4B" />
          <g className="pixel-eyes">
            <rect x="5" y="5" width="1" height="1" fill="#38BDF8" />
            <rect x="9" y="5" width="1" height="1" fill="#38BDF8" />
          </g>
          <rect x="5" y="7" width="5" height="2" fill="#E2E8F0" />
          {/* Robe */}
          <rect x="3" y="9" width="9" height="5" fill="#6D28D9" />
          <rect x="6" y="9" width="3" height="5" fill="#7C3AED" />
          {/* Staff */}
          <rect x="13" y="4" width="1" height="11" fill="#D97706" />
          <rect x="12" y="3" width="3" height="2" fill="#38BDF8" opacity="0.6" />
          {/* Boots */}
          <rect x="4" y="14" width="2" height="2" fill="#1E293B" />
          <rect x="9" y="14" width="2" height="2" fill="#1E293B" />
        </>
      )

    case 'rocket':
      // Pixel Space Rocket with flickering flame
      return (
        <>
          <rect className="pixel-spark s1" x="1" y="3" width="1" height="1" fill="#FBBF24" />
          <rect className="pixel-spark s2" x="14" y="5" width="1" height="1" fill="#60A5FA" />
          {/* Nose Cone */}
          <rect x="7" y="0" width="2" height="1" fill="#EF4444" />
          <rect x="6" y="1" width="4" height="2" fill="#EF4444" />
          {/* Rocket Body */}
          <rect x="5" y="3" width="6" height="7" fill="#F8FAFC" />
          <rect x="6" y="4" width="4" height="3" fill="#0F172A" />
          <rect x="7" y="5" width="2" height="1" fill="#38BDF8" />
          {/* Side Fins */}
          <rect x="3" y="7" width="2" height="4" fill="#F59E0B" />
          <rect x="11" y="7" width="2" height="4" fill="#F59E0B" />
          <rect x="5" y="10" width="6" height="1" fill="#64748B" />
          {/* Flickering Thruster Flame */}
          <g className="pixel-flame">
            <rect x="6" y="11" width="4" height="2" fill="#F59E0B" />
            <rect x="7" y="13" width="2" height="2" fill="#EF4444" />
            <rect x="7" y="11" width="2" height="2" fill="#FEF08A" />
          </g>
        </>
      )

    case 'gamer':
    default:
      // Retro Gaming Bot holding mini controller
      return (
        <>
          <rect className="pixel-spark s1" x="1" y="2" width="1" height="1" fill="#60A5FA" />
          <rect className="pixel-spark s2" x="14" y="1" width="1" height="1" fill="#34D399" />
          <rect className="pixel-spark s3" x="14" y="6" width="1" height="1" fill="#FBBF24" />
          <rect x="7" y="0" width="2" height="1" fill="#60A5FA" />
          <rect x="4" y="1" width="8" height="1" fill="#2563EB" />
          <rect x="3" y="2" width="10" height="6" fill="#1E293B" />
          <rect x="4" y="2" width="8" height="1" fill="#3B82F6" />
          <rect x="4" y="4" width="8" height="3" fill="#0F172A" />
          <g className="pixel-eyes">
            <rect x="5" y="5" width="2" height="1" fill="#34D399" />
            <rect x="9" y="5" width="2" height="1" fill="#34D399" />
          </g>
          <rect x="4" y="8" width="8" height="4" fill="#2563EB" />
          <rect x="5" y="9" width="6" height="2" fill="#1D4ED8" />
          <rect x="2" y="9" width="2" height="2" fill="#60A5FA" />
          <rect x="12" y="9" width="2" height="2" fill="#60A5FA" />
          <rect x="5" y="10" width="6" height="2" fill="#F9FAFB" />
          <rect x="6" y="10" width="1" height="1" fill="#111827" />
          <rect x="9" y="10" width="1" height="1" fill="#EF4444" />
          <rect x="5" y="12" width="2" height="3" fill="#1E293B" />
          <rect x="9" y="12" width="2" height="3" fill="#1E293B" />
          <rect x="4" y="15" width="3" height="1" fill="#60A5FA" />
          <rect x="9" y="15" width="3" height="1" fill="#60A5FA" />
        </>
      )
  }
}

export default function PixelMascot({ variant = 'gamer', compact = false }: PixelMascotProps) {
  const meta = metaByVariant[variant]
  const [phraseIdx, setPhraseIdx] = useState(0)
  const [jumping, setJumping] = useState(false)

  const handleInteract = () => {
    setJumping(true)
    setPhraseIdx((i) => (i + 1) % meta.phrases.length)
    setTimeout(() => setJumping(false), 450)
  }

  const sizePx = compact ? 68 : 96

  return (
    <div
      className={`pixel-mascot-wrap variant-${variant} ${jumping ? 'is-jumping' : ''}`}
      onClick={handleInteract}
      title="Klik karakter pixel!"
    >
      <div className="pixel-bubble" style={{ borderColor: meta.border }}>
        {meta.phrases[phraseIdx]}
      </div>

      <svg
        className="pixel-svg"
        viewBox="0 0 16 16"
        width={sizePx}
        height={sizePx}
        shapeRendering="crispEdges"
        aria-label={`MainPad Pixel Mascot ${variant}`}
      >
        {renderSprite(variant)}
      </svg>

      <div className="pixel-shadow" style={compact ? { width: 42, height: 6 } : undefined} />
    </div>
  )
}
