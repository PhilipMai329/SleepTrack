// Graphiques du tableau de bord.
import { useTexts } from "../../i18n/TextsContext.jsx";
import { clock, decimal, duration, parseDate } from "../../format.js";
import useChartMotion from "./useChartMotion.js";

const WIDTH = 300;
const TOP = 10;
const BOTTOM = 146;
const LABEL_Y = 164;

function xPositions(count, left, right) {
  if (count === 1) return [(left + right) / 2];
  return Array.from(
    { length: count },
    (_, index) => left + ((right - left) * index) / (count - 1),
  );
}

function showLabel(index, count) {
  const step = Math.ceil(count / 7);
  return (count - 1 - index) % step === 0;
}

function DayLabels({ nights, xs }) {
  return nights.map((night, index) =>
    showLabel(index, nights.length) ? (
      <text
        key={night.date}
        x={xs[index].toFixed(1)}
        y={LABEL_Y}
        textAnchor="middle"
        fontSize="11"
        style={{ fill: "var(--muted)" }}
      >
        {parseDate(night.date).getDate()}
      </text>
    ) : null,
  );
}

function GridLine({ y, label, left }) {
  return (
    <>
      <line
        x1={left}
        x2={WIDTH - 6}
        y1={y.toFixed(1)}
        y2={y.toFixed(1)}
        style={{ stroke: "var(--line-faint)" }}
      />
      <text
        x={left - 6}
        y={(y + 4).toFixed(1)}
        textAnchor="end"
        fontSize="11"
        style={{ fill: "var(--muted)" }}
      >
        {label}
      </text>
    </>
  );
}

export function ScoreChart({ nights }) {
  const { t } = useTexts();
  const motion = useChartMotion(
    nights.map((night) => `${night.date}:${night.totalScore}`).join("|"),
  );
  const scored = nights.filter((night) => night.totalScore != null);
  if (scored.length === 0) return null;

  const values = scored.map((night) => night.totalScore);
  const min = Math.min(...values);
  const max = Math.max(...values);
  const last = values[values.length - 1];
  const floor = min < 50 ? 0 : 50;
  const y = (score) => TOP + ((100 - score) / (100 - floor)) * (BOTTOM - TOP);
  const xs = xPositions(scored.length, 30, 290);
  const ticks = floor === 0 ? [0, 50, 100] : [50, 75, 100];
  const points = scored
    .map(
      (night, index) =>
        `${xs[index].toFixed(1)},${y(night.totalScore).toFixed(1)}`,
    )
    .join(" ");
  const dots = scored.length <= 31;

  return (
    <figure className="db-chart">
      <h3 className="ap-h3">{t("Dashboard_Chart_Score")}</h3>
      <svg
        ref={motion}
        viewBox="0 0 300 170"
        role="img"
        aria-label={t("Dashboard_Chart_ScoreAria", min, max, last)}
      >
        {ticks.map((tick) => (
          <GridLine key={tick} y={y(tick)} label={tick} left={30} />
        ))}
        <polyline
          data-chart-line
          pathLength="1"
          points={points}
          fill="none"
          style={{ stroke: "var(--accent)" }}
          strokeWidth="2.5"
          strokeLinejoin="round"
        />
        {dots &&
          scored.map((night, index) => (
            <circle
              key={night.date}
              cx={xs[index].toFixed(1)}
              cy={y(night.totalScore).toFixed(1)}
              r="3.5"
              style={{ fill: "var(--accent)" }}
            />
          ))}
        <text
          x={xs[xs.length - 1].toFixed(1)}
          y={(y(last) - 10).toFixed(1)}
          textAnchor="middle"
          fontSize="12"
          fontWeight="700"
          style={{ fill: "var(--ink)" }}
        >
          {last}
        </text>
        <DayLabels nights={scored} xs={xs} />
      </svg>
      <figcaption>
        {t("Dashboard_Chart_ScoreSummary", min, max, last)}
      </figcaption>
    </figure>
  );
}

export function DurationChart({ nights, goal }) {
  const { t, language } = useTexts();
  const motion = useChartMotion(
    `${goal}|${nights.map((night) => `${night.date}:${night.sleepHours}`).join("|")}`,
  );
  if (nights.length === 0) return null;

  const hours = nights.map((night) => night.sleepHours);
  const average = hours.reduce((sum, value) => sum + value, 0) / hours.length;
  const low = Math.max(0, Math.floor(Math.min(...hours, goal)) - 1);
  const high = Math.ceil(Math.max(...hours, goal)) + 1;
  const y = (value) => BOTTOM - ((value - low) / (high - low)) * (BOTTOM - TOP);
  const xs = xPositions(nights.length, 38, 284);
  const barWidth = Math.max(2, Math.min(22, (246 / nights.length) * 0.6));
  const ticks = [];
  for (let tick = low + 1; tick <= high; tick += 2) ticks.push(tick);
  const hoursLabel = (value) => t("Format_Hours", decimal(value, language));

  return (
    <figure className="db-chart">
      <h3 className="ap-h3">{t("Dashboard_Chart_Duration")}</h3>
      <svg
        ref={motion}
        viewBox="0 0 300 170"
        role="img"
        aria-label={t(
          "Dashboard_Chart_DurationAria",
          hoursLabel(average),
          hoursLabel(Math.min(...hours)),
          hoursLabel(Math.max(...hours)),
          hoursLabel(goal),
        )}
      >
        {ticks.map((tick) => (
          <GridLine key={tick} y={y(tick)} label={hoursLabel(tick)} left={30} />
        ))}
        {nights.map((night, index) => (
          <rect
            key={night.date}
            data-chart-bar={night.date}
            x={(xs[index] - barWidth / 2).toFixed(1)}
            y={y(Math.max(night.sleepHours, low)).toFixed(1)}
            width={barWidth.toFixed(1)}
            height={(BOTTOM - y(Math.max(night.sleepHours, low))).toFixed(1)}
            rx={Math.min(4, barWidth / 2)}
            style={{
              fill:
                night.sleepHours >= goal
                  ? "var(--lav-violet)"
                  : "var(--line-mid)",
            }}
          />
        ))}
        <line
          x1="30"
          x2="294"
          y1={y(goal).toFixed(1)}
          y2={y(goal).toFixed(1)}
          style={{ stroke: "var(--ink)" }}
          strokeWidth="1.5"
          strokeDasharray="4 3"
        />
        <text
          x="294"
          y={(y(goal) - 6).toFixed(1)}
          textAnchor="end"
          fontSize="11"
          fontWeight="600"
          style={{ fill: "var(--ink)" }}
        >
          {t("Dashboard_Chart_Goal", hoursLabel(goal))}
        </text>
        <DayLabels nights={nights} xs={xs} />
      </svg>
      <figcaption>
        {t(
          "Dashboard_Chart_DurationSummary",
          duration(average, t),
          duration(goal, t),
        )}
      </figcaption>
    </figure>
  );
}

export function ScheduleChart({ nights }) {
  const { t } = useTexts();
  const motion = useChartMotion(
    nights
      .map((night) => `${night.date}:${night.bedHour}:${night.wakeHour}`)
      .join("|"),
  );
  if (nights.length === 0) return null;

  const beds = nights.map((night) => night.bedHour);
  const wakes = nights.map((night) => night.wakeHour + 24);
  let top = Math.min(22, Math.floor(Math.min(...beds)));
  let bottom = Math.max(32, Math.ceil(Math.max(...wakes)));
  if ((bottom - top) % 2 === 1) bottom += 1;
  const y = (hour) => TOP + ((hour - top) / (bottom - top)) * (BOTTOM - TOP);
  const xs = xPositions(nights.length, 42, 284);
  const barWidth = Math.max(2, Math.min(10, (242 / nights.length) * 0.5));
  const dots = nights.length <= 31;
  const ticks = [];
  for (let hour = top; hour <= bottom; hour += 2) ticks.push(hour);
  const last = nights[nights.length - 1];

  return (
    <figure className="db-chart">
      <h3 className="ap-h3">{t("Dashboard_Chart_Schedule")}</h3>
      <svg
        ref={motion}
        viewBox="0 0 300 170"
        role="img"
        aria-label={t(
          "Dashboard_Chart_ScheduleAria",
          clock(last.bedHour, t),
          clock(last.wakeHour, t),
        )}
      >
        {ticks.map((hour) => (
          <GridLine
            key={hour}
            y={y(hour)}
            label={t("Format_Hours", hour % 24)}
            left={34}
          />
        ))}
        {nights.map((night, index) => (
          <g key={night.date}>
            <rect
              data-chart-bar={night.date}
              x={(xs[index] - barWidth / 2).toFixed(1)}
              y={y(night.bedHour).toFixed(1)}
              width={barWidth.toFixed(1)}
              height={(y(night.wakeHour + 24) - y(night.bedHour)).toFixed(1)}
              rx={barWidth / 2}
              style={{ fill: "var(--lav-blue)" }}
            />
            {dots && (
              <>
                <circle
                  cx={xs[index].toFixed(1)}
                  cy={y(night.bedHour).toFixed(1)}
                  r="4"
                  style={{ fill: "var(--ink)" }}
                />
                <circle
                  cx={xs[index].toFixed(1)}
                  cy={y(night.wakeHour + 24).toFixed(1)}
                  r="4"
                  style={{ fill: "var(--surface)", stroke: "var(--ink)" }}
                  strokeWidth="2"
                />
              </>
            )}
          </g>
        ))}
        <DayLabels nights={nights} xs={xs} />
      </svg>
      <figcaption>{t("Dashboard_Chart_ScheduleSummary")}</figcaption>
    </figure>
  );
}
