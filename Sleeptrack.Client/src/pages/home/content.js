// Animations du contenu de l'accueil.
export default function initializeScrollAnimations(root) {
  const home = root;
  const lifecycle = new AbortController();
  const observers = [];
  function listen(target, event, handler, options = {}) {
    target.addEventListener(event, handler, {
      ...options,
      signal: lifecycle.signal,
    });
  }
  const content = home.querySelector(".sd-content");
  if (!content) return;

  const reduced = matchMedia("(prefers-reduced-motion: reduce)");
  const desktop = matchMedia("(min-width: 701px)");
  const animations = new Set();
  const ease = "cubic-bezier(.22,.72,.18,1)";

  const titles = [...content.querySelectorAll(".sd-section-title")].map(
    (heading) => ({
      heading,
      lines: [...heading.querySelectorAll(".sd-title-text")],
    }),
  );
  const leads = [...content.querySelectorAll(".sd-lead")].map((paragraph) => ({
    paragraph,
    words: [...paragraph.querySelectorAll(".sd-scroll-word")],
  }));

  const parallaxItems = [...content.querySelectorAll(".sd-photo-visual")];
  const curvedSections = [
    ...content.querySelectorAll(".sd-gallery, .sd-reports"),
  ];
  const offsetColumn = content.querySelector(".sd-gallery-offset");
  const gallery = content.querySelector(".sd-gallery");
  const lastCall = content.querySelector(".sd-last-call");
  let scrollFrame = null;
  const clamp = (value) => Math.max(0, Math.min(1, value));

  function renderScroll() {
    scrollFrame = null;
    if (reduced.matches || document.hidden) return;
    const height = window.innerHeight;
    titles.forEach(({ heading, lines }) => {
      const rect = heading.getBoundingClientRect();
      const progress = clamp((height * 0.94 - rect.top) / (height * 0.34));
      lines.forEach((line, index) => {
        line.style.setProperty(
          "--sd-title-reveal",
          clamp(progress * 1.3 - index * 0.12).toFixed(3),
        );
      });
    });
    leads.forEach(({ paragraph, words }) => {
      const rect = paragraph.getBoundingClientRect();
      const progress = clamp((height * 0.9 - rect.top) / (height * 0.5));
      words.forEach((word, index) => {
        const reveal = clamp(
          progress * 1.3 - (index / Math.max(1, words.length)) * 0.3,
        );
        word.style.setProperty(
          "--sd-word-opacity",
          (0.62 + reveal * 0.38).toFixed(3),
        );
      });
    });
    parallaxItems.forEach((item) => {
      const rect = item.getBoundingClientRect();
      if (rect.bottom < -100 || rect.top > height + 100) return;
      const progress = clamp((height - rect.top) / (height + rect.height));
      item.style.setProperty(
        "--sd-visual-drift",
        desktop.matches ? `${((progress - 0.5) * 30).toFixed(2)}px` : "0px",
      );
    });
    curvedSections.forEach((section) => {
      const progress = clamp(
        (height - section.getBoundingClientRect().top) / (height * 0.8),
      );
      section.style.setProperty(
        "--sd-section-radius",
        `${(desktop.matches ? 70 - progress * 42 : 34).toFixed(1)}px`,
      );
    });
    if (offsetColumn && gallery) {
      const rect = gallery.getBoundingClientRect();
      const progress = clamp((height - rect.top) / (height + rect.height));
      offsetColumn.style.setProperty(
        "--sd-column-drift",
        desktop.matches ? `${((0.5 - progress) * 60).toFixed(2)}px` : "0px",
      );
    }
    if (lastCall) {
      const progress = clamp(
        (height - lastCall.getBoundingClientRect().top) /
          (height + lastCall.offsetHeight),
      );
      lastCall.style.setProperty(
        "--sd-backdrop-drift",
        desktop.matches ? `${((progress - 0.5) * 60).toFixed(2)}px` : "0px",
      );
    }
  }

  function scheduleScroll() {
    if (!reduced.matches && scrollFrame === null)
      scrollFrame = requestAnimationFrame(renderScroll);
  }

  if ("IntersectionObserver" in window) {
    const observer = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (!entry.isIntersecting) return;
          if (!reduced.matches && entry.target.animate) {
            const item = entry.target;
            const peers = [...item.parentElement.children];
            const grouped = item.parentElement.matches(
              ".sd-values, .sd-journey-grid, .sd-credit-grid, .sd-habit-words",
            );
            const delay = grouped ? peers.indexOf(item) * 85 : 0;
            const animation = item.animate(
              [
                {
                  opacity: 0.25,
                  transform: "translateY(48px) scale(.97)",
                },
                {
                  opacity: 1,
                  transform: "translateY(0) scale(1)",
                },
              ],
              {
                duration: 750,
                delay,
                easing: ease,
                fill: "backwards",
              },
            );
            animations.add(animation);
            animation.onfinish = animation.oncancel = () =>
              animations.delete(animation);
          }
          observer.unobserve(entry.target);
        });
      },
      {
        threshold: 0.08,
      },
    );
    observers.push(observer);
    content
      .querySelectorAll(
        ".sd-project, .sd-values article, .sd-journey-grid article, .sd-credit-grid article, .sd-habit-words span",
      )
      .forEach((item) => observer.observe(item));
  }

  function updateMotionPreference() {
    content.classList.toggle("sd-motion-enabled", !reduced.matches);
    if (reduced.matches) {
      if (scrollFrame !== null) cancelAnimationFrame(scrollFrame);
      scrollFrame = null;
      animations.forEach((animation) => animation.cancel());
    } else renderScroll();
  }
  listen(window, "scroll", scheduleScroll, {
    passive: true,
  });
  listen(
    window,
    "resize",
    () => {
      scheduleScroll();
    },
    {
      passive: true,
    },
  );
  listen(document, "visibilitychange", scheduleScroll);
  listen(reduced, "change", updateMotionPreference);
  if ("ResizeObserver" in window) {
    const resizeObserver = new ResizeObserver(scheduleScroll);
    resizeObserver.observe(content);
    observers.push(resizeObserver);
  }
  updateMotionPreference();
  return () => {
    lifecycle.abort();
    observers.forEach((observer) => observer.disconnect());
    cancelAnimationFrame(scrollFrame);
    animations.forEach((animation) => animation.cancel());
    content.classList.remove("sd-motion-enabled");
  };
}
