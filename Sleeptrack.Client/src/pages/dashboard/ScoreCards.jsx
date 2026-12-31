// Cartes des scores.
import { Link } from 'react-router';
import Mascot from '../../components/Mascot.jsx';
import { useTexts } from '../../i18n/TextsContext.jsx';
import { isSingular, nightRange, parseDate, shortDate } from '../../format.js';

export function SleepScoreCard({ score, mascot }) {
  const { t, language } = useTexts();

  if (!score) {
    return (
      <div className="ap-card" style={{ display: 'flex', alignItems: 'center', gap: 32, flexWrap: 'wrap' }}>
        <Mascot mascot={mascot} size={140} />
        <div style={{ flex: '1 1 320px' }}>
          <h2 className="ap-h2">{t('Dashboard_NoScore_Title')}</h2>
          <p className="ap-muted" style={{ margin: '8px 0 0', fontSize: 17 }}>
            {t('Dashboard_NoScore_Text')}
          </p>
          <Link to="/nuits/nouvelle" className="ap-btn ap-btn-main" style={{ marginTop: 20 }}>
            {t('Dashboard_FirstNight')}
          </Link>
        </div>
      </div>
    );
  }

  const parts = [
    { label: 'Score_Duration', value: score.durationScore, max: 40 },
    { label: 'Score_Quality', value: score.qualityScore, max: 30 },
    { label: 'Score_Routine', value: score.routineScore, max: 30 }
  ];

  return (
    <div className="ap-card">
      <div className="ap-row" style={{ justifyContent: 'space-between' }}>
        <h2 className="ap-h3">{t('Dashboard_LatestSleepScore')}</h2>
        <span className="ap-muted ap-small">{nightRange(score.date, language, t)}</span>
      </div>
      <div className="ap-row" style={{ gap: 24, marginTop: 20, flexWrap: 'nowrap' }}>
        <Mascot mascot={mascot} size={112} />
        <div>
          <p className="db-big">
            {score.totalScore}
            <span> / 100</span>
          </p>
          <p style={{ margin: '8px 0 0' }}>{t('Dashboard_MascotLine', mascot.label, mascot.message)}</p>
        </div>
      </div>
      <dl className="db-bars">
        {parts.map((part) => (
          <div className="db-bar" key={part.label}>
            <dt>{t(part.label)}</dt>
            <dd className="db-track" aria-hidden="true">
              <div className="db-fill" style={{ width: `${(part.value / part.max) * 100}%` }}></div>
            </dd>
            <dd className="ap-num" style={{ fontWeight: 600 }}>
              {part.value} / {part.max}
            </dd>
          </div>
        ))}
      </dl>
    </div>
  );
}

export function HabitScoreCard({ score, date, habit }) {
  const { t, language } = useTexts();

  if (score == null) {
    return (
      <div className="ap-card">
        <h2 className="ap-h3">{t('Dashboard_LatestHabitScore')}</h2>
        <p className="ap-muted" style={{ margin: '20px 0 0' }}>
          {t('Dashboard_NoHabits')}
        </p>
      </div>
    );
  }

  const details = habit
    ? [
        { label: 'Habit_Caffeine', value: t('Habit_CaffeineValue', habit.caffeineLastTime) },
        { label: 'Habit_Screen', value: t('Format_Minutes', habit.screenMinutesBeforeBed) },
        { label: 'Habit_Alcohol', value: t(isSingular(habit.alcoholDrinks, language) ? 'Habit_AlcoholValue_One' : 'Habit_AlcoholValue', habit.alcoholDrinks) },
        { label: 'Habit_Exercise', value: t('Format_Minutes', habit.exerciseMinutes) },
        { label: 'Habit_Stress', value: `${habit.stressLevel} / 10` },
        { label: 'Habit_Nap', value: t('Format_Minutes', habit.napMinutes) }
      ]
    : [];

  return (
    <div className="ap-card">
      <div className="ap-row" style={{ justifyContent: 'space-between' }}>
        <h2 className="ap-h3">{t('Dashboard_LatestHabitScore')}</h2>
        <span className="ap-muted ap-small">{t('Dashboard_DayOf', shortDate(parseDate(date), language))}</span>
      </div>
      <p className="db-big" style={{ marginTop: 20 }}>
        {score}
        <span> / 100</span>
      </p>
      {details.length > 0 && (
        <dl className="db-hab">
          {details.map((detail) => (
            <div key={detail.label}>
              <dt>{t(detail.label)}</dt>
              <dd>{detail.value}</dd>
            </div>
          ))}
        </dl>
      )}
      <p className="ap-muted ap-small" style={{ margin: '16px 0 0' }}>
        {t('Dashboard_HabitNote')}
      </p>
      <Link className="ap-link" to="/habitudes">
        {t('Dashboard_SeeHabits')}
      </Link>
    </div>
  );
}
