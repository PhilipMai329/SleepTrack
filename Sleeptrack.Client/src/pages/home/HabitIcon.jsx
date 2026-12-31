// Icônes des habitudes de l'accueil.
const ICONS = [
  <>
    <path d="M18 8h1a4 4 0 0 1 0 8h-1M3 8h15v10a3 3 0 0 1-3 3H6a3 3 0 0 1-3-3ZM6 2v3m4-3v3m4-3v3" />
  </>,
  <>
    <rect x="6" y="2" width="12" height="20" rx="2" />
    <path d="M11 18h2" />
  </>,
  <>
    <path d="M6 16a5 5 0 1 1 1-9 6 6 0 0 1 11-1 5 5 0 0 1 0 10M13 11l-4 6h5l-4 6" />
  </>,
  <>
    <path d="M7 3h10l1 7a6 6 0 0 1-12 0ZM6 10h12M12 16v6m-4 0h8" />
  </>,
  <>
    <path d="M3 3v18m18-11v11M3 17h18M3 10h15a3 3 0 0 1 3 3v4M3 6h6v4" />
  </>,
  <>
    <ellipse cx="7" cy="7" rx="3" ry="5" transform="rotate(-15 7 7)" />
    <ellipse cx="17" cy="14" rx="3" ry="5" transform="rotate(15 17 14)" />
    <path d="M5 15h4m6 7h4" />
  </>,
];

export default function HabitIcon({ index }) {
  return (
    <svg
      viewBox="0 0 24 24"
      width="24"
      height="24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.6"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      {ICONS[index]}
    </svg>
  );
}
