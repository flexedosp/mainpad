import { useEffect, useState } from 'react'
import {
  Download,
  Gamepad2,
  Globe,
  Laptop,
  Layers,
  Menu,
  Monitor,
  Move,
  Radio,
  Rocket,
  Smartphone,
  Sparkles,
  Users,
  Vibrate,
  Wifi,
  X,
  Zap,
} from 'lucide-react'
import PixelMascot from './components/PixelMascot'
import Reveal from './components/Reveal'
import HeroPixelDecor from './components/HeroPixelDecor'
import GuidePage from './pages/GuidePage'
import { Lang, translations } from './i18n/translations'

const featureIcons = [Zap, Wifi, Move, Vibrate, Users, Radio]

const platformMeta = [
  {
    icon: Laptop,
    name: 'Windows',
    isController: false,
    downloadHref: '/installer/MainPadSetup-1.1.0.exe',
  },
  {
    icon: Monitor,
    name: 'Linux',
    isController: false,
    downloadHref: '/installer/mainpad_1.0.1_amd64.deb',
  },
  {
    icon: Smartphone,
    name: 'Android',
    isController: true,
    downloadHref: '/installer/MainPad-1.1.0-beta.apk',
  },
]

export default function App() {
  const [page, setPage] = useState<'home' | 'guide'>(() =>
    window.location.hash === '#/panduan' ? 'guide' : 'home'
  )
  const [lang, setLang] = useState<Lang>(() =>
    localStorage.getItem('mainpad_lang') === 'en' ? 'en' : 'id'
  )
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false)

  const t = translations[lang]

  useEffect(() => {
    const onHashChange = () => {
      setPage(window.location.hash === '#/panduan' ? 'guide' : 'home')
      setMobileMenuOpen(false)
    }
    window.addEventListener('hashchange', onHashChange)
    return () => window.removeEventListener('hashchange', onHashChange)
  }, [])

  const toggleLang = () => {
    const next: Lang = lang === 'id' ? 'en' : 'id'
    setLang(next)
    localStorage.setItem('mainpad_lang', next)
  }

  const openGuide = () => {
    window.location.hash = '#/panduan'
    setPage('guide')
    setMobileMenuOpen(false)
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }

  const openHome = () => {
    window.location.hash = '#/'
    setPage('home')
    setMobileMenuOpen(false)
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }

  return (
    <>
      <header className="navbar">
        <div className="container navbar-inner">
          <a
            href="#/"
            className="brand"
            onClick={(e) => {
              e.preventDefault()
              openHome()
            }}
          >
            <img src="/icon.png" alt="MainPad Icon" />
            <div>
              MainPad
              <span className="brand-sub">by Flex Bro</span>
            </div>
          </a>

          <nav className="nav-links">
            <a
              href="#fitur"
              onClick={() => {
                if (page !== 'home') setPage('home')
              }}
            >
              {t.nav.features}
            </a>
            <a
              href="#platform"
              onClick={() => {
                if (page !== 'home') setPage('home')
              }}
            >
              {t.nav.platform}
            </a>
            <a
              href="#/panduan"
              className={page === 'guide' ? 'is-active' : ''}
              onClick={(e) => {
                e.preventDefault()
                openGuide()
              }}
            >
              {t.nav.guide}
            </a>
          </nav>

          <div className="nav-actions">
            <button
              className="lang-btn"
              onClick={toggleLang}
              aria-label="Switch Language"
              title={lang === 'id' ? 'Switch to English' : 'Ganti ke Bahasa Indonesia'}
            >
              <Globe size={15} />
              <span>{lang.toUpperCase()}</span>
            </button>

            <a
              href="#/panduan"
              className="btn btn-primary nav-cta"
              onClick={(e) => {
                e.preventDefault()
                openGuide()
              }}
            >
              <Download size={16} />
              {t.nav.cta}
            </a>

            <button
              className="mobile-menu-btn"
              aria-label="Toggle Menu"
              onClick={() => setMobileMenuOpen((v) => !v)}
            >
              {mobileMenuOpen ? <X size={22} /> : <Menu size={22} />}
            </button>
          </div>
        </div>

        {mobileMenuOpen && (
          <div className="mobile-drawer">
            <a
              href="#fitur"
              onClick={() => {
                if (page !== 'home') setPage('home')
                setMobileMenuOpen(false)
              }}
            >
              {t.nav.features}
            </a>
            <a
              href="#platform"
              onClick={() => {
                if (page !== 'home') setPage('home')
                setMobileMenuOpen(false)
              }}
            >
              {t.nav.platform}
            </a>
            <a
              href="#/panduan"
              onClick={(e) => {
                e.preventDefault()
                openGuide()
              }}
            >
              {t.nav.guide}
            </a>
          </div>
        )}
      </header>

      {page === 'guide' ? (
        <GuidePage lang={lang} onBackHome={openHome} />
      ) : (
        <main>
          <section className="hero-stage">
            <HeroPixelDecor />
            <div className="container hero">
              <div>
                <h1>
                  {t.hero.titleStart}{' '}
                  {lang === 'id' ? (
                    <>
                      <span>MainPad</span> {t.hero.titleEnd}
                    </>
                  ) : (
                    <span>{t.hero.titleEnd}</span>
                  )}
                </h1>
                <p>{t.hero.subtitle}</p>
                <div className="hero-actions">
                  <a
                    href="#/panduan"
                    className="btn btn-primary"
                    onClick={(e) => {
                      e.preventDefault()
                      openGuide()
                    }}
                  >
                    <Download size={18} />
                    {t.hero.btnGuide}
                  </a>
                  <a href="#fitur" className="btn btn-secondary">
                    {t.hero.btnFeatures}
                  </a>
                </div>
              </div>

              <div className="hero-visual">
                <img
                  src="/gamepad-preview.png"
                  alt="Tampilan Layout Gamepad MainPad di Android"
                />
                <div className="hero-visual-caption">
                  <span>{t.hero.previewCaption}</span>
                  <span>UDP :39515</span>
                </div>
                <div className="hero-mascot-slot">
                  <PixelMascot />
                </div>
              </div>
            </div>
          </section>

          <section id="fitur" className="container section">
            <Reveal>
              <div className="section-header section-header-row">
                <div>
                  <div className="section-badge">
                    <Sparkles size={15} />
                    {t.features.badge}
                  </div>
                  <h2>{t.features.title}</h2>
                  <p>{t.features.subtitle}</p>
                </div>
                <PixelMascot variant="speed" compact />
              </div>
            </Reveal>
            <div className="grid-3">
              {t.features.items.map((f, idx) => {
                const Icon = featureIcons[idx]
                return (
                  <Reveal key={f.title} delayMs={idx * 75}>
                    <div className="card">
                      <div className="card-icon">
                        <Icon size={22} />
                      </div>
                      <h3>{f.title}</h3>
                      <p>{f.desc}</p>
                    </div>
                  </Reveal>
                )
              })}
            </div>
          </section>

          <section id="platform" className="container section">
            <Reveal>
              <div className="section-header section-header-row">
                <div>
                  <div className="section-badge">
                    <Layers size={15} />
                    {t.platforms.badge}
                  </div>
                  <h2>{t.platforms.title}</h2>
                  <p>{t.platforms.subtitle}</p>
                </div>
                <PixelMascot variant="platform" compact />
              </div>
            </Reveal>
            <div className="grid-3">
              {platformMeta.map((p, idx) => {
                const Icon = p.icon
                return (
                  <Reveal key={p.name} delayMs={idx * 80}>
                    <div className="card platform-card">
                      <div className="card-icon">
                        <Icon size={26} />
                      </div>
                      <h3>{p.name}</h3>
                      <span className={`role-pill ${p.isController ? 'is-controller' : 'is-host'}`}>
                        {p.isController ? t.platforms.roleController : t.platforms.roleHost}
                      </span>
                      <a href={p.downloadHref} download className="btn btn-secondary platform-dl">
                        <Download size={15} />
                        {t.platforms.downloadBtn}
                      </a>
                    </div>
                  </Reveal>
                )
              })}
            </div>
          </section>

          <section id="cara-pakai" className="container section">
            <Reveal>
              <div className="steps-box">
                <div className="section-header section-header-row">
                  <div>
                    <div className="section-badge">
                      <Rocket size={15} />
                      {t.steps.badge}
                    </div>
                    <h2>{t.steps.title}</h2>
                    <p>{t.steps.subtitle}</p>
                  </div>
                  <PixelMascot variant="rocket" compact />
                </div>
                <div className="grid-3">
                  {t.steps.items.map((step, idx) => (
                    <Reveal key={step.title} delayMs={60 + idx * 80}>
                      <div className="card">
                        <span className="step-num">{idx + 1}</span>
                        <h3>{step.title}</h3>
                        <p>{step.desc}</p>
                      </div>
                    </Reveal>
                  ))}
                </div>
              </div>
            </Reveal>
          </section>

          <section className="container section philosophy-section">
            <Reveal>
              <div className="card philosophy-card">
                <div className="section-badge">
                  <Gamepad2 size={15} />
                  {t.philosophy.badge}
                </div>
                <h3>{t.philosophy.title}</h3>
                <p>{t.philosophy.desc}</p>
              </div>
            </Reveal>
          </section>
        </main>
      )}

      <footer className="footer">
        <div className="container">
          MainPad v1.1.0 &bull; {t.footer} <strong>Flex Bro</strong>
        </div>
      </footer>
    </>
  )
}
