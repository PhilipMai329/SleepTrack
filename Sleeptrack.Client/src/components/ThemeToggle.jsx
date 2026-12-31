// Bouton clair ou sombre.
import { useEffect, useRef, useState } from "react";
import { flushSync } from "react-dom";
import { useTexts } from "../i18n/TextsContext.jsx";
import { currentTheme, saveTheme } from "../theme.js";
import { changeThemeWithCircle } from "../lib/themeTransition.js";

export default function ThemeToggle() {
  const { t } = useTexts();
  const [theme, setTheme] = useState(currentTheme);
  const transition = useRef(null);
  const [changing, setChanging] = useState(false);
  useEffect(
    () => () => {
      transition.current?.cancel();
      transition.current = null;
    },
    [],
  );

  useEffect(() => {
    const system = window.matchMedia?.("(prefers-color-scheme: dark)");
    if (!system) return undefined;
    const follow = () => setTheme(currentTheme());
    system.addEventListener("change", follow);
    return () => system.removeEventListener("change", follow);
  }, []);

  function toggle(event) {
    if (transition.current) return;
    const next = theme === "dark" ? "light" : "dark";
    const applyTheme = () => {
      saveTheme(next);
      flushSync(() => setTheme(next));
    };
    const current = changeThemeWithCircle(event.currentTarget, applyTheme);
    if (!current) return;
    transition.current = current;
    setChanging(true);
    const finish = () => {
      if (transition.current !== current) return;
      transition.current = null;
      setChanging(false);
    };
    current.finished.then(finish, finish);
  }

  const dark = theme === "dark";
  return (
    <div className="theme-toggle">
      <button
        type="button"
        disabled={changing}
        aria-pressed={dark}
        aria-label={t("Nav_ThemeDark")}
        title={t("Nav_ThemeDark")}
        onClick={toggle}
      >
        {dark ? (
          <svg
            width="20"
            height="20"
            viewBox="0 0 24 24"
            fill="none"
            stroke="currentColor"
            strokeWidth="2"
            strokeLinecap="round"
            strokeLinejoin="round"
            aria-hidden="true"
            focusable="false"
          >
            <circle cx="12" cy="12" r="4" />
            <path d="M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4" />
          </svg>
        ) : (
          <svg
            width="20"
            height="20"
            viewBox="0 0 24 24"
            fill="none"
            stroke="currentColor"
            strokeWidth="2"
            strokeLinecap="round"
            strokeLinejoin="round"
            aria-hidden="true"
            focusable="false"
          >
            <path d="M20 14.5A8 8 0 1 1 9.5 4a6.5 6.5 0 0 0 10.5 10.5Z" />
          </svg>
        )}
      </button>
    </div>
  );
}
