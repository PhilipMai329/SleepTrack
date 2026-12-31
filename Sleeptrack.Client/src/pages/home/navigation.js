// Défilement vers les sections de l'accueil.
export default function initializeHomeNavigation(root) {
  const home = root;
  const lifecycle = new AbortController();
  function listen(target, event, handler, options = {}) {
    target.addEventListener(event, handler, {
      ...options,
      signal: lifecycle.signal,
    });
  }

  const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
  const links = home.querySelectorAll("[data-scroll], [data-jump]");

  for (const link of links) {
    listen(link, "click", function (event) {
      let sectionId = link.dataset.scroll;
      if (link.dataset.jump === "intro") sectionId = "experience";
      if (link.dataset.jump === "habits") sectionId = "habitudes";

      const section = document.getElementById(sectionId);
      if (!section) return;

      event.preventDefault();
      const behavior = reducedMotion.matches ? "auto" : "smooth";
      const block = sectionId === "habitudes" ? "center" : "start";
      section.scrollIntoView({
        behavior: behavior,
        block: block,
      });

      if (link.dataset.jump === "habits") {
        const screenBubble = home.querySelector('[data-habit="1"]');
        screenBubble.focus({
          preventScroll: true,
        });
      }
    });
  }
  return () => {
    lifecycle.abort();
  };
}
