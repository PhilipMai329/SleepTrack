// Tableau de bord.
import { useEffect, useState } from "react";
import { Link, useSearchParams } from "react-router";
import { apiFetch } from "../../api/client.js";
import { useAuth } from "../../auth/AuthContext.jsx";
import { useTexts } from "../../i18n/TextsContext.jsx";
import { usePageData } from "../../lib/usePageData.js";
import {
  duration,
  nightRange,
  parseDate,
  shortDate,
  toIsoDate,
  weekdayDate,
} from "../../format.js";
import Mascot from "../../components/Mascot.jsx";
import Icon from "../../components/Icon.jsx";
import PageMeta from "../../components/PageMeta.jsx";
import LoadError from "../../components/LoadError.jsx";
import { DurationChart, ScheduleChart, ScoreChart } from "./Charts.jsx";
import { HabitScoreCard } from "./ScoreCards.jsx";
import LastNights from "./LastNights.jsx";
import useScoreHub from "./useScoreHub.js";
import useNightSelectionMotion from "./useNightSelectionMotion.js";

const PERIODS = [7, 30, 90];

export default function DashboardPage() {
  const { t, language } = useTexts();
  const { user } = useAuth();
  const [params] = useSearchParams();
  const requested = Number(params.get("jours"));
  const days = PERIODS.includes(requested) ? requested : 7;
  const [selectedDate, setSelectedDate] = useState(null);
  const [selectedScore, setSelectedScore] = useState(null);
  const [selectionError, setSelectionError] = useState(false);
  const [announcement, setAnnouncement] = useState("");
  const selectionMotion = useNightSelectionMotion(selectedScore);
  const page = usePageData(async () => {
    const [summary, nights] = await Promise.all([
      apiFetch(`/api/scores/summary?days=${days}`),
      apiFetch(`/api/scores/nights?days=${days}`),
    ]);
    const date = summary.latestHabitDate;
    const habits = date
      ? await apiFetch(`/api/habit-entries?from=${date}&to=${date}&pageSize=1`)
      : null;
    return {
      summary,
      nights,
      habit: habits?.items[0] ?? null,
    };
  }, [days]);

  const live = useScoreHub((update) => {
    page.reload().then((data) => {
      if (!update || !data) return;
      const { summary } = data;
      setAnnouncement(
        summary.latestScore
          ? t(
              "Dashboard_Live_Announce",
              summary.latestScore.totalScore,
              summary.mascot.label,
            )
          : t("Dashboard_Live_AnnounceNone", summary.mascot.label),
      );
    });
  });

  useEffect(() => {
    setSelectedDate(null);
  }, [days]);
  useEffect(() => {
    setSelectionError(false);
    if (!selectedDate) {
      setSelectedScore(null);
      return;
    }
    const controller = new AbortController();
    apiFetch(`/api/scores/${selectedDate}`, { signal: controller.signal })
      .then((score) => {
        setSelectedScore(score);
        setAnnouncement(
          t("Dashboard_Live_Announce", score.totalScore, score.mascot.label),
        );
      })
      .catch((error) => {
        if (error.name !== "AbortError") setSelectionError(true);
      });
    return () => controller.abort();
  }, [selectedDate, page.data, language]);

  if (page.error && !page.data)
    return (
      <div className="ap-main">
        <LoadError onRetry={page.reload} />
      </div>
    );
  if (!page.data)
    return (
      <div className="ap-main" aria-busy="true">
        <p role="status">{t("App_Loading")}</p>
      </div>
    );
  const { summary, nights, habit } = page.data;
  const score =
    selectedDate && selectedScore?.date === selectedDate
      ? selectedScore
      : summary.latestScore;
  const mascot = score?.mascot || summary.mascot;
  const recent = nights.slice(-7);
  const currentNight = nights.find((night) => night.date === score?.date);
  const today = toIsoDate(new Date());
  const name = user.email.split("@")[0];
  const selectedReady = selectedDate && score?.date === selectedDate;
  const dateLabel = score ? nightRange(score.date, language, t) : "";

  return (
    <div ref={selectionMotion.ref} className="ap-main dashboard-editorial">
      <PageMeta title={t("Dashboard_Title")} />
      <div className="dashboard-topline">
        <p className="eyebrow">{weekdayDate(new Date(), language)}</p>
        <p className="db-live" data-state={live}>
          <i aria-hidden="true" />
          {t(
            live === "connected"
              ? "Web_LiveConnected"
              : live === "reconnecting"
                ? "Dashboard_Live_Reconnecting"
                : live === "offline"
                  ? "Dashboard_Live_Offline"
                  : "Web_LiveConnecting",
          )}
        </p>
      </div>
      <div className="dashboard-greeting">
        <div>
          <h1 className="ap-h1">{t("Web_Hello", name)}</h1>
          <p className="ap-sub">{t("Web_DashboardIntro")}</p>
        </div>
        <Link
          className="ap-btn ap-btn-main"
          to={`/nuits/nouvelle?date=${today}`}
        >
          <Icon name="plus" />
          {t("Dashboard_EnterNight")}
        </Link>
      </div>
      <div
        className="ap-sr"
        role="status"
        aria-live="polite"
        aria-atomic="true"
      >
        {announcement}
      </div>
      {page.error && (
        <div className="ap-alert ap-alert-err" role="alert">
          {t("App_Error_Load")}{" "}
          <button type="button" onClick={page.reload}>
            {t("Common_Retry")}
          </button>
        </div>
      )}
      {selectionError && (
        <p className="ap-err" role="alert">
          {t("Common_LoadError")}
        </p>
      )}
      <section
        className="dashboard-hero"
        aria-label={t("Dashboard_LatestScores")}
      >
        <div className="ap-card score-summary">
          <div className="ap-row">
            <h2 className="ap-h3">
              {t(
                selectedReady
                  ? "Web_SelectedNight"
                  : "Dashboard_LatestSleepScore",
              )}
            </h2>
            <small>{dateLabel}</small>
          </div>
          {score ? (
            <>
              <div className="score-presentation">
                <p className="score-total">
                  {score.totalScore}
                  <span>/ 100</span>
                </p>
                <div
                  className="score-ring"
                  style={{ "--score": score.totalScore }}
                  aria-hidden="true"
                >
                  <div>
                    <Icon name="moon" />
                    <span>SleepTrack</span>
                  </div>
                </div>
              </div>
              <dl className="score-parts">
                {[
                  ["Score_Duration", score.durationScore, 40],
                  ["Score_Quality", score.qualityScore, 30],
                  ["Score_Routine", score.routineScore, 30],
                ].map(([label, value, max]) => (
                  <div key={label}>
                    <dt>{t(label)}</dt>
                    <dd>
                      {value}
                      <small> / {max}</small>
                    </dd>
                  </div>
                ))}
              </dl>
            </>
          ) : (
            <div className="score-empty">
              <h2 className="ap-h2">{t("Dashboard_NoScore_Title")}</h2>
              <p>{t("Dashboard_NoScore_Text")}</p>
            </div>
          )}
        </div>
        <div className="mascot-panel">
          <p className="eyebrow">{t("Web_Companion")}</p>
          <Mascot mascot={mascot} size={155} />
          <h2>{mascot.label}</h2>
          <p>{mascot.message}</p>
        </div>
      </section>
      <dl className="dashboard-stats">
        <div>
          <dt>
            <Icon name="clock" />
            {t("Dashboard_Col_Duration")}
          </dt>
          <dd>{currentNight ? duration(currentNight.sleepHours, t) : "—"}</dd>
          <small>{t("Web_SleepGoal", summary.targetSleepHours)}</small>
        </div>
        <div>
          <dt>
            <Icon name="leaf" />
            {t("Dashboard_LatestHabitScore")}
          </dt>
          <dd>
            {summary.latestHabitScore ?? "—"}
            <small> / 100</small>
          </dd>
          <small>{t("Dashboard_HabitNote")}</small>
        </div>
        <div>
          <dt>
            <Icon name="book" />
            {t("Web_YourJournal")}
          </dt>
          <dd>
            {summary.nightsInPeriod}
            <small> {t("Nav_Nights").toLowerCase()}</small>
          </dd>
          <small>{t("Dashboard_PeriodDays", days)}</small>
        </div>
      </dl>
      <section className="ap-card week-journal">
        <div className="ap-row">
          <div>
            <h2 className="ap-h2">{t("Dashboard_LastNights")}</h2>
            <p className="ap-help">{t("Web_SelectNight")}</p>
          </div>
          <Link className="editorial-link" to="/nuits">
            {t("Web_AllNights")} ↗
          </Link>
        </div>
        {recent.length === 0 ? (
          <p className="ap-empty">{t("Dashboard_NoEntries", days)}</p>
        ) : (
          <div className="week-bars">
            {recent.map((night) => (
              <button
                type="button"
                key={night.date}
                className={score?.date === night.date ? "selected" : ""}
                aria-pressed={score?.date === night.date}
                disabled={night.totalScore == null}
                aria-label={`${nightRange(night.date, language, t)} — ${duration(night.sleepHours, t)} — ${night.totalScore ?? "—"} / 100`}
                onClick={(event) => {
                  if (night.date === selectedDate) return;
                  selectionMotion.remember(event.currentTarget, night.date);
                  setSelectedDate(night.date);
                }}
              >
                <span>{duration(night.sleepHours, t)}</span>
                <span className="week-track">
                  <i
                    style={{
                      height: `${Math.min(100, Math.max(4, (night.sleepHours / 14) * 100))}%`,
                    }}
                  />
                </span>
                <small>{shortDate(parseDate(night.date), language)}</small>
              </button>
            ))}
          </div>
        )}
      </section>
      <div className="dashboard-bottom">
        <HabitScoreCard
          score={summary.latestHabitScore}
          date={summary.latestHabitDate}
          habit={habit}
        />
        <section className="report-invitation">
          <p className="eyebrow">{t("Web_ReportEyebrow")}</p>
          <h2>{t("Web_ReportHeading")}</h2>
          <p>{t("Web_ReportIntro")}</p>
          <Link className="ap-btn ap-btn-line" to="/rapports">
            {t("Nav_Reports")} <Icon name="arrow" />
          </Link>
          <Link
            className="editorial-link"
            to={`/habitudes/nouvelle?date=${today}`}
          >
            {t("Dashboard_EnterHabits")} ↗
          </Link>
        </section>
      </div>
      <section className="dashboard-trends" aria-labelledby="dashboard-trends">
        <div className="ap-row">
          <h2 className="ap-h2" id="dashboard-trends">
            {t("Dashboard_Trends")}
          </h2>
          <nav className="db-seg" aria-label={t("Dashboard_Period")}>
            {PERIODS.map((period) => (
              <Link
                key={period}
                to={`?jours=${period}`}
                aria-current={period === days ? "page" : undefined}
              >
                {t("Dashboard_PeriodDays", period)}
              </Link>
            ))}
          </nav>
        </div>
        {nights.length > 0 ? (
          <>
            <p className="ap-help">
              {t("Dashboard_AvgScore")} :{" "}
              {summary.averageTotal == null
                ? "—"
                : Math.round(summary.averageTotal)}{" "}
              / 100
            </p>
            <div className="db-charts">
              <ScoreChart nights={nights} />
              <DurationChart
                nights={nights}
                goal={Number(summary.targetSleepHours)}
              />
              <ScheduleChart nights={nights} />
            </div>
            <LastNights nights={nights} />
          </>
        ) : (
          <p className="ap-empty">{t("Dashboard_NoEntries", days)}</p>
        )}
      </section>
    </div>
  );
}
