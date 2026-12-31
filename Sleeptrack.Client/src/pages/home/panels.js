// Panneaux des fonctionnalités de l'accueil.
export default function initializeFeaturePanels(root) {
  const home = root;
  const lifecycle = new AbortController();
  function listen(target, event, handler, options = {}) {
    target.addEventListener(event, handler, {
      ...options,
      signal: lifecycle.signal,
    });
  }
  const content = home.querySelector(".sd-content");
  if (!content) return;

  const reduced = matchMedia("(prefers-reduced-motion: reduce)");
  const finePointer = matchMedia("(hover: hover) and (pointer: fine)");
  const panels = Array.from(content.querySelectorAll(".sd-service"));
  const panelStates = new Map();
  const ease = "cubic-bezier(.22,.72,.18,1)";
  let lastHoverPosition = null;

  function finishPanel(panel, state) {
    state.animation?.cancel();
    state.animation = null;
    panel.open = state.expanded;
    panel.style.removeProperty("height");
    panel.classList.remove("sd-panel-moving");
  }

  function setPanel(panel, expanded, source) {
    const state = panelStates.get(panel);
    panel.classList.toggle("sd-hover-open", expanded && source === "hover");
    if (state.expanded === expanded) return;

    const from = panel.getBoundingClientRect().height;
    state.animation?.cancel();
    state.expanded = expanded;
    const summary = panel.querySelector("summary");
    if (
      !expanded &&
      panel.querySelector(".sd-service-body").contains(document.activeElement)
    ) {
      summary.focus({
        preventScroll: true,
      });
    }
    if (reduced.matches || !panel.animate) {
      finishPanel(panel, state);
      return;
    }

    panel.style.removeProperty("height");
    panel.open = true;
    const to = expanded
      ? panel.getBoundingClientRect().height
      : summary.getBoundingClientRect().height;
    panel.classList.add("sd-panel-moving");
    const animation = panel.animate(
      [
        {
          height: `${from}px`,
        },
        {
          height: `${to}px`,
        },
      ],
      {
        duration: 420,
        easing: ease,
        fill: "both",
      },
    );
    state.animation = animation;
    animation.onfinish = () => {
      if (state.animation === animation) finishPanel(panel, state);
    };
  }

  function activatePanel(panel, source) {
    panels.forEach((other) => setPanel(other, other === panel, source));
  }

  panels.forEach((panel) => {
    const summary = panel.querySelector("summary");
    panelStates.set(panel, {
      expanded: panel.open,
      animation: null,
    });
    panel.removeAttribute("name");

    const hover = (event) => {
      if (event.pointerType !== "mouse" || !finePointer.matches) return;
      if (
        lastHoverPosition &&
        Math.hypot(
          event.clientX - lastHoverPosition.x,
          event.clientY - lastHoverPosition.y,
        ) < 4
      )
        return;
      lastHoverPosition = {
        x: event.clientX,
        y: event.clientY,
      };
      activatePanel(panel, "hover");
    };
    listen(summary, "pointerenter", hover);
    listen(summary, "pointermove", hover);
    listen(summary, "click", (event) => {
      event.preventDefault();
      const mouseClick =
        event.detail > 0 &&
        event.pointerType !== "touch" &&
        finePointer.matches;
      if (mouseClick) {
        activatePanel(
          panel,
          panel.classList.contains("sd-hover-open") ? "hover" : "click",
        );
      } else if (panelStates.get(panel).expanded) {
        setPanel(panel, false, "keyboard-or-touch");
      } else {
        activatePanel(panel, "keyboard-or-touch");
      }
    });
  });

  function finishAllPanels() {
    for (const panel of panels) finishPanel(panel, panelStates.get(panel));
  }

  listen(window, "resize", finishAllPanels, {
    passive: true,
  });
  listen(reduced, "change", finishAllPanels);
  listen(finePointer, "change", function () {
    lastHoverPosition = null;
  });
  return () => {
    lifecycle.abort();
    finishAllPanels();
  };
}
