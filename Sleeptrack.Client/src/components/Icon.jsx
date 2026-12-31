// Icônes du site.
const paths = {
  menu: <path d="M4 6h16M4 12h16M4 18h16" />,
  close: <path d="m6 6 12 12M6 18 18 6" />,
  chevron: <path d="m6 9 6 6 6-6" />,
  moon: <path d="M20 14.5A8 8 0 1 1 9.5 4a6.5 6.5 0 0 0 10.5 10.5Z" />,
  dashboard: <><rect x="3" y="3" width="7" height="7" rx="2" /><rect x="14" y="3" width="7" height="7" rx="2" /><rect x="3" y="14" width="7" height="7" rx="2" /><rect x="14" y="14" width="7" height="7" rx="2" /></>,
  leaf: <><path d="M20 4C8 2 2 8 5 15s16 4 15-11Z" /><path d="M4 21 15 10" /></>,
  report: <><rect x="5" y="3" width="14" height="18" rx="2" /><path d="M9 8h6M9 12h6M9 16h4" /></>,
  wallet: <><rect x="3" y="5" width="18" height="15" rx="3" /><path d="M3 9h18M17 13h4M6 5V3h12" /></>,
  user: <><circle cx="12" cy="8" r="4" /><path d="M4 21v-2a8 8 0 0 1 16 0v2" /></>,
  chat: <path d="M4 5h16v11H9l-5 4Z" />,
  users: <><circle cx="9" cy="8" r="3" /><path d="M2 21v-2a7 7 0 0 1 14 0v2M16 5a3 3 0 0 1 0 6M20 21v-2a7 7 0 0 0-3-6" /></>,
  clock: <><circle cx="12" cy="12" r="9" /><path d="M12 7v5l3 2" /></>,
  book: <><path d="M12 6Q7 2 2 5v15q5-3 10 0 5-3 10 0V5q-5-3-10 1Z" /><path d="M12 6v14" /></>,
  lamp: <><path d="m8 3-4 10h16L16 3ZM12 13v8M8 21h8" /></>,
  arrow: <path d="M5 19 19 5M5 5h14v14" />,
  plus: <path d="M12 5v14M5 12h14" />,
  logout: <><path d="M9 3H4v18h5M8 12h13m-4-4 4 4-4 4" /></>,
  shield: <><path d="m12 3 8 3v6c0 5-8 9-8 9s-8-4-8-9V6Z" /><path d="m8 12 3 3 5-6" /></>,
  coffee: <><path d="M4 8h12v8a4 4 0 0 1-4 4H8a4 4 0 0 1-4-4ZM16 9h2a3 3 0 0 1 0 6h-2M7 3v2M11 2v3" /></>,
  phone: <><rect x="6" y="2" width="12" height="20" rx="2" /><path d="M11 18h2" /></>,
  wine: <><path d="M7 3h10l1 6a6 6 0 0 1-12 0ZM12 15v6M8 21h8" /></>,
  bed: <><path d="M3 4v17M21 11v10M3 17h18M3 9h6v8M9 10h9a3 3 0 0 1 3 3v4" /></>,
  activity: <path d="M2 12h5l3-8 4 16 3-8h5" />,
  cloud: <><path d="M6 17a5 5 0 1 1 1-10 6 6 0 0 1 11 1 4 4 0 0 1 1 8" /><path d="m12 12-3 5h5l-3 5" /></>,
  eye: <><path d="M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12Z" /><circle cx="12" cy="12" r="3" /></>,
  check: <path d="m5 12 4 4L19 6" />
};

export default function Icon({ name, ...props }) {
  return <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true" {...props}>{paths[name] ?? paths.moon}</svg>;
}
