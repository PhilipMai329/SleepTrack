// Titre de page.
export default function PageHeading({ eyebrow, title, intro, children }) {
  return <header className="page-heading">
    {eyebrow && <p className="eyebrow">{eyebrow}</p>}
    <div className="page-heading-row"><h1 className="ap-h1">{title}</h1>{children}</div>
    {intro && <p className="ap-sub">{intro}</p>}
  </header>;
}
