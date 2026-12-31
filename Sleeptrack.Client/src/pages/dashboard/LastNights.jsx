// Tableau des dernières nuits.
import { useTexts } from '../../i18n/TextsContext.jsx';
import { clock, duration, nightRange } from '../../format.js';

const ROWS = 7;

export default function LastNights({ nights }) {
  const { t, language } = useTexts();
  const rows = [...nights].reverse().slice(0, ROWS);

  return (
    <section aria-labelledby="db-last-nights" style={{ marginTop: 40 }}>
      <h3 id="db-last-nights" className="ap-h3" style={{ marginBottom: 16 }}>
        {t('Dashboard_LastNights')}
      </h3>
      <div className="ap-tablebox">
        <table className="ap-table db-nights">
          <thead>
            <tr>
              <th scope="col">{t('Dashboard_Col_Night')}</th>
              <th scope="col">{t('Dashboard_Col_Bed')}</th>
              <th scope="col">{t('Dashboard_Col_Wake')}</th>
              <th scope="col" className="ap-num">{t('Dashboard_Col_Duration')}</th>
              <th scope="col" className="ap-num">{t('Score_Sleep')}</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((night) => (
              <tr key={night.date}>
                <th scope="row">
                  {nightRange(night.date, language, t)}
                </th>
                <td>{clock(night.bedHour, t)}</td>
                <td>{clock(night.wakeHour, t)}</td>
                <td className="ap-num">{duration(night.sleepHours, t)}</td>
                <td className="ap-num">{night.totalScore == null ? '—' : `${night.totalScore} / 100`}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </section>
  );
}
