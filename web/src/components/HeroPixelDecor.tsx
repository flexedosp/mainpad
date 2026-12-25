export default function HeroPixelDecor() {
  return (
    <div className="hero-pixel-decor" aria-hidden="true">
      {/* 1. Top-Left: Spinning Pixel Gold Coin */}
      <svg className="decor-item decor-tl" viewBox="0 0 12 12" width="44" height="44" shapeRendering="crispEdges">
        <rect x="4" y="1" width="4" height="1" fill="#FBBF24" />
        <rect x="2" y="2" width="8" height="1" fill="#FDE047" />
        <rect x="1" y="3" width="10" height="6" fill="#F59E0B" />
        <rect x="2" y="3" width="8" height="6" fill="#FBBF24" />
        <rect x="5" y="4" width="2" height="4" fill="#FEF08A" />
        <rect x="2" y="9" width="8" height="1" fill="#D97706" />
        <rect x="4" y="10" width="4" height="1" fill="#B45309" />
      </svg>

      {/* 2. Top-Center: Retro Pixel Space Invader */}
      <svg className="decor-item decor-tc" viewBox="0 0 12 10" width="56" height="46" shapeRendering="crispEdges">
        <rect x="2" y="0" width="1" height="1" fill="#60A5FA" />
        <rect x="9" y="0" width="1" height="1" fill="#60A5FA" />
        <rect x="3" y="1" width="1" height="1" fill="#60A5FA" />
        <rect x="8" y="1" width="1" height="1" fill="#60A5FA" />
        <rect x="2" y="2" width="8" height="2" fill="#3B82F6" />
        <rect x="1" y="4" width="10" height="2" fill="#2563EB" />
        <rect x="3" y="4" width="2" height="1" fill="#0B0F17" />
        <rect x="7" y="4" width="2" height="1" fill="#0B0F17" />
        <rect x="0" y="6" width="12" height="2" fill="#3B82F6" />
        <rect x="2" y="8" width="2" height="1" fill="#60A5FA" />
        <rect x="8" y="8" width="2" height="1" fill="#60A5FA" />
      </svg>

      {/* 3. Top-Right: Pulsing Pixel Heart */}
      <svg className="decor-item decor-tr" viewBox="0 0 12 11" width="46" height="42" shapeRendering="crispEdges">
        <rect x="2" y="1" width="3" height="1" fill="#F43F5E" />
        <rect x="7" y="1" width="3" height="1" fill="#F43F5E" />
        <rect x="1" y="2" width="10" height="3" fill="#E11D48" />
        <rect x="2" y="2" width="2" height="1" fill="#FDA4AF" />
        <rect x="5" y="2" width="2" height="1" fill="#0B0F17" />
        <rect x="2" y="5" width="8" height="2" fill="#E11D48" />
        <rect x="3" y="7" width="6" height="1" fill="#BE123C" />
        <rect x="4" y="8" width="4" height="1" fill="#BE123C" />
        <rect x="5" y="9" width="2" height="1" fill="#9F1239" />
      </svg>

      {/* 4. Bottom-Left: Glowing Pixel Star */}
      <svg className="decor-item decor-bl" viewBox="0 0 12 12" width="52" height="52" shapeRendering="crispEdges">
        <rect x="5" y="0" width="2" height="2" fill="#34D399" />
        <rect x="4" y="2" width="4" height="2" fill="#10B981" />
        <rect x="0" y="4" width="12" height="2" fill="#34D399" />
        <rect x="2" y="6" width="8" height="2" fill="#10B981" />
        <rect x="4" y="5" width="4" height="2" fill="#A7F3D0" />
        <rect x="2" y="8" width="3" height="2" fill="#059669" />
        <rect x="7" y="8" width="3" height="2" fill="#059669" />
        <rect x="1" y="10" width="2" height="1" fill="#059669" />
        <rect x="9" y="10" width="2" height="1" fill="#059669" />
      </svg>

      {/* 5. Bottom-Right: Hovering Pixel UFO */}
      <svg className="decor-item decor-br" viewBox="0 0 14 10" width="58" height="42" shapeRendering="crispEdges">
        <rect x="5" y="1" width="4" height="1" fill="#38BDF8" />
        <rect x="4" y="2" width="6" height="2" fill="#0EA5E9" />
        <rect x="2" y="4" width="10" height="2" fill="#94A3B8" />
        <rect x="1" y="5" width="12" height="1" fill="#E2E8F0" />
        <rect x="3" y="5" width="2" height="1" fill="#FDE047" />
        <rect x="6" y="5" width="2" height="1" fill="#34D399" />
        <rect x="9" y="5" width="2" height="1" fill="#F43F5E" />
        <rect x="4" y="7" width="6" height="1" fill="#38BDF8" opacity="0.5" />
        <rect x="5" y="8" width="4" height="1" fill="#38BDF8" opacity="0.25" />
      </svg>
    </div>
  )
}
