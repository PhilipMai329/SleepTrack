// Page d'accueil.
import { useEffect, useRef } from "react";
import { Link } from "react-router";
import { useAuth } from "../../auth/AuthContext.jsx";
import { useTexts } from "../../i18n/TextsContext.jsx";
import PageMeta from "../../components/PageMeta.jsx";
import ThemedPage from "../../components/ThemedPage.jsx";
import { Footer, PublicHeader } from "../../components/AppLayout.jsx";
import HelpAssistant from "../../components/HelpAssistant.jsx";
import HabitIcon from "./HabitIcon.jsx";
import HomeOverview from "./HomeOverview.jsx";
import initializeBrain from "./brain.js";
import initializeHomeCursor from "./cursor.js";
import initializeFeaturePanels from "./panels.js";
import initializeHomeNavigation from "./navigation.js";
import initializeScrollAnimations from "./content.js";
import "./brain.css";
import "./content.css";
import "./integration.css";
import "./night.css";

const HABITS = [
  ["Caffeine", "coffee", 23, 14, "#e7b0a7"],
  ["Screens", "phone", 77, 14, "#c2a1fc"],
  ["Stress", "cloud", 11, 48, "#eda5b5"],
  ["Alcohol", "wine", 89, 48, "#a6bdf4"],
  ["Naps", "bed", 23, 83, "#b4aff1"],
  ["Activity", "activity", 77, 83, "#a9d8de"],
];

export default function HomePage() {
  const { t } = useTexts();
  const { user } = useAuth();
  const root = useRef(null);

  useEffect(() => {
    const element = root.current;
    const cleanups = [
      initializeBrain,
      initializeHomeCursor,
      initializeFeaturePanels,
      initializeHomeNavigation,
      initializeScrollAnimations,
    ].map((initialize) => initialize(element));
    document.body.classList.add("sleeptrack-home-page");
    return () => {
      cleanups.forEach((cleanup) => cleanup?.());
      document.body.classList.remove("sleeptrack-home-page");
    };
  }, [t]);

  return (
    <ThemedPage>
      <PageMeta
        title={t("Home_Title")}
        description={t("Layout_MetaDescription")}
      />
      <a className="skip-link" href="#contenu">
        {t("Nav_SkipToContent")}
      </a>
      <PublicHeader />
      <main id="contenu" tabIndex={-1}>
        <div id="sleeptrack-home" ref={root} aria-label={t("Home_AriaLabel")}>
          <div className="sb-cursor" aria-hidden="true">
            {[0, 1, 2, 3, 4].map((index) => (
              <span key={index} className="sb-comet-spark" />
            ))}
            <div className="sb-comet-follower">
              <div className="sb-comet-ring" />
            </div>
            <div className="sb-comet-wave">
              <span />
            </div>
            <div className="sb-comet-core" />
          </div>
          <section className="sb-intro" id="experience">
            <div className="sb-intro-top">
              <div>
                <h1>
                  {t("Home_Hero_Title1")}
                  <br />
                  <span>{t("Home_Hero_Title2")}</span>
                </h1>
                <p>{t("Home_Hero_Line1")}</p>
                <p>{t("Home_Hero_Line2")}</p>
              </div>
            </div>
          </section>
          <div
            className="sb-stage"
            id="habitudes"
            aria-label={t("Home_Stage_Label")}
          >
            <canvas
              data-brain-src="/data/home/brain.json"
              role="img"
              aria-label={t("Home_Canvas_Label")}
            />
            <p
              className="sb-loading"
              role="status"
              data-fallback-text={t("Home_BrainFallback")}
            >
              {t("Home_Loading")}
            </p>
            {HABITS.map(([name, icon, x, y, color], index) => (
              <button
                key={name}
                type="button"
                className="sb-bubble"
                data-habit={index}
                data-detail={t(`Home_Habit_${name}_Detail`)}
                style={{ "--bx": `${x}%`, "--by": `${y}%`, "--bc": color }}
                aria-pressed="false"
              >
                <HabitIcon index={index} />
                <span>{t(`Home_Habit_${name}`)}</span>
              </button>
            ))}
            <p className="sb-symbolic">{t("Home_Symbolic")}</p>
            <section
              className="sb-detail"
              id="sb-popover-detail"
              aria-labelledby="sb-popover-title"
              hidden
            >
              <button
                className="sb-close"
                type="button"
                aria-label={t("Home_Detail_Close")}
              >
                ×
              </button>
              <div aria-live="polite" aria-atomic="true">
                <h2 id="sb-popover-title">{t("Home_Habit_Screens")}</h2>
                <p>{t("Home_Habit_Screens_Detail")}</p>
              </div>
              <a
                href="https://www.nhlbi.nih.gov/health/sleep-deprivation/healthy-sleep-habits"
                target="_blank"
                rel="noopener noreferrer"
              >
                {t("Home_Detail_Source")}
              </a>
            </section>
          </div>
          <div className="sb-bottom">
            <Link
              className="sb-change"
              to={user ? "/tableau-de-bord" : "/connexion"}
            >
              {t(user ? "Home_Cta_Journey" : "Home_Cta_Change")}{" "}
              <span aria-hidden="true">→</span>
            </Link>
            <p>{t("Home_Tagline")}</p>
            <a className="sb-discover" href="#sb-story" data-scroll="sb-story">
              {t("Home_Cta_More")} <span aria-hidden="true">↓</span>
            </a>
          </div>
          <HomeOverview />
        </div>
      </main>
      <Footer />
      <HelpAssistant />
    </ThemedPage>
  );
}
