// Présentation de l'accueil.
import { Fragment } from "react";
import { useTexts } from "../../i18n/TextsContext.jsx";

function Words({ text }) {
  return text.split(/(\s+)/).map((word, index) =>
    /^\s+$/.test(word) ? (
      <Fragment key={index}>{word}</Fragment>
    ) : (
      <span className="sd-scroll-word" key={index}>
        {word}
      </span>
    ),
  );
}

export default function HomeOverview() {
  const { t } = useTexts();
  return (
    <div className="sd-content" aria-label={t("Home_Overview_Label")}>
      <section
        className="sd-about sd-container"
        id="sb-story"
        aria-labelledby="sd-about-title"
      >
        <div className="sd-about-intro">
          <h2 className="sd-label" id="sd-about-title">
            {t("Home_About_Label")}
          </h2>
          <div>
            <p className="sd-lead">
              <Words text={t("Home_About_Lead")} />
            </p>
            <p className="sd-availability">{t("Home_About_Availability")}</p>
          </div>
        </div>
        <div
          className="sd-services"
          id="fonctionnalites"
          aria-label={t("Home_Features_Label")}
        >
          <details
            className="sd-service"
            name="sleeptrack-features"
            open={true}
          >
            <summary>
              <h3>{t("Home_Feature1_Title")}</h3>
              <span>01</span>
            </summary>
            <div className="sd-service-body">
              <div>
                <p>{t("Home_Feature1_Body")}</p>
                <a
                  className="sd-explore"
                  href="#sb-ritual"
                  data-scroll="sb-ritual"
                >
                  {t("Home_Feature1_Link")}
                  <span aria-hidden="true">↗</span>
                </a>
              </div>
              <div className="sd-glass sd-glass-panels" aria-hidden="true">
                <b></b>
                <b></b>
                <b></b>
                <b></b>
                <b></b>
              </div>
            </div>
          </details>
          <details className="sd-service" name="sleeptrack-features">
            <summary>
              <h3>{t("Home_Feature2_Title")}</h3>
              <span>02</span>
            </summary>
            <div className="sd-service-body">
              <div>
                <p>{t("Home_Feature2_Body")}</p>
                <a
                  className="sd-explore"
                  href="#sd-gallery"
                  data-scroll="sd-gallery"
                >
                  {t("Home_Feature2_Link")}
                  <span aria-hidden="true">↗</span>
                </a>
              </div>
              <div className="sd-glass sd-glass-rings" aria-hidden="true">
                <b></b>
                <b></b>
                <b></b>
              </div>
            </div>
          </details>
          <details className="sd-service" name="sleeptrack-features">
            <summary>
              <h3>{t("Home_Feature3_Title")}</h3>
              <span>03</span>
            </summary>
            <div className="sd-service-body">
              <div>
                <p>{t("Home_Feature3_Body")}</p>
                <a
                  className="sd-explore"
                  href="#sd-score"
                  data-scroll="sd-score"
                >
                  {t("Home_Feature3_Link")} <span aria-hidden="true">↗</span>
                </a>
              </div>
              <div className="sd-glass sd-glass-wave" aria-hidden="true">
                <b></b>
                <b></b>
                <b></b>
                <b></b>
              </div>
            </div>
          </details>
          <details className="sd-service" name="sleeptrack-features">
            <summary>
              <h3>{t("Home_Feature4_Title")}</h3>
              <span>04</span>
            </summary>
            <div className="sd-service-body">
              <div>
                <p>{t("Home_Feature4_Body")}</p>
                <a
                  className="sd-explore"
                  href="#sd-reports"
                  data-scroll="sd-reports"
                >
                  {t("Home_Feature4_Link")}
                  <span aria-hidden="true">↗</span>
                </a>
              </div>
              <div className="sd-glass sd-glass-panels" aria-hidden="true">
                <b></b>
                <b></b>
                <b></b>
                <b></b>
                <b></b>
              </div>
            </div>
          </details>
        </div>
      </section>

      <section
        className="sd-habits sd-container"
        aria-labelledby="sd-habits-title"
      >
        <h2 id="sd-habits-title">
          {t("Home_Habits_Title1")}
          <br />
          {t("Home_Habits_Title2")}
        </h2>
        <div className="sd-habit-words">
          <span>{t("Home_Word_Caffeine")}</span>
          <span>{t("Home_Word_Screens")}</span>
          <span>{t("Home_Word_Stress")}</span>
          <span>{t("Home_Word_Activity")}</span>
          <span>{t("Home_Word_Alcohol")}</span>
          <span>{t("Home_Word_Naps")}</span>
        </div>
      </section>

      <section
        className="sd-gallery sd-dark"
        id="sd-gallery"
        aria-labelledby="sd-gallery-title"
      >
        <div className="sd-container">
          <h2 className="sd-section-title" id="sd-gallery-title">
            <span className="sd-title-line">
              <span className="sd-title-text">{t("Home_Gallery_Title1")}</span>
            </span>
            <span className="sd-title-line">
              <span className="sd-title-text">{t("Home_Gallery_Title2")}</span>
            </span>
          </h2>
          <p className="sd-gallery-note">{t("Home_Gallery_Note")}</p>
          <div className="sd-gallery-grid">
            <div className="sd-gallery-column">
              <article className="sd-project">
                <a
                  className="sd-project-visual sd-photo-visual sd-sleep-photo"
                  href="#sb-ritual"
                  data-scroll="sb-ritual"
                  aria-label={t("Home_Gallery1_Aria")}
                >
                  <img
                    src="/images/home/nuit-repos.jpg"
                    alt={t("Home_Gallery1_Alt")}
                    width="1200"
                    height="800"
                    loading="lazy"
                    decoding="async"
                  />
                  <div className="sd-photo-caption">
                    <span>{t("Home_Gallery1_Tag")}</span>
                    <strong>
                      {t("Home_Gallery1_Caption1")}
                      <br />
                      {t("Home_Gallery1_Caption2")}
                    </strong>
                  </div>
                  <span className="sd-project-round" aria-hidden="true">
                    ↗
                  </span>
                </a>
                <h3>{t("Home_Gallery1_Title")}</h3>
                <p>{t("Home_Gallery1_Body")}</p>
              </article>
              <article className="sd-project">
                <a
                  className="sd-project-visual sd-photo-visual sd-square sd-reading-photo"
                  href="#sb-ritual"
                  data-scroll="sb-ritual"
                  aria-label={t("Home_Gallery2_Aria")}
                >
                  <img
                    src="/images/home/lecture-soir.jpg"
                    alt={t("Home_Gallery2_Alt")}
                    width="1200"
                    height="1800"
                    loading="lazy"
                    decoding="async"
                  />
                  <div className="sd-photo-caption">
                    <span>{t("Home_Gallery2_Tag")}</span>
                    <strong>
                      {t("Home_Gallery2_Caption1")}
                      <br />
                      {t("Home_Gallery2_Caption2")}
                    </strong>
                  </div>
                  <span className="sd-project-round" aria-hidden="true">
                    ↗
                  </span>
                </a>
                <h3>{t("Home_Gallery2_Title")}</h3>
                <p>{t("Home_Gallery2_Body")}</p>
              </article>
            </div>
            <div className="sd-gallery-column sd-gallery-offset">
              <article className="sd-project">
                <a
                  className="sd-project-visual sd-photo-visual sd-clock-photo"
                  href="#sd-score"
                  data-scroll="sd-score"
                  aria-label={t("Home_Gallery3_Aria")}
                >
                  <img
                    src="/images/home/horaires-reveil.jpg"
                    alt={t("Home_Gallery3_Alt")}
                    width="1200"
                    height="800"
                    loading="lazy"
                    decoding="async"
                  />
                  <div className="sd-photo-caption">
                    <span>{t("Home_Gallery3_Tag")}</span>
                    <strong>
                      {t("Home_Gallery3_Caption1")}
                      <br />
                      {t("Home_Gallery3_Caption2")}
                    </strong>
                  </div>
                  <span className="sd-project-round" aria-hidden="true">
                    ↗
                  </span>
                </a>
                <h3>{t("Home_Gallery3_Title")}</h3>
                <p>{t("Home_Gallery3_Body")}</p>
              </article>
              <article className="sd-project">
                <a
                  className="sd-project-visual sd-photo-visual sd-square sd-journal-photo"
                  href="#sd-reports"
                  data-scroll="sd-reports"
                  aria-label={t("Home_Gallery4_Aria")}
                >
                  <img
                    src="/images/home/journal-sommeil.jpg"
                    alt={t("Home_Gallery4_Alt")}
                    width="1200"
                    height="1600"
                    loading="lazy"
                    decoding="async"
                  />
                  <div className="sd-photo-caption">
                    <span>{t("Home_Gallery4_Tag")}</span>
                    <strong>
                      {t("Home_Gallery4_Caption1")}
                      <br />
                      {t("Home_Gallery4_Caption2")}
                    </strong>
                  </div>
                  <span className="sd-project-round" aria-hidden="true">
                    ↗
                  </span>
                </a>
                <h3>{t("Home_Gallery4_Title")}</h3>
                <p>{t("Home_Gallery4_Body")}</p>
              </article>
            </div>
          </div>
          <div className="sd-center">
            <a
              className="sd-pill sd-pill-light"
              href="#sb-ritual"
              data-scroll="sb-ritual"
            >
              {t("Home_Gallery_Cta")} <span aria-hidden="true">↗</span>
            </a>
          </div>
        </div>
      </section>

      <section
        className="sd-journey sd-container"
        id="sb-ritual"
        aria-labelledby="sd-journey-title"
      >
        <h2 className="sd-section-title" id="sd-journey-title">
          <span className="sd-title-line">
            <span className="sd-title-text">{t("Home_Journey_Title1")}</span>
          </span>
          <span className="sd-title-line">
            <span className="sd-title-text">{t("Home_Journey_Title2")}</span>
          </span>
        </h2>
        <div className="sd-journey-grid" id="comment-ca-marche">
          <article>
            <span>{t("Home_Journey1_Tag")}</span>
            <h3>{t("Home_Journey1_Title")}</h3>
            <p>{t("Home_Journey1_Body")}</p>
          </article>
          <article>
            <span>{t("Home_Journey2_Tag")}</span>
            <h3>{t("Home_Journey2_Title")}</h3>
            <p>{t("Home_Journey2_Body")}</p>
          </article>
          <article>
            <span>{t("Home_Journey3_Tag")}</span>
            <h3>{t("Home_Journey3_Title")}</h3>
            <p>{t("Home_Journey3_Body")}</p>
          </article>
        </div>
      </section>

      <section
        className="sd-why sd-container"
        id="sd-score"
        aria-labelledby="sd-score-title"
      >
        <div className="sd-about-intro">
          <h2 className="sd-label" id="sd-score-title">
            {t("Home_Score_Label")}
          </h2>
          <div>
            <p className="sd-lead">
              <Words text={t("Home_Score_Lead1")} />
              <br />
              <Words text={t("Home_Score_Lead2")} />
            </p>
            <p className="sd-score-explanation">
              {t("Home_Score_Explanation")}
            </p>
          </div>
        </div>
        <div className="sd-values">
          <article>
            <span className="sd-value-name">{t("Home_Value_Duration")}</span>
            <h3>
              40<span> {t("Home_Value_PointsMax")}</span>
            </h3>
            <p>{t("Home_Value_Duration_Body")}</p>
          </article>
          <article>
            <span className="sd-value-name">{t("Home_Value_Quality")}</span>
            <h3>
              30<span> {t("Home_Value_PointsMax")}</span>
            </h3>
            <p>{t("Home_Value_Quality_Body")}</p>
          </article>
          <article>
            <span className="sd-value-name">{t("Home_Value_Routine")}</span>
            <h3>
              30<span> {t("Home_Value_PointsMax")}</span>
            </h3>
            <p>{t("Home_Value_Routine_Body")}</p>
          </article>
        </div>
      </section>

      <section
        className="sd-reports sd-dark"
        id="sd-reports"
        aria-labelledby="sd-reports-title"
      >
        <div className="sd-container">
          <div className="sd-report-heading">
            <h2 className="sd-section-title" id="sd-reports-title">
              <span className="sd-title-line">
                <span className="sd-title-text">
                  {t("Home_Reports_Title1")}
                </span>
              </span>
              <span className="sd-title-line">
                <span className="sd-title-text">
                  {t("Home_Reports_Title2")}
                </span>
              </span>
            </h2>
            <p>{t("Home_Reports_Intro")}</p>
          </div>
          <div className="sd-credit-grid">
            <article>
              <strong>10</strong>
              <h3>{t("Home_Credit1_Title")}</h3>
              <p>{t("Home_Credit1_Body")}</p>
            </article>
            <article>
              <strong>1</strong>
              <h3>{t("Home_Credit2_Title")}</h3>
              <p>{t("Home_Credit2_Body")}</p>
            </article>
            <article className="sd-report-content">
              <span>{t("Home_Report_Content")}</span>
              <ul>
                <li>{t("Home_Report_Item1")}</li>
                <li>{t("Home_Report_Item2")}</li>
                <li>{t("Home_Report_Item3")}</li>
                <li>{t("Home_Report_Item4")}</li>
              </ul>
            </article>
          </div>
        </div>
      </section>

      <section
        className="sd-faq sd-dark"
        id="sb-faq"
        aria-labelledby="sd-faq-title"
      >
        <div className="sd-container">
          <h2 className="sd-section-title" id="sd-faq-title">
            <span className="sd-title-line">
              <span className="sd-title-text">{t("Home_Faq_Title")}</span>
            </span>
          </h2>
          <div className="sd-faq-items">
            <details>
              <summary>
                {t("Home_Faq1_Q")}
                <span aria-hidden="true">+</span>
              </summary>
              <p>{t("Home_Faq1_A")}</p>
            </details>
            <details>
              <summary>
                {t("Home_Faq2_Q")}
                <span aria-hidden="true">+</span>
              </summary>
              <p>{t("Home_Faq2_A")}</p>
            </details>
            <details>
              <summary>
                {t("Home_Faq3_Q")}
                <span aria-hidden="true">+</span>
              </summary>
              <p>{t("Home_Faq3_A")}</p>
            </details>
            <details>
              <summary>
                {t("Home_Faq4_Q")}
                <span aria-hidden="true">+</span>
              </summary>
              <p>{t("Home_Faq4_A")}</p>
            </details>
          </div>
        </div>
      </section>

      <section
        className="sd-last-call sd-dark"
        aria-labelledby="sd-last-call-title"
      >
        <div className="sd-last-art" aria-hidden="true">
          <b></b>
          <b></b>
          <b></b>
          <b></b>
        </div>
        <div className="sd-container">
          <h2 className="sd-section-title" id="sd-last-call-title">
            <span className="sd-title-line">
              <span className="sd-title-text">{t("Home_LastCall_Title1")}</span>
            </span>
            <span className="sd-title-line">
              <span className="sd-title-text">{t("Home_LastCall_Title2")}</span>
            </span>
          </h2>
          <p>
            {t("Home_LastCall_Line1")}
            <br />
            {t("Home_LastCall_Line2")}
          </p>
          <a
            className="sd-pill sd-pill-white"
            href="#sb-ritual"
            data-scroll="sb-ritual"
          >
            {t("Home_Cta_Journey")} <span aria-hidden="true">↗</span>
          </a>
        </div>
      </section>
    </div>
  );
}
