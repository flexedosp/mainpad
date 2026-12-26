import { ArrowLeft, CheckCircle2, Download, Gamepad2, Laptop, Monitor, Smartphone, Terminal, Wifi } from 'lucide-react'
import Reveal from '../components/Reveal'
import { Lang, translations } from '../i18n/translations'

interface GuidePageProps {
  lang: Lang
  onBackHome: () => void
}

export default function GuidePage({ lang, onBackHome }: GuidePageProps) {
  const t = translations[lang].guide

  return (
    <main className="container guide-page">
      <div className="guide-top">
        <button className="btn btn-secondary" onClick={onBackHome}>
          <ArrowLeft size={16} />
          {t.backHome}
        </button>
      </div>

      <Reveal>
        <div className="guide-hero">
          <div className="badge">
            <Gamepad2 size={15} />
            {t.badge}
          </div>
          <h1>{t.title}</h1>
          <p>{t.subtitle}</p>
        </div>
      </Reveal>

      <div className="guide-stack">
        <Reveal delayMs={60}>
          <section className="card guide-section">
            <div className="guide-header-row">
              <div className="guide-title">
                <div className="card-icon">
                  <Laptop size={22} />
                </div>
                <div>
                  <span className="role-pill is-host">{translations[lang].platforms.roleHost}</span>
                  <h2>{t.winTitle}</h2>
                </div>
              </div>
              <a href="/installer/MainPadSetup-1.1.0.exe" download className="btn btn-primary">
                <Download size={16} />
                {t.winDownload}
              </a>
            </div>
            <ol className="guide-list">
              {t.winSteps.map((step, i) => (
                <li key={i}>{step}</li>
              ))}
            </ol>
          </section>
        </Reveal>

        <Reveal delayMs={120}>
          <section className="card guide-section">
            <div className="guide-header-row">
              <div className="guide-title">
                <div className="card-icon">
                  <Monitor size={22} />
                </div>
                <div>
                  <span className="role-pill is-host">{translations[lang].platforms.roleHost}</span>
                  <h2>{t.linuxTitle}</h2>
                </div>
              </div>
              <a href="/installer/mainpad_1.0.1_amd64.deb" download className="btn btn-primary">
                <Download size={16} />
                {t.linuxDownload}
              </a>
            </div>
            <ol className="guide-list">
              <li>
                {t.linuxSteps[0]}
                <pre className="code-block">
                  <Terminal size={14} /> sudo apt install ./mainpad_1.0.1_amd64.deb
                </pre>
              </li>
              <li>
                {t.linuxSteps[1]}
                <pre className="code-block">
                  <Terminal size={14} /> sudo ufw allow 39515/udp &amp;&amp; sudo ufw allow 39516/udp
                </pre>
              </li>
              <li>{t.linuxSteps[2]}</li>
            </ol>
          </section>
        </Reveal>

        <Reveal delayMs={180}>
          <section className="card guide-section">
            <div className="guide-header-row">
              <div className="guide-title">
                <div className="card-icon">
                  <Smartphone size={22} />
                </div>
                <div>
                  <span className="role-pill is-controller">
                    {translations[lang].platforms.roleController}
                  </span>
                  <h2>{t.androidTitle}</h2>
                </div>
              </div>
              <a href="/installer/MainPad-1.1.0-beta.apk" download className="btn btn-primary">
                <Download size={16} />
                {t.androidDownload}
              </a>
            </div>
            <ol className="guide-list">
              {t.androidSteps.map((step, i) => (
                <li key={i}>{step}</li>
              ))}
            </ol>
          </section>
        </Reveal>

        <Reveal delayMs={240}>
          <section className="card guide-section">
            <div className="guide-title">
              <div className="card-icon">
                <Wifi size={22} />
              </div>
              <div>
                <span className="role-pill is-controller">{t.tipsBadge}</span>
                <h2>{t.tipsTitle}</h2>
              </div>
            </div>
            <ul className="guide-list">
              {t.tips.map((tip, i) => (
                <li key={i}>
                  <CheckCircle2 size={16} className="inline-check" />
                  {tip}
                </li>
              ))}
            </ul>
          </section>
        </Reveal>
      </div>
    </main>
  )
}
